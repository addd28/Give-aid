import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { AppRoutes } from '../App'
import { setSession } from '../auth/session'

const programme = { id: '11', donationCode: 'DON-TEST-P', userId: 7, donorName: "Donor", donorEmail: 'donor@example.invalid', programmeId: 4, programmeSlug: 'school', generalCauseId: null, targetName: 'Cùng đến trường', causeId: 3, causeName: 'Giáo dục', ngoId: 2, ngoName: 'NGO A', amount: '500000.25', status: 'Paid', createdAtUtc: '2026-11-01T00:00:00Z', paidAtUtc: '2026-11-01T00:01:00Z', hasOpenAttempt: false }
const general = { ...programme, id: '12', donationCode: 'DON-TEST-G', programmeId: null, programmeSlug: null, ngoId: null, ngoName: null, generalCauseId: 3, targetName: 'Giáo dục', userId: null, donorEmail: 'guest@example.invalid', amount: '200000.50' }
const stats = { totalCount: 25, paidCount: 2, pendingCount: 23, cancelledCount: 0, expiredCount: 0, paidAmount: '700000.75', programmePaidAmount: '500000.25', generalCausePaidAmount: '200000.50', openAttemptCount: 3, paidDonorCount: 1 }
const group = { programmeId: null, causeId: 3, ngoId: null, name: 'Giáo dục', causeName: 'Giáo dục', ngoName: null, paidAmount: '700000.75', programmePaidAmount: '500000.25', generalCausePaidAmount: '200000.50', paidCount: 2 }
const page = (items: unknown[], totalCount = items.length) => ({ items, totalCount, page: 1, pageSize: 12 })
const response = (value: unknown, status = 200) => new Response(JSON.stringify(value), { status, headers: { 'Content-Type': 'application/json' } })
function mockApi(handler: (url: string) => Response | undefined = () => undefined) {
  const fetcher = vi.fn((url: string) => {
    const custom = handler(url)
    if (custom) return Promise.resolve(custom)
    if (url.endsWith('/api/settings')) return Promise.resolve(response({ siteName: 'Give-AID' }))
    if (url.includes('/api/admin/donations/statistics')) return Promise.resolve(response(stats))
    if (url.includes('/api/admin/donations/breakdown')) return Promise.resolve(response(page([group], 25)))
    if (/\/api\/admin\/donations\/11$/.test(url)) return Promise.resolve(response({ donation: programme, payments: [] }))
    if (url.includes('/api/admin/donations?')) return Promise.resolve(response(page([programme, general], 25)))
    if (url.includes('/api/admin/causes/3')) return Promise.resolve(response({ id: 3, name: 'Giáo dục' }))
    if (url.includes('/api/admin/ngos/2')) return Promise.resolve(response({ id: 2, name: 'NGO A' }))
    if (url.includes('/api/admin/programmes/4')) return Promise.resolve(response({ id: 4, title: 'Cùng đến trường' }))
    if (url.includes('/api/admin/causes?')) return Promise.resolve(response(page([{ id: 3, name: 'Giáo dục' }])))
    if (url.includes('/api/admin/ngos?')) return Promise.resolve(response(page([{ id: 2, name: 'NGO A' }])))
    if (url.includes('/api/admin/programmes?')) return Promise.resolve(response(page([{ id: 4, title: 'Cùng đến trường' }])))
    return Promise.resolve(response({ title: 'Không tìm thấy' }, 404))
  })
  vi.stubGlobal('fetch', fetcher); return fetcher
}
function RouteProbe() { const location = useLocation(); return <output aria-label="Đường dẫn hiện tại">{location.pathname + location.search}</output> }
function visit(path = '/admin/donations') { return render(<MemoryRouter initialEntries={[path]}><RouteProbe /><AppRoutes /></MemoryRouter>) }
beforeEach(() => setSession({ accessToken: 'report-admin', expiresAtUtc: new Date(Date.now() + 1800000).toISOString(), user: { id: 1, fullName: 'Admin', email: 'admin@example.invalid', phone: null, occupation: null, organizationName: null, role: 'Admin', isActive: true, createdAtUtc: '2026-01-01T00:00:00Z', rowVersion: 'version' } }))
afterEach(() => { setSession(null); vi.unstubAllGlobals(); vi.restoreAllMocks() })

describe('admin donation management', () => {
  it('shows the real destination, cause and NGO and keeps unassigned general funds separate', async () => {
    mockApi(); visit()
    const table = await screen.findByRole('table')
    const programmeRow = within(table).getByText(programme.donationCode).closest('tr')!
    const generalRow = within(table).getByText(general.donationCode).closest('tr')!
    expect(within(programmeRow).getByText('NGO A')).toBeInTheDocument()
    expect(within(programmeRow).getByText('Giáo dục')).toBeInTheDocument()
    expect(within(generalRow).getByText("No NGO assigned")).toBeInTheDocument()
    expect(within(generalRow).queryByText('NGO A')).not.toBeInTheDocument()
    const totals = screen.getByRole('region', { name: "Platform Totals" })
    expect(within(totals).getByText(/700,000.75/)).toBeInTheDocument()
    expect(within(totals).getByText(/500,000.25/)).toBeInTheDocument()
    expect(within(totals).getByText(/200,000.50/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /Đánh dấu đã thanh toán/ })).not.toBeInTheDocument()
  })
  it('restores filters from the URL and applies the same scope to list and totals while pagination changes only the list page', async () => {
    const fetcher = mockApi(); visit('/admin/donations?causeId=3&ngoId=2&status=Paid&page=2')
    await screen.findByText(programme.donationCode)
    expect(screen.getByLabelText("Status")).toHaveValue('Paid')
    fireEvent.change(screen.getByLabelText("Search by code, donor, or purpose"), { target: { value: 'DON & TEST' } })
    fireEvent.click(screen.getByRole('button', { name: "Search" }))
    await waitFor(() => expect(fetcher.mock.calls.some(([url]) => { const query = new URL(url).searchParams; return url.includes('/api/admin/donations?') && query.get('page') === '1' && query.get('search') === 'DON & TEST' && query.get('causeId') === '3' && query.get('ngoId') === '2' })).toBe(true))
    expect(fetcher.mock.calls.some(([url]) => url.includes('/statistics?') && new URL(url).searchParams.get('search') === 'DON & TEST')).toBe(true)
    fireEvent.click(await screen.findByRole('button', { name: 'Next' }))
    await waitFor(() => expect(fetcher.mock.calls.filter(([url]) => url.includes('/api/admin/donations?')).at(-1)![0]).toContain('page=2'))
    expect(screen.getByLabelText('Đường dẫn hiện tại')).toHaveTextContent('causeId=3')
  })
  it('clears incompatible NGO/programme filters when switching to general funds', async () => {
    const fetcher = mockApi(); visit('/admin/donations?programmeId=4&ngoId=2&causeId=3')
    await screen.findByText(programme.donationCode)
    fireEvent.change(screen.getByLabelText("Donation Type"), { target: { value: 'GeneralCause' } })
    await waitFor(() => expect(fetcher.mock.calls.some(([url]) => { const q = new URL(url).searchParams; return url.includes('/api/admin/donations?') && q.get('targetType') === 'GeneralCause' && !q.has('programmeId') && !q.has('ngoId') && q.get('causeId') === '3' })).toBe(true))
    expect(screen.getByRole('combobox', { name: "Organizing NGO" })).toBeDisabled()
    expect(screen.getByRole('combobox', { name: "Projects" })).toBeDisabled()
  })
  it('drills into a server summary without broadening the current filters', async () => {
    const fetcher = mockApi(); visit('/admin/donations?view=Cause&causeId=3&programmeId=4&ngoId=2&fromDate=2026-11-01&page=2')
    await screen.findByRole('button', { name: "View Donations" })
    expect(fetcher.mock.calls.some(([url]) => url.includes('/breakdown?') && new URL(url).searchParams.get('page') === '2')).toBe(true)
    fireEvent.click(screen.getByRole('button', { name: "View Donations" }))
    await waitFor(() => expect(screen.getByRole('tab', { name: "Transactions" })).toHaveAttribute('aria-selected', 'true'))
    const latest = new URL(fetcher.mock.calls.filter(([url]) => url.includes('/api/admin/donations?')).at(-1)![0]).searchParams
    expect(Object.fromEntries(latest)).toMatchObject({ causeId: '3', programmeId: '4', ngoId: '2', fromDate: '2026-11-01', status: 'Paid', page: '1' })
  })
  it('keeps the filter and page when opening a donation and returning to the list', async () => {
    mockApi(); visit('/admin/donations?causeId=3&status=Paid&page=2')
    await screen.findByText(programme.donationCode)
    fireEvent.click(screen.getAllByRole('link', { name: "View Details" })[0])
    const classification = await screen.findByRole('region', { name: "Donation Classification" })
    expect(within(classification).getByText('NGO A')).toBeInTheDocument()
    expect(within(classification).getByText('Giáo dục')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('link', { name: "← Manage Donations" }))
    expect(screen.getByLabelText('Đường dẫn hiện tại')).toHaveTextContent('/admin/donations?causeId=3&status=Paid&page=2')
  })
  it('does not invent zero totals when statistics fail and leaves the list usable', async () => {
    mockApi(url => url.includes('/statistics') ? response({ title: 'Chưa tải được thống kê.' }, 503) : undefined); visit()
    const totals = screen.getByRole('region', { name: "Platform Totals" })
    expect(await within(totals).findByRole('alert')).toHaveTextContent('Chưa tải được thống kê.')
    expect(within(totals).queryByText("Paid")).not.toBeInTheDocument()
    expect(await screen.findByText(programme.donationCode)).toBeInTheDocument()
  })
  it('validates date order locally and allows quick filtering for unresolved payments', async () => {
    const fetcher = mockApi(); visit(); await screen.findByText(programme.donationCode)
    fireEvent.click(screen.getByText('More filters'))
    fireEvent.change(screen.getByLabelText("Created From"), { target: { value: '2026-11-12' } })
    fireEvent.change(screen.getByLabelText("Created Through"), { target: { value: '2026-11-11' } })
    const before = fetcher.mock.calls.filter(([url]) => url.includes('/api/admin/donations')).length
    fireEvent.click(screen.getByRole('button', { name: "Search" }))
    expect(await screen.findByRole('alert')).toHaveTextContent('The start date must be on or before')
    expect(fetcher.mock.calls.filter(([url]) => url.includes('/api/admin/donations')).length).toBe(before)
    fireEvent.click(screen.getByRole('button', { name: "Needs Review" }))
    await waitFor(() => expect(fetcher.mock.calls.some(([url]) => url.includes('/api/admin/donations?') && new URL(url).searchParams.get('needsReview') === 'true')).toBe(true))
  })
  it('keeps the selected currency when clearing report filters', async () => {
    const fetcher = mockApi(); visit('/admin/donations?currency=VND&status=Paid&page=2')
    await screen.findByRole('region', { name: 'Filtered Totals' })
    fireEvent.click(screen.getByRole('button', { name: 'Clear Filters' }))
    await waitFor(() => expect(fetcher.mock.calls.filter(([url]) => url.includes('/api/admin/donations?')).at(-1)?.[0])
      .toContain('page=1&pageSize=12&currency=VND'))
    expect(screen.getByLabelText('Currency')).toHaveValue('VND')
    expect(screen.getByRole('region', { name: 'Platform Totals' })).toBeInTheDocument()
  })
})
