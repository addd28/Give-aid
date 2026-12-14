import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AppRoutes } from '../App'
import { setSession } from '../auth/session'

const campaign = { id: 7, ngoId: 2, ngoName: 'Community NGO', causeName: 'Education', title: 'Books for every child', slug: 'books',
  description: 'Published campaign description', coverImageUrl: null, targetAmount: '1000.00', raisedAmount: '125.25',
  successfulDonationCount: 3, status: 'Ongoing', startsAtUtc: '2026-01-01T00:00:00Z', endsAtUtc: '2099-01-01T00:00:00Z',
  acceptsDonations: true, donationOpensAtUtc: '2026-01-01T00:00:00Z', donationClosesAtUtc: '2099-01-01T00:00:00Z' }
const page = (items: unknown[], totalCount = items.length) => ({ items, totalCount, page: 1, pageSize: 12 })
const response = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })
function mockApi(handler: (url: string) => Response | undefined = () => undefined) {
  const fetcher = vi.fn((input: RequestInfo | URL) => {
    const url = String(input), custom = handler(url)
    if (custom) return Promise.resolve(custom)
    if (url.includes('/api/accountability/funds')) return Promise.resolve(response({ currency:'USD',received:'0.00',fees:null,spent:'0.00',remaining:'0.00',asOfUtc:new Date().toISOString(),source:'Recorded USD Sandbox donations',timeline:[] }))
    if (url.includes('/api/accountability/campaigns/')) return Promise.resolve(response([]))
    if (url.includes('/api/checkout')) return Promise.resolve(response({targetName:'Campaign',recipientName:'Approved recipient',canPay:true,currency:'USD',clientId:'test-client',merchantId:'TESTMERCHANT'}))
    if (url.endsWith('/api/settings')) return Promise.resolve(response({ siteName: 'Give-AID', contactEmail: 'contact@example.invalid' }))
    if (url.endsWith('/api/statistics')) return Promise.resolve(response({ totalDonations: '125.25', activeCampaigns: 2, ngoPartners: 4, completedProjects: 1, currency: 'VND' }))
    if (url.endsWith('/api/programmes/books')) return Promise.resolve(response(campaign))
    if (url.includes('/donations?')) return Promise.resolve(response(page([{ donorName: 'Anonymous Donor', isAnonymous: true, amount: '125.25', currency: 'VND', paidAtUtc: '2026-11-04T01:00:00Z' }])))
    if (url.includes('/api/programmes?')) return Promise.resolve(response(page(url.includes('Completed') ? [] : [campaign])))
    if (url.includes('?')) return Promise.resolve(response(page([])))
    return Promise.resolve(response({ title: 'Not published' }, 404))
  })
  vi.stubGlobal('fetch', fetcher); return fetcher
}
function visit(path: string) { return render(<MemoryRouter initialEntries={[path]}><AppRoutes /></MemoryRouter>) }
afterEach(() => { setSession(null); vi.unstubAllGlobals(); vi.restoreAllMocks() })

describe('Give-AID refinement', () => {
  it('uses server totals and charity links without fictional finance claims', async () => {
    mockApi(); visit('/')
    expect(await screen.findByText('Total Donations')).toBeInTheDocument()
    expect(screen.getAllByText(/125\.25/).length).toBeGreaterThan(0)
    expect(screen.getAllByRole('link', { name: 'Explore Campaigns' })[0]).toHaveAttribute('href', '/programmes')
    expect(document.body.textContent).not.toMatch(/85,000|corporate cards|treasury|99\.999|sandbox|AI architect/i)
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  })
  it('keeps API errors visible without replacing failed totals with made-up numbers', async () => {
    mockApi(url => url.endsWith('/statistics') ? response({ title: 'Statistics unavailable' }, 503) : undefined); visit('/')
    expect(await screen.findByText('Statistics unavailable')).toBeInTheDocument()
    expect(screen.queryByText('Total Donations')).not.toBeInTheDocument()
    expect(screen.getAllByRole('button', { name: 'Try Again' }).length).toBeGreaterThan(0)
  })
  it('sends the homepage search to the existing campaign API', async () => {
    const fetcher = mockApi(); visit('/')
    fireEvent.change(screen.getByLabelText('Search campaigns'), { target: { value: 'books & school' } })
    fireEvent.submit(screen.getByRole('button', { name: /Find Campaigns/ }).closest('form')!)
    await waitFor(() => expect(fetcher.mock.calls.some(([url]) => String(url).includes('search=books+%26+school'))).toBe(true))
    expect(screen.getByRole('heading', { level: 1, name: 'Find a campaign to support' })).toBeInTheDocument()
  })
  it('filters public donations and uses keyboard tabs without inventing fund spending', async () => {
    const fetcher = mockApi(); visit('/programmes/books')
    fireEvent.click(await screen.findByRole('tab', { name: 'Donations' }))
    expect(await screen.findByText('Anonymous Donor')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'More filters' }))
    fireEvent.change(screen.getByLabelText('Donor Visibility'), { target: { value: 'true' } })
    fireEvent.change(screen.getByLabelText('Search Public Donor Names'), { target: { value: 'Anonymous' } })
    fireEvent.submit(screen.getByRole('button', { name: 'Filter Donations' }).closest('form')!)
    await waitFor(() => expect(fetcher.mock.calls.some(([url]) => String(url).includes('search=Anonymous&anonymous=true'))).toBe(true))
    const tab = screen.getByRole('tab', { name: 'Donations' })
    fireEvent.keyDown(tab, { key: 'ArrowRight' })
    expect(screen.getByRole('tab', { name: 'Use of Funds' })).toHaveFocus()
    expect(await screen.findByText('No published activity yet')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('tab', { name: 'Updates' }))
    expect(await screen.findByText('No updates have been published yet.')).toBeInTheDocument()
  })
  it('downloads the server report with matching filters rather than exporting only the visible page', async () => {
    const fetcher = mockApi(url => url.includes('/donations/export') ? new Response('Donor,Amount\r\nAnonymous Donor,125.25', { headers: { 'Content-Type': 'text/csv' } }) : undefined)
    const create = vi.fn(() => 'blob:public-report')
    vi.stubGlobal('URL', Object.assign(class extends URL {}, { createObjectURL: create, revokeObjectURL: vi.fn() }))
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {})
    visit('/programmes/books'); fireEvent.click(await screen.findByRole('tab', { name: 'Donations' })); await screen.findByText('Anonymous Donor')
    fireEvent.click(screen.getByRole('button', { name: 'More filters' }))
    fireEvent.change(screen.getByLabelText('Donor Visibility'), { target: { value: 'true' } })
    fireEvent.submit(screen.getByRole('button', { name: 'Filter Donations' }).closest('form')!)
    await screen.findByText('Anonymous Donor')
    fireEvent.click(screen.getByRole('button', { name: 'Export Public Donation Report' }))
    expect(await screen.findByRole('status')).toHaveTextContent('all matching paid donations')
    expect(fetcher.mock.calls.some(([url]) => String(url).endsWith('/donations/export?anonymous=true'))).toBe(true)
    expect(create).toHaveBeenCalled(); expect(click).toHaveBeenCalled()
  })
  it('opens the charity mega-menu from an inner page and links to real routes', async () => {
    mockApi(); visit('/contact')
    fireEvent.click(screen.getAllByRole('button', { name: 'Open Donate menu' })[0])
    const campaignLink = await screen.findByRole('link', { name: /Charity Campaigns Explore goals/ })
    expect(campaignLink).toHaveAttribute('href', '/donate')
    fireEvent.click(campaignLink)
    expect(screen.getByRole('heading', { level: 1, name: 'Make a difference today' })).toBeInTheDocument()
    expect(within(document.querySelector('header')!).queryByText('Corporate Cards')).not.toBeInTheDocument()
  })
  it('reuses published campaign dates for events and provides an honest legal-page fallback', async () => {
    const fetcher = mockApi(); const view = visit('/events')
    await screen.findByRole('heading', { name: campaign.title })
    expect(fetcher.mock.calls.some(([url]) => String(url).includes('status=Upcoming'))).toBe(true)
    view.unmount(); visit('/privacy')
    expect(await screen.findByText(/This document is currently unavailable/)).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Privacy Policy' })).toBeInTheDocument()
  })
  it('locks page scrolling while the mobile drawer is open and restores focus on Escape', async () => {
    mockApi(); visit('/contact')
    const trigger = screen.getByRole('button', { name: 'Open navigation menu' })
    fireEvent.click(trigger)
    expect(trigger).toHaveAttribute('aria-expanded', 'true')
    expect(document.body.style.overflow).toBe('hidden')
    const drawer = document.getElementById('mobile-navigation')!
    const links = within(drawer).getAllByRole('link')
    links.at(-1)!.focus(); fireEvent.keyDown(links.at(-1)!, { key: 'Tab' })
    expect(document.querySelector('[data-mobile-header] a')).toHaveFocus()
    fireEvent.keyDown(trigger, { key: 'Escape' })
    expect(trigger).toHaveAttribute('aria-expanded', 'false')
    expect(document.body.style.overflow).toBe('')
    expect(trigger).toHaveFocus()
  })
})
