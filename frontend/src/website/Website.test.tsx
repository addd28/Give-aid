import { pasteArticle, setupArticleDom } from '../test/article'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AppRoutes } from '../App'
import { setSession } from '../auth/session'
import type { AuthSession } from '../shared/accounts'
import type { Programme, SiteSettings } from '../shared/website'
import { money } from '../shared/website'

const settings: SiteSettings = { siteName: 'GIVE-AID', logoUrl: null, contactEmail: 'contact@example.invalid', phone: '0123456', address: 'Địa chỉ mẫu', contactContent: 'Kênh liên hệ chính thức', defaultCurrency: 'VND', rowVersion: 'AAAAAAAAAAE=' }
const programme: Programme = { id: 4, ngoId: 2, ngoName: 'Tổ chức A', causeId: 3, causeName: 'Giáo dục', title: 'Đồng hành đến trường', slug: 'den-truong', description: 'Một chương trình từ dữ liệu API', coverImageUrl: null, location: 'Hà Nội', startsAtUtc: '2026-11-10T02:00:00.000Z', endsAtUtc: '2026-11-11T02:00:00.000Z', status: 'Upcoming', acceptsDonations: true, donationOpensAtUtc: '2026-11-01T00:00:00Z', donationClosesAtUtc: '2026-11-09T00:00:00Z', targetAmount: '1000.00', currency: 'VND', raisedAmount: '30.75', donorCount: 1, successfulDonationCount: 2, rowVersion: 'AAAAAAAAAAE=' }
const session: AuthSession = { accessToken: 'admin-test-token', expiresAtUtc: new Date(Date.now() + 1800000).toISOString(), user: { id: 5, fullName: 'Admin', email: 'admin@example.invalid', phone: null, occupation: null, organizationName: null, role: 'Admin', isActive: true, createdAtUtc: '2026-11-02T00:00:00Z', rowVersion: 'AAAAAAAAAAE=' } }
const page = (items: unknown[]) => ({ items, totalCount: items.length, page: 1, pageSize: 12 })
const response = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })
type Handler = (url: string, options?: RequestInit) => Response | undefined
function mockApi(handler: Handler = () => undefined) {
  const fetcher = vi.fn((url: string, options?: RequestInit) => {
    const custom = handler(url, options)
    if (custom) return Promise.resolve(custom)
    if (url.endsWith('/api/settings') || url.endsWith('/api/admin/settings')) return Promise.resolve(response(settings))
    if (/\/api\/(admin\/)?ngos\?/.test(url)) return Promise.resolve(response(page([{ id: 2, name: 'Tổ chức A', isActive: true }])))
    if (/\/api\/(admin\/)?causes\?/.test(url)) return Promise.resolve(response(page([{ id: 3, name: 'Giáo dục', isActive: true }])))
    if (/\/api\/(admin\/)?programmes\?/.test(url)) return Promise.resolve(response(page([programme])))
    if (/\/api\/(admin\/)?programmes\/4$/.test(url) || url.endsWith('/api/programmes/den-truong')) return Promise.resolve(response(programme))
    if (url.includes('/updates?')) return Promise.resolve(response(page([])))
    if (url.includes('/api/pages/')) return Promise.resolve(response({ id: 1, slug: url.split('/').pop(), title: 'Câu chuyện GIVE-AID', body: '<script>Văn bản thuần</script>', isPublished: true, rowVersion: 'AAAAAAAAAAE=' }))
    if (url.includes('/api/admin/pages?') || url.includes('/api/partners?') || url.includes('/api/team?')) return Promise.resolve(response(page([])))
    return Promise.resolve(response({ title: 'Không có dữ liệu' }, 404))
  })
  vi.stubGlobal('fetch', fetcher)
  return fetcher
}
function visit(path: string) { return render(<MemoryRouter initialEntries={[path]}><AppRoutes /></MemoryRouter>) }
afterEach(() => { setSession(null); vi.unstubAllGlobals() })

describe('public website', () => {
  it('preserves all decimal(18,2) digits when formatting money', () => {
    expect(money('9999999999999999.99')).toBe('$9,999,999,999,999,999.99')
    expect(money('30.75')).toBe('$30.75')
  })
  it('filters programmes through the API and displays actual funding data', async () => {
    const fetcher = mockApi(); visit('/programmes')
    expect(await screen.findByRole('heading', { name: programme.title })).toBeInTheDocument()
    expect(screen.getByText(/2 successful donations/)).toBeInTheDocument()
    expect(screen.getByText(/30\.75/)).toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Status'), { target: { value: 'Ongoing' } })
    fireEvent.change(screen.getByLabelText('NGO'), { target: { value: '2' } })
    fireEvent.click(screen.getByRole('button', { name: 'Filter Campaigns' }))
    await waitFor(() => expect(fetcher.mock.calls.some(([url]) => url.includes('status=Ongoing') && url.includes('ngoId=2'))).toBe(true))
  })

  it('opens programme detail and the published result timeline', async () => {
    mockApi(url => url.includes('/den-truong/updates?') ? response(page([{ id: 1, title: 'Kết quả đã công bố', content: 'Nội dung kết quả', updateType: 'Result', publishedAtUtc: '2026-11-02T00:00:00Z' }])) : undefined)
    visit('/programmes/den-truong')
    expect(await screen.findByRole('heading', { level: 1, name: programme.title })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('tab', { name: 'Updates' }))
    expect(await screen.findByText('Kết quả đã công bố')).toBeInTheDocument()
    expect(screen.getByRole('progressbar', { name: 'Fundraising progress: ' + programme.title })).toHaveAttribute('value', '3.075')
    expect(screen.queryByRole('button', { name: /thanh toán/i })).not.toBeInTheDocument()
  })

  it('shows all About sections and escapes page text', async () => {
    mockApi(); visit('/about')
    expect(await screen.findByRole('heading', { name: 'Câu chuyện GIVE-AID' })).toBeInTheDocument()
    expect(screen.getByText('<script>Văn bản thuần</script>')).toBeInTheDocument()
    expect(document.querySelector('main script')).toBeNull()
    for (const name of ['What We Do', 'Our Mission', 'Our Team', 'Get Involved', 'Our Achievements', 'Our Supporters', 'Read About Us'])
      expect(screen.getAllByRole('link', { name }).length).toBeGreaterThan(0)
  })

  it('shows contact information from SiteSettings', async () => {
    mockApi(); visit('/contact')
    expect(await screen.findByText('Kênh liên hệ chính thức')).toBeInTheDocument()
    expect(screen.getByText('Address: Địa chỉ mẫu')).toBeInTheDocument()
    expect(screen.getByText('Phone: 0123456')).toBeInTheDocument()
    expect(screen.getByText(/Official contact email has not been published yet/)).toBeInTheDocument()
    expect(document.querySelector('a[href="mailto:contact@example.invalid"]')).toBeNull()
  })

  it('reports an unpublished page and allows retry', async () => {
    let requests = 0
    mockApi(url => url.includes('/api/pages/about-us') ? (++requests === 1 ? response({ title: 'Trang chưa được công bố.' }, 404) : response({ title: 'Trang đã công bố', body: 'Nội dung mới' })) : undefined)
    visit('/about'); expect(await screen.findByRole('alert')).toHaveTextContent('Trang chưa được công bố.')
    fireEvent.click(screen.getByRole('button', { name: 'Try Again' }))
    expect(await screen.findByRole('heading', { name: 'Trang đã công bố' })).toBeInTheDocument()
  })
})

describe('administrative website forms', () => {
  it('creates a programme with exact money text and UTC dates', async () => {
    setSession(session)
    setupArticleDom();const fetcher = mockApi((url, options) => url.endsWith('/api/admin/programmes') && options?.method === 'POST' ? response({ id: 9 }, 201) : undefined)
    visit('/admin/programmes/new')
    fireEvent.change(await screen.findByLabelText(/Campaign Title/), { target: { value: 'Chương trình mới' } })
    fireEvent.change(await screen.findByLabelText(/Page URL/), { target: { value: 'chuong-trinh-moi' } })
    fireEvent.change(screen.getByLabelText(/Summary/), { target: { value: 'Nội dung mới' } }); await pasteArticle('Nội dung mới')
    fireEvent.click(screen.getByLabelText("Implementing Organization"))
    fireEvent.click(await screen.findByRole('option', { name: 'Tổ chức A' }))
    fireEvent.click(screen.getByLabelText("Causes"))
    fireEvent.click(await screen.findByRole('option', { name: 'Giáo dục' }))
    fireEvent.change(screen.getByLabelText("Start Date"), { target: { value: '2026-11-10T09:00' } })
    fireEvent.change(screen.getByLabelText("End Date"), { target: { value: '2026-11-11T09:00' } })
    fireEvent.click(screen.getByRole('button', { name: /Show Fundraising Settings/ }))
    fireEvent.change(screen.getByLabelText(/Goal \(VND\)|Goal \(USD\)/), { target: { value: '9999999999999999.99' } })
    fireEvent.submit(screen.getByRole('button', { name: "Save Draft" }).closest('form')!)
    await waitFor(() => expect(fetcher.mock.calls.some(([, options]) => options?.method === 'POST')).toBe(true))
    const payload = JSON.parse(fetcher.mock.calls.find(([, options]) => options?.method === 'POST')![1]!.body as string)
    expect(payload).toMatchObject({ ngoId: 2, causeId: 3, targetAmount: '9999999999999999.99', currency: 'USD', status: 'Draft' })
    expect(payload.startsAtUtc).toMatch(/Z$/)
    expect(payload).not.toHaveProperty('createdByUserId')
  })

  it('retains the programme form and offers reload after a 409 conflict', async () => {
    setSession(session)
    mockApi((url, options) => url.endsWith('/api/admin/programmes/4') && options?.method === 'PUT' ? response({ title: 'Dữ liệu đã thay đổi. Vui lòng tải lại.' }, 409) : undefined)
    visit('/admin/programmes/4/edit')
    await screen.findByDisplayValue(programme.title)
    fireEvent.submit(screen.getByRole('button', { name: /Save Draft|Save Changes|Publish/ }).closest('form')!)
    expect(await screen.findByRole('alert')).toHaveTextContent('Dữ liệu đã thay đổi.')
    expect(screen.getByRole('button', { name: "Reload Data" })).toBeEnabled()
  })

  it('publishes a content page using the admin API', async () => {
    setSession(session)
    const fetcher = mockApi((url, options) => url.endsWith('/api/admin/pages') && options?.method === 'POST' ? response({ id: 8 }, 201) : undefined)
    visit('/admin/content/new')
    fireEvent.change(await screen.findByLabelText(/Slug/), { target: { value: 'our-mission' } })
    fireEvent.change(await screen.findByLabelText(/Title · Public/), { target: { value: 'Sứ mệnh' } })
    fireEvent.change(screen.getByLabelText(/Body · Public/), { target: { value: 'Nội dung đã biên tập' } })
    fireEvent.click(screen.getByLabelText("Publish Page"))
    fireEvent.submit(screen.getByRole('button', { name: "Save Changes" }).closest('form')!)
    await waitFor(() => expect(fetcher.mock.calls.some(([, options]) => options?.method === 'POST')).toBe(true))
    expect(JSON.parse(fetcher.mock.calls.find(([, options]) => options?.method === 'POST')![1]!.body as string)).toMatchObject({ slug: 'our-mission', body: 'Nội dung đã biên tập', isPublished: true })
  })

  it('saves settings twice with the latest version and refreshes branding', async () => {
    setSession(session); let current = settings
    const fetcher = mockApi((url, options) => {
      if (url.endsWith('/api/admin/settings') && options?.method === 'PUT') { current = { ...current, ...JSON.parse(options.body as string), rowVersion: current.rowVersion === settings.rowVersion ? 'AAAAAAAAAAI=' : 'AAAAAAAAAAM=' }; return response(current) }
      if (url.endsWith('/api/settings') || url.endsWith('/api/admin/settings')) return response(current)
      return undefined
    })
    visit('/admin/settings')
    fireEvent.change(await screen.findByLabelText(/Website Name/), { target: { value: 'Quỹ cộng đồng' } })
    fireEvent.submit(screen.getByRole('button', { name: "Save Changes" }).closest('form')!)
    expect(await screen.findByRole('status')).toHaveTextContent("Settings saved.")
    expect(await screen.findByRole('link', { name: 'Quỹ cộng đồng — Home' })).toHaveAttribute('href', '/')
    fireEvent.submit(screen.getByRole('button', { name: "Save Changes" }).closest('form')!)
    await waitFor(() => expect(fetcher.mock.calls.filter(([, options]) => options?.method === 'PUT')).toHaveLength(2))
    const last = fetcher.mock.calls.filter(([, options]) => options?.method === 'PUT')[1]
    expect(JSON.parse(last[1]!.body as string).rowVersion).toBe('AAAAAAAAAAI=')
  })

  it('publishes a result update under the selected programme', async () => {
    setSession(session)
    const fetcher = mockApi((url, options) => url.endsWith('/api/admin/programmes/4/updates') && options?.method === 'POST' ? response({ id: 7 }, 201) : undefined)
    visit('/admin/programmes/4/updates/new')
    fireEvent.change(await screen.findByLabelText(/Title · Public/), { target: { value: 'Kết quả chương trình' } })
    fireEvent.change(screen.getByLabelText(/Body · Public/), { target: { value: 'Đã hoàn tất hoạt động' } })
    fireEvent.change(screen.getByLabelText("Update Type"), { target: { value: 'Result' } })
    fireEvent.click(screen.getByLabelText("Publish Now"))
    fireEvent.submit(screen.getByRole('button', { name: "Save Update" }).closest('form')!)
    await waitFor(() => expect(fetcher.mock.calls.some(([, options]) => options?.method === 'POST')).toBe(true))
    const payload = JSON.parse(fetcher.mock.calls.find(([, options]) => options?.method === 'POST')![1]!.body as string)
    expect(payload).toMatchObject({ updateType: 'Result', isPublished: true })
    expect(payload).not.toHaveProperty('publishedAtUtc')
  })

  it.each(['/admin/programmes/new', '/admin/content/new', '/admin/partners/new', '/admin/team/new', '/admin/settings'])('blocks a non-admin at %s', path => {
    setSession({ ...session, user: { ...session.user, role: 'User' } })
    const fetcher = mockApi(); visit(path)
    expect(screen.getByRole('heading', { name: "Access denied" })).toBeInTheDocument()
    expect(fetcher.mock.calls.some(([url]) => url.includes('/api/admin/'))).toBe(false)
  })
})
