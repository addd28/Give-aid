import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AppRoutes } from '../App'
import { setSession } from '../auth/session'
import type { AuthSession, UserProfile } from '../shared/accounts'
import type { AdminDashboard } from './types'

const user: UserProfile = { id: 7, fullName: 'Nguyễn An', email: 'an@example.invalid', role: 'User', isActive: true,
  phone: '0900000000', occupation: 'Kỹ sư', organizationName: 'Nhóm cộng đồng', createdAtUtc: '2026-11-01T00:00:00Z', rowVersion: 'AAAAAAAAAAE=' }
const session: AuthSession = { accessToken: 'workspace-test', expiresAtUtc: new Date(Date.now() + 3600000).toISOString(), user }
const donations = { totalCount: 5, paidCount: 3, pendingCount: 1, cancelledCount: 0, expiredCount: 1, paidAmount: '125.25', programmePaidAmount: '100.10', generalCausePaidAmount: '25.15', paidDonorCount: 1 }
const admin: AdminDashboard = { generatedAtUtc: '2026-11-09T10:00:00Z', donations, userCount: 14, activeUserCount: 13, activeNgoCount: 6, activePartnerCount: 4, draftPageCount: 2, pendingRegistrationCount: 3, openQueryCount: 2, processingPaymentCount: 1,
  programmes: [{ status: 'Ongoing', count: 4 }, { status: 'Draft', count: 2 }], givingTrend: Array.from({ length: 7 }, (_, i) => ({ date: `2026-11-0${i + 3}`, amount: i === 0 ? '0.10' : i === 1 ? '0.20' : '0', count: i < 2 ? 1 : 0 })), recentDonations: [], recentQueries: [] }
const response = (data: unknown, status = 200) => new Response(JSON.stringify(data), { status, headers: { 'Content-Type': 'application/json' } })
function visit(path: string, role: 'Admin' | 'User' | null, handler?: (url: string) => Response | undefined) {
  setSession(role ? { ...session, user: { ...user, role } } : null)
  const fetcher = vi.fn(async (input: RequestInfo | URL) => {
    const url = String(input)
    return handler?.(url) || (url.endsWith('/api/settings') ? response({ siteName: 'GIVE-AID' })
      : url.endsWith('/api/admin/dashboard') ? response(admin) : url.endsWith('/api/auth/me') ? response(user)
        : url.includes('/api/admin/users?') ? response({ items: [user], page: 1, pageSize: 12, totalCount: 1 }) : response({ title: 'Không tìm thấy' }, 404))
  })
  vi.stubGlobal('fetch', fetcher)
  render(<MemoryRouter initialEntries={[path]}><AppRoutes /></MemoryRouter>)
  return fetcher
}
afterEach(() => { setSession(null); vi.unstubAllGlobals() })

describe('workspace dashboards', () => {
  it('shows real admin totals, exact decimal daily sums and links to actionable queues', async () => {
    const fetcher = visit('/admin', 'Admin')
    const paid = await screen.findByRole('link', { name: /Confirmed Donation Total/ })
    expect(paid).toHaveTextContent('125.25')
    expect(screen.getByRole('link', { name: /Active Campaigns/ })).toHaveTextContent('4')
    expect(screen.getByRole('figure', { name: "Confirmed Donation Amount by Day" })).toHaveTextContent('0.10')
    expect(document.querySelector('.dashboard-chart-total')).toHaveTextContent('0.30')
    expect(screen.getByRole('link', { name: /Pending Registrations/ })).toHaveAttribute('href', '/admin/registrations?status=Pending')
    expect(screen.getByRole('link', { name: /Active Campaigns/ })).toHaveAttribute('href', '/admin/programmes?status=Ongoing')
    expect(screen.getByRole('link', { name: 'New volunteer opening' })).toHaveAttribute('href', '/admin/posts/new?kind=VolunteerOpening')
    expect(screen.getByRole('navigation', { name: "Admin navigation" })).toBeInTheDocument()
    expect(document.querySelector('.theme-footer')).not.toBeInTheDocument()
    expect(fetcher.mock.calls.some(([url]) => String(url).endsWith('/api/dashboard/me'))).toBe(false)
    expect(screen.queryByRole('link', { name: 'Hồ sơ cá nhân' })).not.toBeInTheDocument()
    expect(document.querySelector('a[href="/user/profile"]')).not.toBeInTheDocument()
  })
  it('opens the member profile directly inside the website without a dashboard or admin requests', async () => {
    const fetcher = visit('/user', 'User')
    expect(await screen.findByLabelText('Full Name')).toHaveValue(user.fullName)
    expect(screen.getByRole('navigation', { name: 'My Account' })).toBeInTheDocument()
    expect(document.querySelector('.theme-footer')).toBeInTheDocument()
    expect(document.querySelector('.account-shell')).not.toBeInTheDocument()
    expect(document.querySelector('.dashboard-metrics')).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: "Admin navigation" })).not.toBeInTheDocument()
    expect(fetcher.mock.calls.some(([url]) => String(url).includes('/api/admin/'))).toBe(false)
    expect(fetcher.mock.calls.some(([url]) => String(url).endsWith('/api/dashboard/me'))).toBe(false)
  })
  it('returns admins to their dashboard instead of opening a personal profile', async () => {
    const fetcher = visit('/user/profile', 'Admin')
    expect(await screen.findByRole('heading', { level: 1, name: "Admin Overview" })).toBeInTheDocument()
    expect(document.querySelector('a[href="/user/profile"]')).not.toBeInTheDocument()
    expect(fetcher.mock.calls.some(([url]) => String(url).endsWith('/api/auth/me'))).toBe(false)
  })
  it('shows a management link instead of personal profile links for admins on the public website', () => {
    visit('/contact', 'Admin')
    expect(screen.getByRole('link', { name: 'Administration' })).toHaveAttribute('href', '/admin')
    expect(document.querySelector('.theme-footer')).toBeInTheDocument()
    expect(document.querySelector('a[href="/user/profile"]')).not.toBeInTheDocument()
    expect(within(document.querySelector('header')!).queryByRole('link', { name: 'Register' })).not.toBeInTheDocument()
  })
  it('takes a newly signed-in admin straight to administration', async () => {
    const fetcher = visit('/login', null, url => url.endsWith('/api/auth/login') ? response({ ...session, user: { ...user, role: 'Admin' } }) : undefined)
    fireEvent.change(screen.getByLabelText('Email'), { target: { value: user.email } })
    fireEvent.change(screen.getByLabelText('Password'), { target: { value: 'Only-a-test-password!' } })
    fireEvent.submit(screen.getByRole('button', { name: 'Sign In' }).closest('form')!)
    expect(await screen.findByRole('heading', { name: "Admin Overview" })).toBeInTheDocument()
    expect(fetcher.mock.calls.some(([url]) => String(url).endsWith('/api/auth/me'))).toBe(false)
  })
  it('keeps failed metrics absent until a successful retry instead of displaying invented zeroes', async () => {
    let attempts = 0
    visit('/admin', 'Admin', url => url.endsWith('/api/admin/dashboard') && ++attempts === 1 ? response({ title: 'Chưa tải được số liệu' }, 503) : undefined)
    expect(await screen.findByRole('alert')).toHaveTextContent('Chưa tải được số liệu')
    expect(screen.queryByRole('link', { name: /Confirmed Donation Total/ })).not.toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: "Try Again" }))
    expect(await screen.findByRole('link', { name: /Confirmed Donation Total/ })).toHaveTextContent('125.25')
  })
  it('supports a collapsible account menu and signing out without retaining the workspace', async () => {
    visit('/admin', 'Admin')
    const menu = screen.getByRole('button', { name: "Open account menu" })
    menu.focus()
    fireEvent.click(menu); expect(menu).toHaveAttribute('aria-expanded', 'true')
    const dialog = screen.getByRole('dialog', { name: 'Go to a page' })
    expect(within(dialog).getByRole('button', { name: 'Close navigation' })).toHaveFocus()
    fireEvent.change(within(dialog).getByRole('searchbox'), { target: { value: 'gmail' } })
    expect(within(dialog).getByRole('link', { name: 'Gmail' })).toHaveAttribute('href', '/admin/settings/gmail')
    expect(within(dialog).queryByRole('link', { name: 'Donations' })).not.toBeInTheDocument()
    fireEvent.keyDown(dialog, { key: 'Escape' })
    expect(menu).toHaveAttribute('aria-expanded', 'false')
    expect(menu).toHaveFocus()
    fireEvent.click(screen.getByRole('button', { name: "Sign Out" }))
    expect(await screen.findByRole('heading', { name: 'Welcome back' })).toBeInTheDocument()
    expect(document.querySelector('.account-shell')).not.toBeInTheDocument()
  })
  it('restores campaign filters after opening a project and keeps row actions scoped', async () => {
    const programme = { id: 42, title: 'Learning Together', ngoName: 'Learning Foundation', causeName: 'Education',
      status: 'Ongoing', slug: 'learning-together', currency: 'VND', raisedAmount: '1250000', successfulDonationCount: 2 }
    const fetcher = visit('/admin/programmes?search=learning&status=Ongoing&sort=most-funded&page=2', 'Admin', url => {
      if (url.includes('/api/admin/programmes?')) return response({ items: [programme], totalCount: 14, page: 2, pageSize: 12 })
      if (url.endsWith('/api/admin/project-workspaces/42')) return response({ programme, permissions: { content: true, recruitment: false, finance: false, payments: false } })
    })
    const project = await screen.findByRole('link', { name: programme.title })
    fireEvent.click(screen.getByRole('button', { name: `More actions for ${programme.title}` }))
    expect(within(screen.getByRole('region', { name: 'Campaign results' })).getByRole('link', { name: 'Donations' }))
      .toHaveAttribute('href', '/admin/donations?programmeId=42&currency=VND')
    fireEvent.click(project)
    const back = await screen.findByRole('link', { name: '← Campaigns' })
    fireEvent.click(back)
    await screen.findByRole('link', { name: programme.title })
    expect(screen.getByRole('searchbox', { name: 'Find a campaign' })).toHaveValue('learning')
    const requestUrl = fetcher.mock.calls.filter(([url]) => String(url).includes('/api/admin/programmes?')).at(-1)![0]
    expect(Object.fromEntries(new URL(String(requestUrl)).searchParams)).toMatchObject({ search: 'learning', status: 'Ongoing', sort: 'most-funded', page: '2' })
  })
  it('lets admins expand contact details and search members by name or email', async () => {
    const fetcher = visit('/admin/users', 'Admin')
    const expand = await screen.findByRole('button', { name: 'View Details Nguyễn An' })
    expect(screen.queryByText('Kỹ sư')).not.toBeInTheDocument()
    fireEvent.click(expand)
    expect(within(document.getElementById('member-detail-7')!).getByText('Kỹ sư')).toBeInTheDocument()
    fireEvent.change(screen.getByLabelText("Search by name or email"), { target: { value: user.email } })
    fireEvent.submit(screen.getByRole('button', { name: "Search" }).closest('form')!)
    await waitFor(() => expect(fetcher.mock.calls.some(([url]) => String(url).includes('search=an%40example.invalid'))).toBe(true))
    expect(screen.queryByText('Kỹ sư')).not.toBeInTheDocument()
  })
})
