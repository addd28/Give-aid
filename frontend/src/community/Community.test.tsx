import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { AppRoutes } from '../App'
import { setSession } from '../auth/session'
import type { AuthSession } from '../shared/accounts'
import type { GalleryImage, Invitation, QueryReply, Registration, SupportQuery } from '../shared/community'

const session: AuthSession = { accessToken: 'community-token', expiresAtUtc: new Date(Date.now() + 1800000).toISOString(),
  user: { id: 7, fullName: 'Member A', email: 'user@example.invalid', phone: null, occupation: null, organizationName: null,
    role: 'User', isActive: true, createdAtUtc: '2026-11-03T00:00:00Z', rowVersion: 'AAAAAAAAAAE=' } }
const programme = { id: 4, title: 'Cùng đến trường', slug: 'den-truong', status: 'Ongoing', endsAtUtc: '2099-01-01T00:00:00Z',
  acceptsDonations: true, donationOpensAtUtc: '2020-01-01T00:00:00Z', donationClosesAtUtc: '2099-01-01T00:00:00Z' }
const registration: Registration = { id: 9, programmeId: 4, programmeTitle: programme.title, programmeSlug: programme.slug,
  userId: 7, userName: 'Member A', userEmail: 'user@example.invalid', message: 'Tôi muốn hỗ trợ', status: 'Pending',
  registeredAtUtc: '2026-11-03T01:00:00Z', reviewedAtUtc: null, reviewerName: null, rowVersion: 'AAAAAAAAAAE=', canCancel: true, canReapply: false }
const query: SupportQuery = { id: 8, userId: 7, userName: 'Member A', subject: 'Hỏi về hoạt động', content: '<script>Văn bản thuần</script>',
  status: 'Open', createdAtUtc: '2026-11-03T01:00:00Z', updatedAtUtc: null, rowVersion: 'AAAAAAAAAAE=' }
const reply: QueryReply = { id: 1, queryId: 8, senderUserId: 2, senderName: 'Admin', isAdmin: true, content: 'Phản hồi từ quản trị', createdAtUtc: '2026-11-03T02:00:00Z' }
const invitation: Invitation = { id: 6, senderUserId: 7, senderName: 'Member A', recipientEmail: 'friend@example.invalid', programmeId: null,
  programmeTitle: null, message: 'Invite a Friend', sendStatus: 'Pending', attemptCount: 0, lastError: null, nextAttemptAtUtc: '2026-11-03T01:00:00Z', sentAtUtc: null, createdAtUtc: '2026-11-03T01:00:00Z', canRetry: false }
const image: GalleryImage = { id: 5, programmeId: 4, programmeUpdateId: null, programmeTitle: programme.title, updateTitle: null,
  imageUrl: `/api/media/${'a'.repeat(32)}.png`, caption: 'Cùng sẻ chia', displayOrder: 0, createdAtUtc: '2026-11-03T01:00:00Z' }
const page = (items: unknown[], totalCount = items.length) => ({ items, totalCount, page: 1, pageSize: 12 })
const response = (body: unknown, status = 200) => new Response(status === 204 ? null : JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })
type Handler = (url: string, options?: RequestInit) => Response | Promise<Response> | undefined
function mockApi(handler: Handler = () => undefined) {
  const fetcher = vi.fn((url: string, options?: RequestInit) => {
    const custom = handler(url, options)
    if (custom) return Promise.resolve(custom)
    if (url.endsWith('/api/invitations/settings')) return Promise.resolve(response({ maxPerHour: 5, resendCooldownMinutes: 10, maxAttempts: 3, deliveryAvailable: false, deliveryNotice: 'Dịch vụ email đang tắt. Lời mời được lưu chờ gửi, chưa được gửi email.' }))
    if (url.endsWith('/api/settings')) return Promise.resolve(response({ siteName: 'GIVE-AID', contactEmail: 'contact@example.invalid' }))
    if (/\/api\/(admin\/)?programmes\?/.test(url)) return Promise.resolve(response(page([programme])))
    if (url.endsWith('/api/programmes/den-truong') || url.endsWith('/api/admin/programmes/4')) return Promise.resolve(response(programme))
    if (/\/api\/(admin\/)?queries\/8\?*$/.test(url)) return Promise.resolve(response(query))
    if (url.includes('/queries/8/replies?')) return Promise.resolve(response(page([reply])))
    if (url.includes('/updates?')) return Promise.resolve(response(page([{ id: 12, programmeId: 4, title: 'Kết quả nháp', isPublished: false }])))
    if (/\/api\/(admin\/)?(registrations|queries|invitations|gallery)\?/.test(url)) return Promise.resolve(response(page([])))
    if (url.includes('/api/media/')) return Promise.resolve(new Response(new Uint8Array([137, 80, 78, 71]), { headers: { 'Content-Type': 'image/png' } }))
    return Promise.resolve(response({ title: 'Không tìm thấy dữ liệu.' }, 404))
  })
  vi.stubGlobal('fetch', fetcher); return fetcher
}
function visit(path: string) { return render(<MemoryRouter initialEntries={[path]}><AppRoutes /></MemoryRouter>) }
function admin() { setSession({ ...session, user: { ...session.user, role: 'Admin' } }) }
function posts(fetcher: ReturnType<typeof mockApi>, method = 'POST') { return fetcher.mock.calls.filter(([, options]) => options?.method === method) }
beforeEach(() => {
  vi.stubGlobal('URL', Object.assign(class extends URL {}, { createObjectURL: vi.fn(() => 'blob:private-gallery'), revokeObjectURL: vi.fn() }))
})
afterEach(() => { setSession(null); vi.unstubAllGlobals(); vi.restoreAllMocks() })

describe('community permissions and registrations', () => {
  it('opens a compact registration dialog with eligible choices and keeps the draft on close', async () => {
    setSession(session)
    const ended = { ...programme, id: 10, title: 'Ended activity', status: 'Ongoing', endsAtUtc: '2020-01-01T00:00:00Z' }
    const completed = { ...programme, id: 11, title: 'Completed activity', status: 'Completed' }
    const fetcher = mockApi(url => url.includes('/api/programmes?') ? response(page([programme, ended, completed])) : url.includes('/api/registrations?') ? response(page([registration])) : undefined)
    visit('/user/registrations')
    expect(await screen.findByRole('button', { name: 'Cancel Registration' })).toBeInTheDocument()
    expect(screen.queryByRole('combobox', { name: 'Choose an activity' })).not.toBeInTheDocument()
    const trigger = screen.getByRole('button', { name: 'Register Your Interest' })
    trigger.focus(); fireEvent.click(trigger)
    const choice = await screen.findByRole('option', { name: programme.title })
    expect(choice).toHaveValue('4')
    expect(screen.queryByRole('option', { name: ended.title })).not.toBeInTheDocument()
    expect(screen.queryByRole('option', { name: completed.title })).not.toBeInTheDocument()
    fireEvent.change(screen.getByRole('combobox', { name: 'Choose an activity' }), { target: { value: '4' } })
    fireEvent.change(screen.getByLabelText('Interests / Message'), { target: { value: 'I can help' } })
    fireEvent.keyDown(screen.getByRole('dialog'), { key: 'Escape' })
    expect(trigger).toHaveFocus()
    fireEvent.click(trigger)
    expect(screen.getByLabelText('Interests / Message')).toHaveValue('I can help')
    expect(screen.getByRole('combobox', { name: 'Choose an activity' })).toHaveValue('4')
    expect(posts(fetcher)).toHaveLength(0)
  })
  it('shows campaign-wide counts, filters by campaign, and opens contact drafts without sending', async () => {
    admin()
    const contact = { ...registration, userPhone: '+84 900 123 456', programmeTitle: 'Learning & Care' }
    const summary = { total: 27, pending: 12, approved: 10, rejected: 3, cancelled: 2 }
    const fetcher = mockApi(url => url.includes('/api/admin/registrations?')
      ? response({ ...page([contact], 10), summary }) : undefined)
    visit('/admin/registrations?programmeId=4&status=Approved')
    await screen.findByText('10 matching registrations · Showing 1–1.')
    const stats = screen.getByLabelText("Registration Summary")
    expect(within(stats).getByText('27')).toBeInTheDocument()
    expect(within(stats).getByText('12')).toBeInTheDocument()
    expect(await screen.findByRole('combobox', { name: "Filter by Campaign" })).toHaveValue(programme.title)
    expect(screen.getByRole('link', { name: "Call" })).toHaveAttribute('href', 'tel:+84900123456')
    const gmail = new URL(screen.getByRole('link', { name: "Open Gmail" }).getAttribute('href')!)
    expect(gmail.searchParams.get('to')).toBe(registration.userEmail)
    expect(gmail.searchParams.get('su')).toContain('Learning & Care')
    expect(gmail.searchParams.get('body')).toContain(registration.userName)
    expect(screen.getByRole('link', { name: "Send Email" }).getAttribute('href')).toMatch(/^mailto:/)
    fireEvent.click(screen.getByRole('button', { name: "Clear Campaign Filter" }))
    await waitFor(() => expect(fetcher.mock.calls.some(([url]) => url.includes('/api/admin/registrations?') && !new URL(url).searchParams.has('programmeId'))).toBe(true))
    expect(posts(fetcher)).toHaveLength(0)
    expect(posts(fetcher, 'PUT')).toHaveLength(0)
  })
  it('keeps campaign filters across pagination and shows missing contact honestly', async () => {
    admin()
    const fetcher = mockApi(url => url.includes('/api/admin/registrations?')
      ? response({ ...page([registration], 27), summary: { total: 27, pending: 27, approved: 0, rejected: 0, cancelled: 0 } }) : undefined)
    visit('/admin/registrations?programmeId=4&status=Pending&search=Member')
    await screen.findByText("Not provided")
    expect(screen.queryByRole('link', { name: "Call" })).not.toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: /Next/ }))
    await waitFor(() => expect(fetcher.mock.calls.some(([url]) => {
      const query = new URL(url).searchParams
      return url.includes('/api/admin/registrations?') && query.get('page') === '2' && query.get('programmeId') === '4' && query.get('status') === 'Pending' && query.get('search') === 'Member'
    })).toBe(true))
  })
  it.each(['/user/registrations', '/user/queries', '/user/queries/8', '/user/invitations'])('requires login at %s', path => {
    const fetcher = mockApi(); visit(path)
    expect(screen.getByRole('heading', { name: 'Welcome back' })).toBeInTheDocument()
    expect(fetcher.mock.calls.some(([url]) => /\/api\/(registrations|queries|invitations)/.test(url))).toBe(false)
  })
  it.each(['/admin/registrations', '/admin/queries', '/admin/invitations', '/admin/gallery'])('blocks a normal user at %s', path => {
    setSession(session); const fetcher = mockApi(); visit(path)
    expect(screen.getByRole('heading', { name: "Access denied" })).toBeInTheDocument()
    expect(fetcher.mock.calls.some(([url]) => url.includes('/api/admin/'))).toBe(false)
  })
  it('submits interest to the preset programme and displays its server status', async () => {
    setSession(session); let rows: Registration[] = []
    const fetcher = mockApi((url, options) => {
      if (url.endsWith('/api/registrations') && options?.method === 'POST') { rows = [registration]; return response(registration, 201) }
      return url.includes('/api/registrations?') ? response(page(rows)) : undefined
    })
    visit('/user/registrations?programme=den-truong')
    await screen.findByRole('option', { name: programme.title })
    fireEvent.change(screen.getByLabelText('Interests / Message'), { target: { value: 'Tôi muốn hỗ trợ' } })
    fireEvent.submit(screen.getByRole('button', { name: 'Submit Registration' }).closest('form')!)
    expect(await screen.findByRole('button', { name: 'Cancel Registration' })).toBeInTheDocument()
    expect(JSON.parse(posts(fetcher)[0][1]!.body as string)).toEqual({ programmeId: 4, message: 'Tôi muốn hỗ trợ' })
  })
  it('cancels and reapplies with the same registration and current row version', async () => {
    setSession(session); let row = registration
    const fetcher = mockApi((url, options) => {
      if (url.endsWith('/cancel')) { row = { ...row, status: 'Cancelled', canCancel: false, canReapply: true, rowVersion: 'AAAAAAAAAAI=' }; return response(row) }
      if (url.endsWith('/api/registrations') && options?.method === 'POST') { row = { ...row, status: 'Pending', canCancel: true, canReapply: false }; return response(row) }
      return url.includes('/api/registrations?') ? response(page([row])) : undefined
    })
    visit('/user/registrations')
    fireEvent.click(await screen.findByRole('button', { name: 'Cancel Registration' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Register Again' }))
    await screen.findByRole('button', { name: 'Cancel Registration' })
    expect(JSON.parse(posts(fetcher)[0][1]!.body as string)).toEqual({ rowVersion: registration.rowVersion })
    expect(JSON.parse(posts(fetcher)[1][1]!.body as string)).toEqual({ programmeId: 4, message: registration.message, rowVersion: 'AAAAAAAAAAI=' })
  })
  it('prevents interest submission for a completed preset programme', async () => {
    setSession(session)
    const fetcher = mockApi(url => url.endsWith('/api/programmes/den-truong') || url.includes('/api/programmes?')
      ? response(url.includes('?') ? page([{ ...programme, status: 'Completed' }]) : { ...programme, status: 'Completed' }) : undefined)
    visit('/user/registrations?programme=den-truong')
    await screen.findByText('This campaign is no longer accepting registrations. Please choose another campaign.')
    expect(screen.getByRole('button', { name: 'Submit Registration' })).toBeDisabled()
    fireEvent.submit(screen.getByRole('button', { name: 'Submit Registration' }).closest('form')!)
    expect(posts(fetcher)).toHaveLength(0)
  })
  it('reloads a stale admin decision and sends the refreshed version on retry', async () => {
    admin(); let stale = true; let row = registration
    const fetcher = mockApi((url, options) => {
      if (url.endsWith('/api/admin/registrations/9') && options?.method === 'PUT') {
        if (stale) { stale = false; row = { ...row, rowVersion: 'AAAAAAAAAAI=' }; return response({ title: 'Dữ liệu đã thay đổi. Tải lại để xử lý.' }, 409) }
        row = { ...row, status: 'Approved' }; return response(row)
      }
      return url.includes('/api/admin/registrations?') ? response(page([row])) : undefined
    })
    visit('/admin/registrations'); fireEvent.click(await screen.findByRole('button', { name: "Approve" }))
    await screen.findByText('Dữ liệu đã thay đổi. Tải lại để xử lý.')
    fireEvent.click(await screen.findByRole('button', { name: "Approve" }))
    await waitFor(() => expect(posts(fetcher, 'PUT')).toHaveLength(2))
    expect(JSON.parse(posts(fetcher, 'PUT')[1][1]!.body as string)).toEqual({ status: 'Approved', rowVersion: 'AAAAAAAAAAI=' })
  })
})

describe('admin support inbox', () => {
  it('keeps separate drafts when switching threads and preserves filters in navigation', async () => {
    admin()
    const other = { ...query, id: 9, userId: 10, userName: 'Thành viên B', subject: 'Hỏi về quyên góp' }
    mockApi(url => {
      if (url.includes('/api/admin/queries?')) return response(page([query, other]))
      if (url.endsWith('/api/admin/queries/9')) return response(other)
      if (url.includes('/queries/9/replies?')) return response(page([]))
    })
    visit('/admin/queries/8?status=Open')
    const firstDraft = await screen.findByLabelText("Your Reply")
    fireEvent.change(firstDraft, { target: { value: 'Đang soạn cho A' } })
    const linkB = screen.getByRole('link', { name: /Thành viên B/ })
    expect(linkB).toHaveAttribute('href', '/admin/queries/9?status=Open')
    fireEvent.click(linkB)
    await screen.findByRole('heading', { name: 'Thành viên B' })
    expect(screen.getByLabelText("Your Reply")).toHaveValue('')
    fireEvent.change(screen.getByLabelText("Your Reply"), { target: { value: 'Đang soạn cho B' } })
    fireEvent.click(screen.getByRole('link', { name: /Member A/ }))
    await screen.findByRole('heading', { name: 'Member A' })
    expect(screen.getByLabelText("Your Reply")).toHaveValue('Đang soạn cho A')
    expect(document.querySelector('.support-inbox')).toHaveAttribute('data-selected', 'true')
  })
  it('keeps a stale draft and retries with the refreshed row version without submitting during IME composition', async () => {
    admin(); let row = query; let stale = true
    const fetcher = mockApi((url, options) => {
      if (url.endsWith('/api/admin/queries/8')) return response(row)
      if (url.endsWith('/api/admin/queries/8/replies') && options?.method === 'POST') {
        if (stale) { stale = false; row = { ...row, rowVersion: 'AAAAAAAAAAI=' }; return response({ title: 'Đã có phản hồi mới.' }, 409) }
        return response(row)
      }
    })
    visit('/admin/queries/8')
    const textarea = await screen.findByLabelText("Your Reply")
    fireEvent.change(textarea, { target: { value: '  Tôi sẽ hỗ trợ bạn  ' } })
    await screen.findByText(reply.content)
    fireEvent.keyDown(textarea, { key: 'Enter', isComposing: true })
    fireEvent.keyDown(textarea, { key: 'Enter', shiftKey: true })
    expect(posts(fetcher)).toHaveLength(0)
    fireEvent.click(screen.getByRole('button', { name: "Send Reply" }))
    await screen.findByText('Đã có phản hồi mới.')
    expect(textarea).toHaveValue('  Tôi sẽ hỗ trợ bạn  ')
    await waitFor(() => expect(screen.getByRole('button', { name: "Send Reply" })).toBeEnabled())
    fireEvent.click(screen.getByRole('button', { name: "Send Reply" }))
    await screen.findByText("Reply sent.")
    expect(JSON.parse(posts(fetcher)[1][1]!.body as string)).toEqual({ content: 'Tôi sẽ hỗ trợ bạn', rowVersion: 'AAAAAAAAAAI=' })
    expect(textarea).toHaveValue('')
  })
  it('loads older replies in chronological order without duplicates and includes the initial request', async () => {
    admin()
    const older = { ...reply, id: 2, isAdmin: false, senderName: query.userName, content: 'Tin nhắn cũ hơn', createdAtUtc: '2026-11-03T01:30:00Z' }
    mockApi(url => url.includes('/queries/8/replies?') ? response(page(url.includes('page=2&') ? [older, reply] : [reply], 2)) : undefined)
    visit('/admin/queries/8')
    await screen.findByText(reply.content)
    fireEvent.click(screen.getByRole('button', { name: "Load Older Messages" }))
    await screen.findByText(older.content)
    const log = screen.getByRole('log')
    expect(within(log).getAllByRole('article').map(article => article.querySelector('.support-message-bubble > p')?.textContent)).toEqual([query.content, older.content, reply.content])
    expect(within(log).getAllByText(reply.content)).toHaveLength(1)
    expect(screen.queryByRole('button', { name: "Load Older Messages" })).not.toBeInTheDocument()
    expect(log.querySelector('script')).toBeNull()
  })
  it('searches member names and filters status on the server', async () => {
    admin(); const fetcher = mockApi()
    visit('/admin/queries')
    await screen.findByText("No matching conversations.")
    fireEvent.change(screen.getByLabelText("Search by name or subject"), { target: { value: 'Nguyễn An' } })
    fireEvent.submit(screen.getByRole('search', { name: "Find a Conversation" }))
    fireEvent.change(screen.getByLabelText("Filter by Conversation Status"), { target: { value: 'Open' } })
    await waitFor(() => expect(fetcher.mock.calls.some(([url]) => url.includes(`search=${encodeURIComponent('Nguyễn An')}`) && url.includes('status=Open') && url.includes('page=1'))).toBe(true))
  })
})

describe('support conversations', () => {
  it('keeps questions visible first and retains the new-question draft when closing the dialog', async () => {
    setSession(session)
    mockApi(url => url.includes('/api/queries?') ? response(page([query])) : undefined)
    visit('/user/queries')
    expect(await screen.findByText(query.subject)).toBeInTheDocument()
    expect(screen.queryByLabelText('Subject')).not.toBeInTheDocument()
    const trigger = screen.getByRole('button', { name: 'New Question' })
    trigger.focus(); fireEvent.click(trigger)
    expect(screen.getByRole('dialog', { name: 'New Question' })).toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Subject'), { target: { value: 'Draft subject' } })
    fireEvent.change(screen.getByLabelText('Your Question'), { target: { value: 'Keep these details' } })
    fireEvent.keyDown(screen.getByRole('dialog'), { key: 'Escape' })
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    expect(trigger).toHaveFocus()
    expect(document.body.style.overflow).not.toBe('hidden')
    fireEvent.click(trigger)
    expect(screen.getByLabelText('Subject')).toHaveValue('Draft subject')
    expect(screen.getByLabelText('Your Question')).toHaveValue('Keep these details')
  })
  it('preserves question filters on detail navigation and returns with the same filters', async () => {
    setSession(session)
    const fetcher = mockApi(url => url.includes('/api/queries?') ? response(page([query], 25)) : undefined)
    visit('/user/queries?page=2&search=help&status=Open')
    fireEvent.click(await screen.findByText(query.subject))
    await screen.findByLabelText('Your Reply')
    const thread = document.querySelector('.member-question-thread')!
    expect(within(thread as HTMLElement).getByRole('link', { name: 'My Questions' })).toHaveAttribute('href', '/user/queries?page=2&search=help&status=Open')
    fireEvent.click(within(thread as HTMLElement).getByRole('link', { name: 'My Questions' }))
    await screen.findByText(query.subject)
    expect(screen.getByRole('searchbox', { name: 'Search' })).toHaveValue('help')
    expect(screen.getByRole('combobox', { name: 'Status' })).toHaveValue('Open')
    expect(fetcher.mock.calls.some(([url]) => url.includes('/api/queries?') && new URL(url).searchParams.get('page') === '2')).toBe(true)
    fireEvent.change(screen.getByRole('combobox', { name: 'Status' }), { target: { value: 'Closed' } })
    await waitFor(() => expect(fetcher.mock.calls.some(([url]) => url.includes('/api/queries?') && new URL(url).searchParams.get('page') === '1' && new URL(url).searchParams.get('status') === 'Closed')).toBe(true))
  })
  it('keeps the draft and displays a failed question submission as an error', async () => {
    setSession(session)
    mockApi((url, options) => url.endsWith('/api/queries') && options?.method === 'POST' ? response({ title: 'Please try again later.' }, 503) : undefined)
    visit('/user/queries'); fireEvent.click(screen.getByRole('button', { name: 'New Question' }))
    fireEvent.change(screen.getByLabelText('Subject'), { target: { value: 'Need help' } })
    fireEvent.change(screen.getByLabelText('Your Question'), { target: { value: 'Please help with my activity.' } })
    fireEvent.submit(screen.getByRole('button', { name: 'Submit Question' }).closest('form')!)
    expect(await screen.findByRole('alert')).toHaveTextContent('Please try again later.')
    expect(screen.getByLabelText('Your Question')).toHaveValue('Please help with my activity.')
    expect(screen.getByRole('dialog')).toBeInTheDocument()
  })
  it('refreshes a member conversation and removes reply controls when it has closed', async () => {
    setSession(session); let closed = false
    mockApi(url => url.endsWith('/api/queries/8') ? response({ ...query, status: closed ? 'Closed' : 'Open' }) : undefined)
    visit('/user/queries/8')
    await screen.findByLabelText('Your Reply')
    await waitFor(() => expect(screen.getByRole('button', { name: 'Refresh conversation' })).toBeEnabled())
    closed = true
    fireEvent.click(screen.getByRole('button', { name: 'Refresh conversation' }))
    expect(await screen.findByText('This conversation is closed')).toBeInTheDocument()
    expect(screen.queryByLabelText('Your Reply')).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Send Reply' })).not.toBeInTheDocument()
  })
  it('creates a question without owner/status fields and escapes original content', async () => {
    setSession(session)
    const fetcher = mockApi((url, options) => url.endsWith('/api/queries') && options?.method === 'POST' ? response(query, 201) : undefined)
    visit('/user/queries')
    fireEvent.click(screen.getByRole('button', { name: 'New Question' }))
    fireEvent.change(screen.getByLabelText('Subject'), { target: { value: query.subject } })
    fireEvent.change(screen.getByLabelText('Your Question'), { target: { value: query.content } })
    fireEvent.submit(screen.getByRole('button', { name: 'Submit Question' }).closest('form')!)
    expect(await screen.findByText(query.content)).toBeInTheDocument(); expect(document.querySelector('main script')).toBeNull()
    expect(JSON.parse(posts(fetcher)[0][1]!.body as string)).toEqual({ subject: query.subject, content: query.content })
    expect(await screen.findByText(reply.content)).toBeInTheDocument()
  })
  it('retains a drafted reply across a stale-write reload and then uses the new version', async () => {
    setSession(session); let row = query; let stale = true
    const fetcher = mockApi((url, options) => {
      if (url.endsWith('/api/queries/8/replies') && options?.method === 'POST') {
        row = { ...row, rowVersion: 'AAAAAAAAAAI=' }
        if (stale) { stale = false; return response({ title: 'Hội thoại đã thay đổi.' }, 409) }
        return response(row)
      }
      return url.endsWith('/api/queries/8') ? response(row) : undefined
    })
    visit('/user/queries/8')
    fireEvent.change(await screen.findByLabelText('Your Reply'), { target: { value: 'Tôi cần thêm thông tin' } })
    fireEvent.submit(screen.getByRole('button', { name: 'Send Reply' }).closest('form')!)
    await screen.findByText('Hội thoại đã thay đổi.')
    expect(await screen.findByLabelText('Your Reply')).toHaveValue('Tôi cần thêm thông tin')
    fireEvent.submit(screen.getByRole('button', { name: 'Send Reply' }).closest('form')!)
    await waitFor(() => expect(posts(fetcher)).toHaveLength(2))
    expect(JSON.parse(posts(fetcher)[1][1]!.body as string)).toEqual({ content: 'Tôi cần thêm thông tin', rowVersion: 'AAAAAAAAAAI=' })
  })
  it('lets admin close a conversation and hides reply controls from the resulting closed thread', async () => {
    admin(); let row = query
    const fetcher = mockApi((url, options) => {
      if (url.endsWith('/status') && options?.method === 'PUT') { row = { ...row, status: 'Closed' }; return response(row) }
      return url.endsWith('/api/admin/queries/8') ? response(row) : undefined
    })
    visit('/admin/queries/8')
    fireEvent.change(await screen.findByLabelText("Review Status"), { target: { value: 'Closed' } })
    fireEvent.submit(screen.getByRole('button', { name: "Save Status" }).closest('form')!)
    await screen.findByText("This conversation is closed. Reopen it to reply.")
    expect(screen.queryByRole('button', { name: "Send Reply" })).not.toBeInTheDocument()
    expect(JSON.parse(posts(fetcher, 'PUT')[0][1]!.body as string)).toEqual({ status: 'Closed', rowVersion: query.rowVersion })
    expect(screen.getByText(reply.content)).toBeInTheDocument()
  })
  it('reports a forbidden-owner lookup without displaying a conversation', async () => {
    setSession(session); mockApi(url => url.includes('/api/queries/8') ? response({ title: 'Không tìm thấy câu hỏi của bạn.' }, 404) : undefined)
    visit('/user/queries/8'); await screen.findAllByText('Không tìm thấy câu hỏi của bạn.')
    expect(screen.queryByText(query.subject)).not.toBeInTheDocument(); expect(screen.queryByLabelText('Your Reply')).not.toBeInTheDocument()
  })
})

describe('member Gmail sharing and legacy admin history', () => {
  const unavailable: [string, Record<string, unknown>][] = [
    ['donations disabled', { acceptsDonations: false }],
    ['fundraising closed', { donationClosesAtUtc: '2020-01-02T00:00:00Z' }],
    ['fundraising not opened', { donationOpensAtUtc: '2098-01-01T00:00:00Z' }],
    ['missing funding date', { donationClosesAtUtc: null }],
    ['completed', { status: 'Completed' }],
    ['cancelled', { status: 'Cancelled' }],
    ['activity ended', { endsAtUtc: '2020-01-02T00:00:00Z' }],
  ]
  it('shows only campaigns currently eligible for donation invitations', async () => {
    setSession(session)
    const rows = unavailable.map(([title, changes], index) => ({ ...programme, ...changes, id: 20 + index, title }))
    const fetcher = mockApi(url => url.includes('/api/programmes?') ? response(page([programme, ...rows])) : undefined)
    visit('/user/invitations')
    expect(await screen.findByRole('button', { name: programme.title })).toBeInTheDocument()
    for (const row of rows) expect(screen.queryByRole('button', { name: row.title })).not.toBeInTheDocument()
    const queries = fetcher.mock.calls.filter(([url]) => url.includes('/api/programmes?')).map(([url]) => new URL(url).searchParams)
    expect(queries.every(query => query.get('acceptsDonations') === 'true')).toBe(true)
    expect(queries.map(query => query.get('status')).sort()).toEqual(['Ongoing', 'Upcoming'])
    expect(posts(fetcher)).toHaveLength(0)
  })
  it.each(unavailable)('rejects a direct invitation preset when %s', async (_, changes) => {
    setSession(session)
    mockApi(url => url.endsWith('/api/programmes/den-truong') ? response({ ...programme, ...changes }) : undefined)
    visit('/user/invitations?programme=den-truong')
    expect(await screen.findByText('This campaign is not currently open for donation invitations.')).toBeInTheDocument()
    const section = screen.getByRole('region', { name: 'Choose a Campaign to Share' })
    expect(within(section).queryByRole('button', { name: 'Share' })).not.toBeInTheDocument()
    expect(within(section).queryByRole('link', { name: 'Invite via Gmail' })).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Choose Another Campaign' })).toHaveAttribute('href', '/user/invitations')
  })
  it('can reach eligible results on later pages and resets pagination when searching', async () => {
    setSession(session)
    const fetcher = mockApi(url => {
      if (!url.includes('/api/programmes?')) return
      const query = new URL(url).searchParams
      return query.get('page') === '2' ? response(page([programme], 7)) : response(page([{ ...programme, acceptsDonations: false, title: 'Disabled campaign' }], 7))
    })
    visit('/user/invitations')
    fireEvent.click(await screen.findByRole('button', { name: 'Load more campaigns' }))
    expect(await screen.findByRole('button', { name: programme.title })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Disabled campaign' })).not.toBeInTheDocument()
    fireEvent.change(screen.getByRole('searchbox', { name: 'Find a Campaign' }), { target: { value: 'school & meals' } })
    await waitFor(() => expect(fetcher.mock.calls.some(([url]) => url.includes('/api/programmes?') && new URL(url).searchParams.get('page') === '1' && new URL(url).searchParams.get('search') === 'school & meals')).toBe(true))
    expect(screen.queryByRole('button', { name: programme.title })).not.toBeInTheDocument()
  })
  it('revalidates a selected campaign rather than trusting stale list data', async () => {
    setSession(session)
    mockApi(url => url.endsWith('/api/programmes/den-truong') ? response({ ...programme, acceptsDonations: false }) : undefined)
    visit('/user/invitations')
    fireEvent.click(await screen.findByRole('button', { name: programme.title }))
    await screen.findByText('This campaign is no longer open for donation invitations. Please choose another campaign.')
    expect(within(screen.getByRole('region', { name: 'Choose a Campaign to Share' })).queryByRole('button', { name: 'Share' })).not.toBeInTheDocument()
  })
  it('removes an open campaign sharing panel when the donation window expires', async () => {
    vi.useFakeTimers()
    try {
      setSession(session)
      const closing = { ...programme, donationClosesAtUtc: new Date(Date.now() + 1000).toISOString() }
      mockApi(url => url.includes('/api/programmes?') ? response(page([closing])) : url.endsWith('/api/programmes/den-truong') ? response(closing) : undefined)
      await act(async () => { visit('/user/invitations') })
      await act(async () => { fireEvent.click(screen.getByRole('button', { name: programme.title })) })
      const section = screen.getByRole('region', { name: 'Choose a Campaign to Share' })
      fireEvent.click(within(section).getByRole('button', { name: 'Share' }))
      expect(within(section).getByRole('link', { name: 'Invite via Gmail' })).toBeInTheDocument()
      await act(async () => { await vi.advanceTimersByTimeAsync(1001) })
      expect(within(section).queryByRole('link', { name: 'Invite via Gmail' })).not.toBeInTheDocument()
      expect(within(section).queryByRole('button', { name: 'Copy Link' })).not.toBeInTheDocument()
      expect(screen.getByText('This campaign is no longer open for donation invitations. Please choose another campaign.')).toBeInTheDocument()
    } finally { vi.useRealTimers() }
  })
  it('offers homepage sharing without calling SMTP/history APIs or asking for recipients', async () => {
    setSession(session); const fetcher = mockApi(); visit('/user/invitations')
    await screen.findByRole('button', { name: programme.title })
    const home = screen.getByRole('region', { name: 'Share Give-AID' })
    fireEvent.click(within(home).getByRole('button', { name: 'Share' }))
    const gmail = within(home).getByRole('link', { name: 'Invite via Gmail' })
    const params = new URL(gmail.getAttribute('href')!).searchParams
    expect(params.get('body')).toContain(window.location.origin + '/')
    expect(params.has('to')).toBe(false)
    expect(gmail).toHaveAttribute('target', '_blank')
    expect(screen.queryByLabelText('Email người nhận')).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: "Refresh Delivery History" })).not.toBeInTheDocument()
    expect(screen.queryByText(/SMTP|hàng đợi|Sent/)).not.toBeInTheDocument()
    expect(fetcher.mock.calls.some(([url]) => /\/api\/(admin\/)?invitations/.test(url))).toBe(false)
  })
  it('returns a guest to the selected campaign sharing page after login', async () => {
    const fetcher = mockApi((url, options) => url.endsWith('/api/auth/login') && options?.method === 'POST' ? response(session) : undefined)
    visit('/user/invitations?programme=den-truong')
    fireEvent.change(screen.getByLabelText('Email'), { target: { value: session.user.email } })
    fireEvent.change(screen.getByLabelText('Password'), { target: { value: 'synthetic password' } })
    fireEvent.submit(screen.getByRole('button', { name: 'Sign In' }).closest('form')!)
    const view = await screen.findByRole('link', { name: 'View Campaign: ' + programme.title })
    expect(view).toHaveAttribute('href', '/programmes/den-truong')
    expect(fetcher.mock.calls.some(([url]) => /\/api\/invitations/.test(url))).toBe(false)
  })
  it('selects real public list results and changes the Gmail target when selecting another campaign', async () => {
    setSession(session)
    const second = { ...programme, id: 8, title: 'Cùng giúp đỡ & sẻ chia', slug: 'se-chia' }
    const fetcher = mockApi(url => url.includes('/api/programmes?') ? response(page([programme, second])) : url.endsWith('/api/programmes/se-chia') ? response(second) : undefined)
    visit('/user/invitations')
    fireEvent.click(await screen.findByRole('button', { name: programme.title }))
    const section = screen.getByRole('region', { name: 'Choose a Campaign to Share' })
    fireEvent.click(await within(section).findByRole('button', { name: 'Share' }))
    expect(new URL(within(section).getByRole('link', { name: 'Invite via Gmail' }).getAttribute('href')!).searchParams.get('body')).toContain('/programmes/den-truong')
    fireEvent.click(screen.getByRole('button', { name: 'Close Sharing' }))
    fireEvent.click(screen.getByRole('button', { name: second.title }))
    fireEvent.click(await within(section).findByRole('button', { name: 'Share' }))
    const params = new URL(within(section).getByRole('link', { name: 'Invite via Gmail' }).getAttribute('href')!).searchParams
    expect(params.get('su')).toBe('Join me in supporting ' + second.title)
    expect(params.get('body')).toContain('/programmes/se-chia')
    expect(params.get('body')).not.toContain('/programmes/den-truong')
    expect(params.has('to')).toBe(false)
    expect(posts(fetcher)).toHaveLength(0)
  })
  it('does not offer an unavailable preset campaign and allows another selection', async () => {
    setSession(session)
    mockApi(url => url.endsWith('/api/programmes/private') ? response({ title: 'Chiến dịch không công khai.' }, 404) : undefined)
    visit('/user/invitations?programme=private')
    await screen.findByText('Chiến dịch không công khai.')
    expect(screen.queryByRole('link', { name: /View Campaign:/ })).not.toBeInTheDocument()
    fireEvent.click(screen.getByRole('link', { name: 'Choose Another Campaign' }))
    fireEvent.click(await screen.findByRole('button', { name: programme.title }))
    expect(await screen.findByRole('link', { name: 'View Campaign: ' + programme.title })).toBeInTheDocument()
  })
  it('keeps the legacy administrator history and bounded retry separate', async () => {
    admin(); let row: Invitation = { ...invitation, sendStatus: 'Failed', attemptCount: 1, lastError: 'SMTP chưa xác nhận.', canRetry: true }
    const fetcher = mockApi((url, options) => {
      if (url.endsWith('/api/admin/invitations/6/retry') && options?.method === 'POST') { row = { ...row, sendStatus: 'Pending', canRetry: false }; return response(row) }
      return url.includes('/api/admin/invitations?') ? response(page([row])) : undefined
    })
    visit('/admin/invitations'); fireEvent.click(await screen.findByRole('button', { name: "Retry" }))
    await screen.findByText(/Pending · 1\/3/)
    expect(JSON.parse(posts(fetcher)[0][1]!.body as string)).toEqual({})
    expect(screen.queryByRole('button', { name: "Retry" })).not.toBeInTheDocument()
  })
})

describe('gallery public access and authenticated management', () => {
  it('shows one static caption per saved card and opens editors only on demand', async () => {
    admin(); mockApi(url => url.includes('/api/admin/gallery?') ? response(page([image], 25)) : undefined)
    visit('/admin/gallery')
    const card = await screen.findByRole('figure', { name: 'Photo 5' })
    expect(within(card).getAllByText(image.caption!)).toHaveLength(1)
    expect(within(card).queryByRole('textbox')).not.toBeInTheDocument()
    expect(within(card).queryByRole('spinbutton')).not.toBeInTheDocument()
    expect(within(card).getByText('Order 0')).toBeInTheDocument()
    expect(await screen.findByRole('heading', { name: 'Saved Images 25' })).toBeInTheDocument()
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  })
  it('searches and loads more programme choices in one dropdown without submitting the upload', async () => {
    admin()
    const choices = Array.from({ length: 6 }, (_, index) => ({ ...programme, id: index + 10, title: `Projects ${index + 1}` }))
    const last = { ...programme, id: 99, title: 'Chương trình thứ bảy' }
    const fetcher = mockApi(url => {
      if (!url.includes('/api/admin/programmes?')) return
      const query = new URL(url).searchParams
      return response(page(query.get('search') ? [last] : query.get('page') === '2' ? [last] : choices, query.get('search') ? 1 : 7))
    })
    visit('/admin/gallery'); fireEvent.click(screen.getByRole('button', { name: "Upload Image" }))
    const dialog = screen.getByRole('dialog')
    const combo = within(dialog).getByRole('combobox', { name: "Choose a Campaign" })
    fireEvent.focus(combo)
    await within(dialog).findByRole('option', { name: choices[0].title })
    fireEvent.click(within(dialog).getByRole('button', { name: "Load More Campaigns" }))
    expect(await within(dialog).findByRole('option', { name: last.title })).toBeInTheDocument()
    expect(within(within(dialog).getByRole('listbox', { name: "Choose a Campaign" })).getAllByRole('option')).toHaveLength(7)
    fireEvent.change(combo, { target: { value: 'học & sẻ chia' } })
    await within(dialog).findByRole('option', { name: last.title })
    fireEvent.keyDown(combo, { key: 'ArrowDown' }); fireEvent.keyDown(combo, { key: 'Enter' })
    expect(combo).toHaveValue(last.title)
    expect(combo).toHaveAttribute('aria-expanded', 'false')
    expect(within(dialog).getByRole('button', { name: "Upload Image" })).toBeEnabled()
    expect(fetcher.mock.calls.some(([url]) => url.includes('page=2&pageSize=6&search='))).toBe(true)
    expect(fetcher.mock.calls.some(([url]) => new URL(url).searchParams.get('search') === 'học & sẻ chia')).toBe(true)
    await waitFor(() => expect(fetcher.mock.calls.some(([url]) => url.includes('/api/admin/gallery?') && url.includes('programmeId=99'))).toBe(true))
    expect(posts(fetcher)).toHaveLength(0)
  })
  it('dismisses the upload with Escape, backdrop and close, restores focus and resets local fields', async () => {
    admin(); const fetcher = mockApi(); visit('/admin/gallery?programme=4')
    const trigger = await screen.findByRole('button', { name: "Upload Image" })
    trigger.focus(); fireEvent.click(trigger)
    let dialog = screen.getByRole('dialog')
    fireEvent.change(within(dialog).getByLabelText(/Public Caption/), { target: { value: "Draft" } })
    fireEvent(dialog, new Event('cancel', { cancelable: true }))
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    expect(trigger).toHaveFocus()
    expect(document.body.style.overflow).toBe('')
    fireEvent.click(trigger); dialog = screen.getByRole('dialog')
    expect(within(dialog).getByLabelText(/Public Caption/)).toHaveValue('')
    expect(within(dialog).getByLabelText("Display order")).toHaveValue(0)
    fireEvent.click(dialog, { clientX: -10, clientY: -10 })
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    fireEvent.click(trigger)
    fireEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Close upload image' }))
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    expect(posts(fetcher)).toHaveLength(0)
  })
  it('previews and removes a local file without uploading, and revokes the preview URL', async () => {
    admin(); const fetcher = mockApi(); visit('/admin/gallery')
    fireEvent.click(screen.getByRole('button', { name: "Upload Image" }))
    const dialog = screen.getByRole('dialog')
    fireEvent.change(within(dialog).getByLabelText("Image File"), { target: { files: [new File(['sample'], 'photo.png', { type: 'image/png' })] } })
    expect(await within(dialog).findByRole('img', { name: "Selected Image Preview" })).toHaveAttribute('src', 'blob:private-gallery')
    expect(within(dialog).getByText('photo.png')).toBeInTheDocument()
    fireEvent.click(within(dialog).getByRole('button', { name: "Remove Selected Image" }))
    await waitFor(() => expect(within(dialog).queryByRole('img')).not.toBeInTheDocument())
    expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:private-gallery')
    expect(posts(fetcher)).toHaveLength(0)
  })
  it('keeps the existing multipart payload when a file is dropped onto the upload area', async () => {
    admin(); const fetcher = mockApi((url, options) => url.endsWith('/api/admin/gallery') && options?.method === 'POST' ? response(image, 201) : undefined)
    visit('/admin/gallery?programme=4')
    fireEvent.click(await screen.findByRole('button', { name: "Upload Image" }))
    const dialog = screen.getByRole('dialog')
    const input = within(dialog).getByLabelText("Image File")
    const file = new File(['dropped file'], 'dropped.jpg', { type: 'image/jpeg' })
    // jsdom has no DataTransfer constructor; emulate the browser's assignable FileList.
    Object.defineProperty(input, 'files', { configurable: true, writable: true, value: [] })
    fireEvent.drop(input.closest('label')!, { dataTransfer: { files: [file] } })
    await within(dialog).findByRole('img', { name: "Selected Image Preview" })
    expect(posts(fetcher)).toHaveLength(0)
    fireEvent.submit(within(dialog).getByRole('button', { name: "Upload Image" }).closest('form')!)
    await waitFor(() => expect(posts(fetcher)).toHaveLength(1))
    const payload = posts(fetcher)[0][1]!.body as FormData
    expect((payload.get('file') as File).name).toBe('dropped.jpg')
    expect(payload.get('programmeId')).toBe('4')
    expect(payload.has('programmeUpdateId')).toBe(false)
  })
  it('blocks dismissal during upload and retains the file and caption after API failure for retry', async () => {
    admin(); let attempts = 0; let finish: ((value: Response) => void) | undefined
    const fetcher = mockApi((url, options) => {
      if (url.endsWith('/api/admin/gallery') && options?.method === 'POST') {
        if (++attempts === 1) return new Promise<Response>(resolve => { finish = resolve })
        return response(image, 201)
      }
    })
    visit('/admin/gallery?programme=4')
    fireEvent.click(await screen.findByRole('button', { name: "Upload Image" }))
    const dialog = screen.getByRole('dialog')
    fireEvent.change(within(dialog).getByLabelText("Image File"), { target: { files: [new File(['image'], 'retry.png', { type: 'image/png' })] } })
    fireEvent.change(within(dialog).getByLabelText(/Public Caption/), { target: { value: 'Giữ nội dung này' } })
    fireEvent.submit(within(dialog).getByRole('button', { name: "Upload Image" }).closest('form')!)
    expect(within(dialog).getByRole('button', { name: "Uploading…" })).toBeDisabled()
    expect(within(dialog).getByRole('button', { name: 'Close upload image' })).toBeDisabled()
    fireEvent(dialog, new Event('cancel', { cancelable: true }))
    expect(screen.getByRole('dialog')).toBe(dialog)
    await waitFor(() => expect(posts(fetcher)).toHaveLength(1))
    finish!(response({ title: 'Ảnh chưa hợp lệ, vui lòng kiểm tra.' }, 400))
    await within(dialog).findByText('Ảnh chưa hợp lệ, vui lòng kiểm tra.')
    expect(within(dialog).getByLabelText(/Public Caption/)).toHaveValue('Giữ nội dung này')
    expect(within(dialog).getByText('retry.png')).toBeInTheDocument()
    fireEvent.submit(within(dialog).getByRole('button', { name: "Upload Image" }).closest('form')!)
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(posts(fetcher)).toHaveLength(2)
    expect((posts(fetcher)[1][1]!.body as FormData).get('caption')).toBe('Giữ nội dung này')
  })
  it('preserves edit drafts on an API error even when the list refreshes', async () => {
    admin(); let attempts = 0
    const fetcher = mockApi((url, options) => {
      if (url.endsWith('/api/admin/gallery/5') && options?.method === 'PUT') return ++attempts === 1 ? response({ title: 'Chưa lưu được chú thích.' }, 409) : response(image)
      return url.includes('/api/admin/gallery?') ? response(page([image])) : undefined
    })
    visit('/admin/gallery'); fireEvent.click(await screen.findByRole('button', { name: 'Edit Image 5' }))
    const dialog = screen.getByRole('dialog')
    fireEvent.change(within(dialog).getByLabelText(/Caption 5 · Public/), { target: { value: 'Bản chỉnh sửa' } })
    fireEvent.change(within(dialog).getByLabelText('Image Order 5'), { target: { value: '3' } })
    fireEvent.submit(within(dialog).getByRole('button', { name: 'Save Image 5' }).closest('form')!)
    await within(dialog).findByText('Chưa lưu được chú thích.')
    expect(within(dialog).getByLabelText(/Caption 5 · Public/)).toHaveValue('Bản chỉnh sửa')
    expect(within(dialog).getByLabelText('Image Order 5')).toHaveValue(3)
    fireEvent.submit(within(dialog).getByRole('button', { name: 'Save Image 5' }).closest('form')!)
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(JSON.parse(posts(fetcher, 'PUT')[1][1]!.body as string)).toEqual({ caption: 'Bản chỉnh sửa', displayOrder: 3 })
  })
  it('renders public image URLs with escaped captions', async () => {
    mockApi(url => url.includes('/api/gallery?') ? response(page([{ ...image, caption: '<script>Photo công khai</script>' }])) : undefined)
    visit('/gallery')
    expect(await screen.findByRole('img', { name: '<script>Photo công khai</script>' })).toHaveAttribute('src', expect.stringContaining(image.imageUrl))
    expect(document.querySelector('main script')).toBeNull()
  })
  it.each(['programme', 'update'])('uploads multipart data with exactly one %s owner and previews through authenticated blob fetch', async mode => {
    admin(); let rows: GalleryImage[] = []
    const fetcher = mockApi((url, options) => {
      if (url.endsWith('/api/admin/gallery') && options?.method === 'POST') { rows = [image]; return response(image, 201) }
      return url.includes('/api/admin/gallery?') ? response(page(rows)) : undefined
    })
    const view = visit('/admin/gallery?programme=4'); await screen.findByRole('combobox', { name: "Filter by Campaign" })
    fireEvent.click(screen.getByRole('button', { name: "Upload Image" }))
    if (mode === 'update') { fireEvent.click(screen.getByText("Add Image to Campaign", { selector: 'summary' })); fireEvent.change(screen.getByLabelText("Attach Image To"), { target: { value: 'update' } }); fireEvent.click(await screen.findByRole('button', { name: 'Kết quả nháp · Draft' })) }
    fireEvent.change(screen.getByLabelText("Image File"), { target: { files: [new File(['test bytes'], 'sample.png', { type: 'image/png' })] } })
    fireEvent.change(screen.getByLabelText(/Public Caption/), { target: { value: image.caption } })
    fireEvent.submit(within(screen.getByRole('dialog')).getByRole('button', { name: "Upload Image" }).closest('form')!)
    expect(await screen.findByRole('img', { name: image.caption! })).toHaveAttribute('src', 'blob:private-gallery')
    const call = posts(fetcher)[0]; const payload = call[1]!.body as FormData
    expect(payload).toBeInstanceOf(FormData); expect(payload.get(mode === 'programme' ? 'programmeId' : 'programmeUpdateId')).toBe(mode === 'programme' ? '4' : '12')
    expect(payload.has(mode === 'programme' ? 'programmeUpdateId' : 'programmeId')).toBe(false)
    expect(payload.get('displayOrder')).toBe('0')
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    expect(new Headers(call[1]!.headers).has('Content-Type')).toBe(false)
    const read = fetcher.mock.calls.find(([url]) => url.endsWith(image.imageUrl))!
    expect(new Headers(read[1]!.headers).get('Authorization')).toBe('Bearer community-token')
    view.unmount(); expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:private-gallery')
  })
  it('rejects active SVG before sending an upload', async () => {
    admin(); const fetcher = mockApi(); visit('/admin/gallery?programme=4'); await screen.findByRole('combobox', { name: "Filter by Campaign" })
    fireEvent.click(screen.getByRole('button', { name: "Upload Image" }))
    fireEvent.change(screen.getByLabelText("Image File"), { target: { files: [new File(['<svg/>'], 'a.svg', { type: 'image/svg+xml' })] } })
    fireEvent.submit(within(screen.getByRole('dialog')).getByRole('button', { name: "Upload Image" }).closest('form')!)
    expect(screen.getByRole('alert')).toHaveTextContent('PNG or JPEG'); expect(posts(fetcher)).toHaveLength(0)
  })
  it('edits caption/order and requires a distinct confirmation before deleting an image', async () => {
    admin(); let rows = [image]
    const fetcher = mockApi((url, options) => {
      if (url.endsWith('/api/admin/gallery/5') && options?.method === 'PUT') return response(image)
      if (url.endsWith('/api/admin/gallery/5') && options?.method === 'DELETE') { rows = []; return response(null, 204) }
      return url.includes('/api/admin/gallery?') ? response(page(rows)) : undefined
    })
    visit('/admin/gallery'); fireEvent.click(await screen.findByRole('button', { name: 'Edit Image 5' }))
    fireEvent.change(screen.getByLabelText(/Caption 5 · Public/), { target: { value: 'Chú thích mới' } })
    fireEvent.change(screen.getByLabelText('Image Order 5'), { target: { value: '2' } })
    fireEvent.submit(screen.getByRole('button', { name: 'Save Image 5' }).closest('form')!)
    await waitFor(() => expect(posts(fetcher, 'PUT')).toHaveLength(1))
    expect(JSON.parse(posts(fetcher, 'PUT')[0][1]!.body as string)).toEqual({ caption: 'Chú thích mới', displayOrder: 2 })
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    fireEvent.click(await screen.findByRole('button', { name: 'Delete Image 5' })); expect(posts(fetcher, 'DELETE')).toHaveLength(0)
    fireEvent.click(screen.getByRole('button', { name: 'Confirm Image Deletion 5' }))
    await screen.findByText("No photos yet."); expect(posts(fetcher, 'DELETE')).toHaveLength(1)
  })
})
