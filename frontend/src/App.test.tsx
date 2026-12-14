import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AppRoutes } from './App'
import { getSession, setSession } from './auth/session'
import type { AuthSession } from './shared/accounts'

const user = { id: 7, fullName: 'Nguyễn An', email: 'an@example.invalid', phone: null, occupation: null,
  organizationName: null, role: 'User' as const, isActive: true, createdAtUtc: '2026-11-02T00:00:00Z', rowVersion: 'AAAAAAAAAAE=' }
const session: AuthSession = { accessToken: 'test-token', expiresAtUtc: new Date(Date.now() + 1800000).toISOString(), user }
const page = (items: unknown[]) => ({ items, totalCount: items.length, page: 1, pageSize: 12 })
const response = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })
function visit(path: string) {
  const fetcher = globalThis.fetch
  vi.stubGlobal('fetch', (input: RequestInfo | URL, options?: RequestInit) => String(input).endsWith('/api/settings')
    ? Promise.resolve(response({ siteName: 'GIVE-AID', contactEmail: 'contact@example.invalid', logoUrl: null })) : fetcher(input, options))
  return render(<MemoryRouter initialEntries={[path]}><AppRoutes /></MemoryRouter>)
}
afterEach(() => { setSession(null); vi.unstubAllGlobals() })

describe('foundation routes', () => {
  it.each([
    ['/donate', 'Make a difference today'], ['/missing-page', 'The page you are looking for is not here.'],
  ])('renders %s without a backend dependency', (path, heading) => {
    visit(path)
    expect(screen.getByRole('heading', { level: 1, name: heading })).toBeInTheDocument()
  })

  it.each(['/user/profile', '/admin/ngos'])('redirects anonymous visitors at %s to login', path => {
    visit(path)
    expect(screen.getByRole('heading', { name: 'Welcome back' })).toBeInTheDocument()
  })

  it('blocks a normal user at the admin route before fetching administrative data', () => {
    setSession(session); const fetcher = vi.fn(); vi.stubGlobal('fetch', fetcher)
    visit('/admin/ngos')
    expect(screen.getByRole('heading', { name: "Access denied" })).toBeInTheDocument()
    expect(fetcher).not.toHaveBeenCalled()
  })
})

describe('account forms', () => {
  it('rejects mismatched passwords before sending personal data', () => {
    const fetcher = vi.fn(); vi.stubGlobal('fetch', fetcher); visit('/register')
    fireEvent.change(screen.getByLabelText('Password'), { target: { value: 'long-password-123' } })
    fireEvent.change(screen.getByLabelText('Confirm Password'), { target: { value: 'other-password-123' } })
    fireEvent.submit(screen.getByRole('button', { name: 'Create Account' }).closest('form')!)
    expect(screen.getByRole('alert')).toHaveTextContent('The passwords do not match.')
    expect(fetcher).not.toHaveBeenCalled()
  })

  it('registers through the API without a role field and stores the session only in memory', async () => {
    const fetcher = vi.fn((url: string, options?: RequestInit) => { void options; return Promise.resolve(response(url.endsWith('/api/auth/me') ? user : session, 201)) }); vi.stubGlobal('fetch', fetcher); visit('/register')
    fireEvent.change(screen.getByLabelText('Full Name'), { target: { value: user.fullName } })
    fireEvent.change(screen.getByLabelText('Email'), { target: { value: user.email } })
    for (const label of ['Password', 'Confirm Password']) fireEvent.change(screen.getByLabelText(label), { target: { value: 'long-password-123' } })
    fireEvent.submit(screen.getByRole('button', { name: 'Create Account' }).closest('form')!)
    expect(await screen.findByRole('heading', { level: 2, name: 'My Profile' })).toBeInTheDocument()
    expect(fetcher.mock.calls[0][0]).toMatch(/\/api\/auth\/register$/)
    const payload = JSON.parse(String(fetcher.mock.calls[0][1]?.body))
    expect(payload).toMatchObject({ fullName: user.fullName, email: user.email })
    expect(payload).not.toHaveProperty('role'); expect(payload).not.toHaveProperty('confirmPassword')
    expect(getSession()?.user.id).toBe(7)
    fireEvent.click(screen.getByRole('button', { name: 'Sign Out' }))
    expect(getSession()).toBeNull()
    expect(await screen.findByRole('heading', { name: 'Welcome back' })).toBeInTheDocument()
  })

  it('keeps a duplicate-email error visible and allows another attempt', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(response({ title: 'Email đã được sử dụng.' }, 409)))
    visit('/register')
    fireEvent.change(screen.getByLabelText('Full Name'), { target: { value: 'Người dùng' } })
    fireEvent.change(screen.getByLabelText('Password'), { target: { value: 'long-password-123' } })
    fireEvent.change(screen.getByLabelText('Confirm Password'), { target: { value: 'long-password-123' } })
    fireEvent.submit(screen.getByRole('button', { name: 'Create Account' }).closest('form')!)
    expect(await screen.findByRole('alert')).toHaveTextContent('Email đã được sử dụng.')
    expect(screen.getByRole('button', { name: 'Create Account' })).toBeEnabled()
  })

  it('loads the signed-in profile and sends its version when saving', async () => {
    setSession(session)
    const fetcher = vi.fn().mockResolvedValueOnce(response(user)).mockResolvedValueOnce(response({ ...user, fullName: 'Tên mới', rowVersion: 'AAAAAAAAAAI=' }))
    vi.stubGlobal('fetch', fetcher); visit('/user/profile')
    const name = await screen.findByLabelText('Full Name')
    fireEvent.change(name, { target: { value: 'Tên mới' } })
    fireEvent.submit(screen.getByRole('button', { name: 'Save Profile' }).closest('form')!)
    expect(await screen.findByRole('status')).toHaveTextContent('Profile saved.')
    expect(JSON.parse(fetcher.mock.calls[1][1].body)).toMatchObject({ fullName: 'Tên mới', rowVersion: user.rowVersion })
    expect(new Headers(fetcher.mock.calls[1][1].headers).get('Authorization')).toBe('Bearer test-token')
  })
})

describe('NGO and cause screens', () => {
  it('opens an NGO detail and its related programmes from public API data', async () => {
    const ngo = { id: 1, name: 'Tổ chức A', slug: 'to-chuc-a', description: '<script>plain text</script>', isActive: true }
    vi.stubGlobal('fetch', vi.fn((url: string) => Promise.resolve(response(url.includes('/programmes?') ? page([{ id: 3, title: 'Đến trường', slug: 'den-truong', causeName: 'Giáo dục', startsAtUtc: '2026-11-03T00:00:00Z', endsAtUtc: '2026-11-05T00:00:00Z', status: 'Upcoming' }]) : url.includes('/to-chuc-a') ? ngo : page([ngo])))))
    visit('/ngos'); fireEvent.click((await screen.findAllByRole('link', { name: 'Tổ chức A' }))[0])
    expect(await screen.findByRole('heading', { level: 1, name: 'Tổ chức A' })).toBeInTheDocument()
    expect(await screen.findByText('Đến trường')).toBeInTheDocument()
    expect(screen.getByText('<script>plain text</script>')).toBeInTheDocument()
    expect(document.querySelector('main script')).toBeNull()
  })

  it.each(['ngos', 'causes'] as const)('creates %s using the administrative API', async kind => {
    setSession({ ...session, user: { ...user, role: 'Admin' } })
    const fetcher = vi.fn().mockResolvedValueOnce(response({ id: 5 }, 201)).mockResolvedValue(response(page([])))
    vi.stubGlobal('fetch', fetcher); visit(`/admin/${kind}/new`)
    fireEvent.change(screen.getByLabelText(/Public Name/), { target: { value: 'Mục mới' } })
    fireEvent.change(screen.getByLabelText(/Slug/), { target: { value: 'muc-moi' } })
    fireEvent.submit(screen.getByRole('button', { name: "Save Changes" }).closest('form')!)
    await waitFor(() => expect(fetcher).toHaveBeenCalledTimes(2))
    expect(fetcher.mock.calls[0][0]).toMatch(new RegExp(`/api/admin/${kind}$`))
    expect(JSON.parse(fetcher.mock.calls[0][1].body)).toMatchObject({ name: 'Mục mới', slug: 'muc-moi', isActive: true })
    if (kind === 'ngos') expect(JSON.parse(fetcher.mock.calls[0][1].body).email).toBeNull()
    expect(await screen.findByText("No matching results.")).toBeInTheDocument()
  })

  it('hides an NGO and refreshes the administrative list', async () => {
    setSession({ ...session, user: { ...user, role: 'Admin' } })
    const fetcher = vi.fn().mockResolvedValueOnce(response(page([{ id: 2, name: 'Tổ chức B', slug: 'b', isActive: true }])))
      .mockResolvedValueOnce(new Response(null, { status: 204 })).mockResolvedValueOnce(response(page([])))
    vi.stubGlobal('fetch', fetcher); visit('/admin/ngos')
    fireEvent.click(await screen.findByRole('button', { name: 'Hide Tổ chức B' }))
    expect(await screen.findByText('Hidden Tổ chức B.')).toBeInTheDocument()
    expect(fetcher.mock.calls[1][1].method).toBe('DELETE')
    expect(await screen.findByText("No matching results.")).toBeInTheDocument()
  })
})
