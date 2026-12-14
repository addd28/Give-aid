import { pasteArticle, setupArticleDom } from '../test/article'
import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { AppRoutes } from '../App'
import { setSession } from '../auth/session'
import type { AuthSession } from '../shared/accounts'
import type { Programme } from '../shared/website'

const managed = `/api/media/${'a'.repeat(32)}.jpg`
const programme: Programme = {
  id: 4, ngoId: 2, ngoName: 'Education NGO', causeId: 3, causeName: 'Education', title: 'Learning Together', slug: 'learning-together',
  description: 'Existing campaign story', coverImageUrl: managed, location: 'Ho Chi Minh City',
  startsAtUtc: '2027-01-10T02:00:00.000Z', endsAtUtc: '2027-01-15T10:00:00.000Z', status: 'Draft', acceptsDonations: true,
  donationOpensAtUtc: '2026-11-01T00:00:00.000Z', donationClosesAtUtc: '2027-01-09T17:00:00.000Z',
  targetAmount: '1000000.25', currency: 'VND', raisedAmount: '0.00', donorCount: 0, successfulDonationCount: 0, rowVersion: 'AAAAAAAAAAE=',
}
const session: AuthSession = {
  accessToken: 'cover-admin-token', expiresAtUtc: new Date(Date.now() + 1800000).toISOString(),
  user: { id: 5, fullName: 'Cover Admin', email: 'admin@example.invalid', phone: null, occupation: null, organizationName: null,
    role: 'Admin', isActive: true, createdAtUtc: '2026-01-01T00:00:00Z', rowVersion: 'AAAAAAAAAAE=' },
}
const page = (items: unknown[]) => ({ items, totalCount: items.length, page: 1, pageSize: 12 })
const response = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })
type Handler = (url: string, options?: RequestInit) => Response | undefined
function mockApi(handler: Handler = () => undefined) {
  const fetcher = vi.fn((input: RequestInfo | URL, options?: RequestInit) => {
    const url = String(input), custom = handler(url, options)
    if (custom) return Promise.resolve(custom)
    if (url.endsWith('/api/settings')) return Promise.resolve(response({ siteName: 'Give-AID' }))
    if (url.includes('/api/admin/ngos?')) return Promise.resolve(response(page([{ id: 2, name: 'Education NGO', isActive: true }])))
    if (url.includes('/api/admin/causes?')) return Promise.resolve(response(page([{ id: 3, name: 'Education', isActive: true }])))
    if (url.endsWith('/api/admin/programmes/4')) return Promise.resolve(response(programme))
    if (url.includes('/api/admin/programmes?')) return Promise.resolve(response(page([programme])))
    if (url.endsWith(managed)) return Promise.resolve(new Response(new Uint8Array([137, 80, 78, 71]), { headers: { 'Content-Type': 'image/jpeg' } }))
    return Promise.resolve(response({ title: 'Not found' }, 404))
  })
  vi.stubGlobal('fetch', fetcher)
  return fetcher
}
function visit(path: string) { return render(<MemoryRouter initialEntries={[path]}><AppRoutes /></MemoryRouter>) }
function writes(fetcher: ReturnType<typeof mockApi>) { return fetcher.mock.calls.filter(([, options]) => ['POST', 'PUT', 'DELETE'].includes(options?.method || '')) }
function selectFile(file: File | undefined) { fireEvent.change(screen.getByLabelText("Choose Cover Image"), { target: { files: file ? [file] : [] } }) }
function png(name = 'cover.png') {
  return new File([Uint8Array.from(atob('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jfmQAAAAASUVORK5CYII='), value => value.charCodeAt(0))], name, { type: 'image/png' })
}
async function fillNewProgramme() {
  fireEvent.change(await screen.findByLabelText(/Campaign Title/), { target: { value: 'A New Learning Campaign' } })
  fireEvent.change(screen.getByLabelText(/Page URL/), { target: { value: 'new-learning-campaign' } })
  fireEvent.change(screen.getByLabelText(/Summary/), { target: { value: 'A complete campaign description.' } }); await pasteArticle('A complete campaign description.')
  fireEvent.click(screen.getByLabelText("Implementing Organization"))
  fireEvent.click(await screen.findByRole('option', { name: 'Education NGO' }))
  fireEvent.click(screen.getByLabelText("Causes"))
  fireEvent.click(await screen.findByRole('option', { name: 'Education' }))
  fireEvent.change(screen.getByLabelText("Start Date"), { target: { value: '2027-01-10T09:00:00.123' } })
  fireEvent.change(screen.getByLabelText("End Date"), { target: { value: '2027-01-15T17:00:00.456' } })
  fireEvent.click(screen.getByRole('checkbox', { name: /Accept Donations/ }))
  fireEvent.change(screen.getByLabelText("Fundraising Opens"), { target: { value: '2026-11-01T07:00:00.000' } })
  fireEvent.change(screen.getByLabelText("Fundraising Closes"), { target: { value: '2027-01-09T23:59:00.000' } })
  fireEvent.change(screen.getByLabelText(/Goal \(VND\)|Goal \(USD\)/), { target: { value: '9999999999999999.99' } })
}
function save() { fireEvent.submit(screen.getByRole('button', { name: "Save Draft" }).closest('form')!) }

beforeEach(() => {
  setupArticleDom()
  let sequence = 0
  vi.stubGlobal('URL', Object.assign(class extends URL {}, { createObjectURL: vi.fn(() => `blob:cover-preview-${++sequence}`), revokeObjectURL: vi.fn() }))
  vi.spyOn(window, 'confirm').mockReturnValue(true)
  setSession(session)
})

describe('programme editor controls', () => {
  it('searches and pages within one parent selector, selects by keyboard and retains the selection after an empty search', async () => {
    const fetcher = mockApi(url => {
      if (!url.includes('/api/admin/ngos?')) return undefined
      const query = new URL(url).searchParams
      return response(query.get('search') === 'missing' ? page([]) : { ...page(query.get('page') === '2' ? [{ id: 8, name: 'Second page NGO', isActive: true }] : [{ id: 2, name: 'Education NGO', isActive: true }, { id: 9, name: 'Hidden NGO', isActive: false }]), totalCount: 13 })
    })
    visit('/admin/programmes/new')
    const picker = await screen.findByRole('combobox', { name: "Implementing Organization" }, { timeout: 5000 })
    expect(screen.queryByLabelText('Tìm tổ chức')).not.toBeInTheDocument()
    expect(screen.queryByLabelText('Tìm lĩnh vực')).not.toBeInTheDocument()
    fireEvent.click(picker)
    expect(await screen.findByRole('option', { name: /Hidden NGO/ })).toBeDisabled()
    fireEvent.click(screen.getByRole('button', { name: 'Next' }))
    await screen.findByRole('option', { name: 'Second page NGO' })
    fireEvent.keyDown(picker, { key: 'ArrowDown' }); fireEvent.keyDown(picker, { key: 'Enter' })
    expect(picker).toHaveValue('Second page NGO')
    expect(document.querySelector('input[name="ngoId"]')).toHaveValue('8')
    fireEvent.change(picker, { target: { value: 'missing' } })
    await screen.findByText("No matching results.")
    fireEvent.keyDown(picker, { key: 'Escape' })
    expect(picker).toHaveValue('Second page NGO')
    expect(picker).toHaveAttribute('aria-expanded', 'false')
    expect(fetcher.mock.calls.some(([url]) => String(url).includes('page=2'))).toBe(true)
    expect(fetcher.mock.calls.some(([url]) => String(url).includes('search=missing'))).toBe(true)
  })

  it('generates a new slug from the title until the admin edits it', async () => {
    mockApi(); visit('/admin/programmes/new')
    const title = await screen.findByLabelText(/Campaign Title/)
    const slug = screen.getByLabelText(/Page URL/)
    fireEvent.change(title, { target: { value: 'Cùng em đến trường!' } })
    expect(slug).toHaveValue('cung-em-den-truong')
    fireEvent.change(slug, { target: { value: 'school-support' } })
    fireEvent.change(title, { target: { value: 'School Support 2027' } })
    expect(slug).toHaveValue('school-support')
  })

  it('keeps the published path when editing the programme title', async () => {
    mockApi(); visit('/admin/programmes/4/edit')
    fireEvent.change(await screen.findByLabelText(/Campaign Title/), { target: { value: 'Updated title' } })
    expect(screen.getByLabelText(/Page URL/)).toHaveValue(programme.slug)
  })

  it('collapses funding when switched off while preserving saved configuration in the request', async () => {
    const fetcher = mockApi((url, options) => options?.method === 'PUT' && url.endsWith('/api/admin/programmes/4') ? response(programme) : undefined)
    visit('/admin/programmes/4/edit')
    const toggle = await screen.findByRole('checkbox', { name: /Accept Donations/ })
    fireEvent.click(toggle)
    expect(screen.getByLabelText(/Goal \(VND\)|Goal \(USD\)/)).not.toBeVisible()
    fireEvent.click(screen.getByRole('button', { name: /Show Fundraising Settings/ }))
    expect(screen.getByLabelText(/Goal \(VND\)|Goal \(USD\)/)).toHaveValue(programme.targetAmount)
    save(); await screen.findByText(/Campaign saved|Draft saved/)
    const payload = JSON.parse(writes(fetcher)[0][1]!.body as string)
    expect(payload).toMatchObject({ acceptsDonations: false, targetAmount: programme.targetAmount, donationOpensAtUtc: programme.donationOpensAtUtc, donationClosesAtUtc: programme.donationClosesAtUtc })
  })

  it('turns fundraising off when cancelling and submits the existing version', async () => {
    const fetcher = mockApi((url, options) => options?.method === 'PUT' && url.endsWith('/api/admin/programmes/4') ? response(programme) : undefined)
    visit('/admin/programmes/4/edit')
    fireEvent.change(await screen.findByLabelText("Status"), { target: { value: 'Cancelled' } })
    const toggle = screen.getByRole('checkbox', { name: /Accept Donations/ })
    expect(toggle).not.toBeChecked(); expect(toggle).toBeDisabled()
    fireEvent.submit(screen.getByRole('button', { name: "Hide Campaign" }).closest('form')!)
    await screen.findByText(/Campaign saved|Draft saved/)
    expect(JSON.parse(writes(fetcher)[0][1]!.body as string)).toMatchObject({ status: 'Cancelled', acceptsDonations: false, rowVersion: programme.rowVersion })
  })

  it('rejects reversed dates without a save and opens invalid funding fields', async () => {
    const fetcher = mockApi(); visit('/admin/programmes/4/edit')
    const end = await screen.findByLabelText("End Date")
    fireEvent.change(end, { target: { value: '2020-01-01T09:00' } }); save()
    expect(await screen.findByRole('alert')).toHaveTextContent('The end time must follow')
    expect(writes(fetcher)).toHaveLength(0)
    fireEvent.change(end, { target: { value: '2027-01-15T17:00' } })
    fireEvent.change(screen.getByLabelText("Fundraising Closes"), { target: { value: '2020-01-01T09:00' } })
    fireEvent.click(screen.getByRole('checkbox', { name: /Accept Donations/ })); save()
    expect(await screen.findByRole('alert')).toHaveTextContent('The closing time must follow the opening time')
    expect(within(screen.getByRole('region', { name: "Donate" })).getByLabelText("Fundraising Closes")).toBeVisible()
    expect(writes(fetcher)).toHaveLength(0)
  })
})
afterEach(() => { setSession(null); vi.unstubAllGlobals(); vi.restoreAllMocks() })

describe('Admin programme cover selection', () => {
  it('previews a local image without uploading, keeps it when the file chooser is cancelled, and clears it', async () => {
    const fetcher = mockApi(); visit('/admin/programmes/new')
    const input = await screen.findByLabelText("Choose Cover Image")
    const click = vi.spyOn(input, 'click').mockImplementation(() => {})
    fireEvent.click(screen.getByRole('button', { name: "Choose Image" }))
    expect(click).toHaveBeenCalledOnce()
    selectFile(png())
    expect(await screen.findByRole('img', { name: "Cover image preview" })).toHaveAttribute('src', 'blob:cover-preview-1')
    expect(screen.getByText('cover.png')).toBeInTheDocument()
    expect(writes(fetcher)).toHaveLength(0)
    selectFile(undefined)
    expect(screen.getByText('cover.png')).toBeInTheDocument()
    expect(screen.getByRole('img', { name: "Cover image preview" })).toHaveAttribute('src', 'blob:cover-preview-1')
    fireEvent.click(screen.getByRole('button', { name: "Remove Image" }))
    expect(screen.queryByRole('img', { name: "Cover image preview" })).not.toBeInTheDocument()
    await waitFor(() => expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:cover-preview-1'))
    expect(writes(fetcher)).toHaveLength(0)
  })

  it('posts one flat multipart form only on Save, with the original file, exact money text and UTC dates', async () => {
    const fetcher = mockApi((url, options) => url.endsWith('/api/admin/programmes/with-cover') && options?.method === 'POST' ? response({ id: 10 }, 201) : undefined)
    visit('/admin/programmes/new'); await fillNewProgramme()
    const file = png('new-cover.png'); selectFile(file)
    expect(await screen.findByRole('img', { name: "Cover image preview" })).toBeInTheDocument()
    expect(writes(fetcher)).toHaveLength(0)
    save()
    await screen.findByText(/Campaign saved|Draft saved/)
    const calls = writes(fetcher); expect(calls).toHaveLength(1)
    const [url, options] = calls[0]
    expect(url).toBe('http://localhost:5080/api/admin/programmes/with-cover')
    expect(options?.method).toBe('POST')
    const body = options!.body as FormData
    expect(body).toBeInstanceOf(FormData)
    expect(body.get('coverFile')).toBe(file)
    expect(body.get('title')).toBe('A New Learning Campaign')
    expect(body.get('ngoId')).toBe('2'); expect(body.get('causeId')).toBe('3')
    expect(body.get('targetAmount')).toBe('9999999999999999.99')
    expect(body.get('acceptsDonations')).toBe('true'); expect(body.get('currency')).toBe('USD')
    expect(body.get('status')).toBe('Draft'); expect(body.get('coverImageUrl')).toBe('')
    expect(body.get('startsAtUtc')).toBe(new Date('2027-01-10T09:00:00.123').toISOString())
    expect(body.get('endsAtUtc')).toBe(new Date('2027-01-15T17:00:00.456').toISOString())
    expect(body.get('donationClosesAtUtc')).toBe(new Date('2027-01-09T23:59:00.000').toISOString())
    expect(body.has('rowVersion')).toBe(false)
    const headers = new Headers(options?.headers)
    expect(headers.get('Authorization')).toBe('Bearer cover-admin-token')
    expect(headers.has('Content-Type')).toBe(false)
    await waitFor(() => expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:cover-preview-1'))
  })

  it('replaces an existing cover atomically with the programme version in the PUT multipart form', async () => {
    const fetcher = mockApi((url, options) => url.endsWith('/api/admin/programmes/4/with-cover') && options?.method === 'PUT' ? response(programme) : undefined)
    visit('/admin/programmes/4/edit'); await screen.findByDisplayValue(programme.title)
    await screen.findByRole('img', { name: "Cover image preview" })
    const file = png('replacement.png'); selectFile(file)
    expect(writes(fetcher)).toHaveLength(0)
    save(); await screen.findByText(/Campaign saved|Draft saved/)
    const [[url, options]] = writes(fetcher)
    expect(url).toBe('http://localhost:5080/api/admin/programmes/4/with-cover')
    const body = options!.body as FormData
    expect(body.get('coverFile')).toBe(file)
    expect(body.get('rowVersion')).toBe(programme.rowVersion)
    expect(body.get('targetAmount')).toBe(programme.targetAmount)
    expect(body.get('coverImageUrl')).toBe('')
    expect(body.get('startsAtUtc')).toBe(programme.startsAtUtc)
  })

  it('retains the selected local file and form after a 409 so the same image can be retried', async () => {
    let attempts = 0
    const fetcher = mockApi((url, options) => url.endsWith('/api/admin/programmes/4/with-cover') && options?.method === 'PUT'
      ? ++attempts === 1 ? response({ title: 'Dữ liệu đã thay đổi. Vui lòng kiểm tra lại.' }, 409) : response(programme) : undefined)
    visit('/admin/programmes/4/edit'); await screen.findByDisplayValue(programme.title)
    const file = png('retry-cover.png'); selectFile(file); save()
    expect(await screen.findByRole('alert')).toHaveTextContent('Dữ liệu đã thay đổi.')
    expect(screen.getByText('retry-cover.png')).toBeInTheDocument()
    expect(screen.getByDisplayValue(programme.title)).toBeInTheDocument()
    expect(screen.getByRole('img', { name: "Cover image preview" })).toHaveAttribute('src', expect.stringMatching(/^blob:/))
    expect(screen.getByRole('button', { name: "Reload Data" })).toBeEnabled()
    save(); await screen.findByText(/Campaign saved|Draft saved/)
    expect(writes(fetcher)).toHaveLength(2)
    for (const [, options] of writes(fetcher)) {
      const body = options!.body as FormData
      expect(body.get('coverFile')).toBe(file)
      expect(body.get('rowVersion')).toBe(programme.rowVersion)
    }
  })

  it.each([
    ['unsupported type', () => new File(['not an image'], 'cover.svg', { type: 'image/svg+xml' })],
    ['over 5 MB', () => new File([new Uint8Array(5 * 1024 * 1024 + 1)], 'large.png', { type: 'image/png' })],
    ['empty file', () => new File([], 'empty.jpg', { type: 'image/jpeg' })],
  ])('rejects an %s without uploading or replacing the preview', async (_, makeFile) => {
    const fetcher = mockApi(); visit('/admin/programmes/new')
    await screen.findByLabelText("Choose Cover Image")
    selectFile(makeFile())
    expect(await screen.findByRole('alert')).toHaveTextContent('PNG or JPEG')
    expect(screen.queryByRole('img', { name: "Cover image preview" })).not.toBeInTheDocument()
    expect(URL.createObjectURL).not.toHaveBeenCalled()
    expect(writes(fetcher)).toHaveLength(0)
  })

  it.each([managed, 'http://localhost:5080' + managed])('previews a managed cover through an authenticated blob request (%s)', async url => {
    const fetcher = mockApi(path => path.endsWith('/api/admin/programmes/4') ? response({ ...programme, coverImageUrl: url }) : undefined)
    visit('/admin/programmes/4/edit')
    expect(await screen.findByRole('img', { name: "Cover image preview" })).toHaveAttribute('src', 'blob:cover-preview-1')
    const [, options] = fetcher.mock.calls.find(([path]) => path === 'http://localhost:5080' + managed)!
    expect(new Headers(options?.headers).get('Authorization')).toBe('Bearer cover-admin-token')
    expect(options?.credentials).toBe('omit')
    expect(writes(fetcher)).toHaveLength(0)
  })

  it('removes an existing cover through the legacy JSON update without an upload', async () => {
    const fetcher = mockApi((url, options) => url.endsWith('/api/admin/programmes/4') && options?.method === 'PUT' ? response({ ...programme, coverImageUrl: null }) : undefined)
    visit('/admin/programmes/4/edit'); await screen.findByRole('img', { name: "Cover image preview" })
    fireEvent.click(screen.getByRole('button', { name: "Remove Image" })); save()
    await screen.findByText(/Campaign saved|Draft saved/)
    const [[url, options]] = writes(fetcher)
    expect(url).toBe('http://localhost:5080/api/admin/programmes/4')
    expect(typeof options?.body).toBe('string')
    expect(JSON.parse(options!.body as string)).toMatchObject({ coverImageUrl: null, rowVersion: programme.rowVersion })
    expect(new Headers(options?.headers).get('Content-Type')).toBe('application/json')
  })

  it.each(['https://images.example.invalid/original.jpg', 'https://external.example.invalid' + managed])('does not send authorization to an external cover and preserves its URL without a replacement (%s)', async url => {
    const fetcher = mockApi(path => path.endsWith('/api/admin/programmes/4') ? response({ ...programme, coverImageUrl: url }) : undefined)
    visit('/admin/programmes/4/edit')
    expect(await screen.findByRole('img', { name: "Cover image preview" })).toHaveAttribute('src', url)
    expect(fetcher.mock.calls.some(([path]) => String(path).startsWith(new URL(url).origin))).toBe(false)
    save(); await screen.findByText(/Campaign saved|Draft saved/)
    const [[path, options]] = writes(fetcher)
    expect(path).toBe('http://localhost:5080/api/admin/programmes/4')
    expect(JSON.parse(options!.body as string)).toMatchObject({ coverImageUrl: url, rowVersion: programme.rowVersion })
    expect(fetcher.mock.calls.some(([path]) => String(path).startsWith(new URL(url).origin))).toBe(false)
  })
})
