import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, useLocation, useNavigate } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AppRoutes } from '../App'
import { setSession } from '../auth/session'
import { checkoutInfo,testResponse as response } from '../test/sandbox'
function Probe(){const l=useLocation(),n=useNavigate();return <><output aria-label="Current route">{l.pathname+l.search}</output><button onClick={()=>n(-1)}>Browser back</button><button onClick={()=>n(1)}>Browser forward</button></>}
const campaign = {
  id: 1, ngoId: 3, ngoName: 'Learning Foundation', causeId: 2, causeName: 'Education',
  title: 'Learning Together', slug: 'learning', description: 'School supplies for students.',
  status: 'Ongoing', currency: 'USD', acceptsDonations: true,
  startsAtUtc: '2020-01-01T00:00:00Z', endsAtUtc: '2099-01-01T00:00:00Z',
  donationOpensAtUtc: '2020-01-01T00:00:00Z', donationClosesAtUtc: '2099-01-01T00:00:00Z',
  raisedAmount: '0.00', targetAmount: '100.00',
}
function visit(path: string, respond?: (url: string, options?: RequestInit) => Response | undefined) {
  const info = checkoutInfo({ targetName: campaign.title, recipientName: campaign.ngoName })
  const fetcher = vi.fn(async (url: string, options?: RequestInit) => {
    const custom = respond?.(url, options)
    if (custom) return custom
    if (url.endsWith('/api/settings')) return response({ siteName: 'Give-AID' })
    if (url.includes('/api/checkout')) return response(info)
    if (url.endsWith('/api/programmes/learning')) return response(campaign)
    if (url.includes('/api/accountability/campaigns/')) return response([])
    return response({ items: [], totalCount: 0, page: 1, pageSize: 12 })
  })
  vi.stubGlobal('fetch', fetcher)
  render(<MemoryRouter initialEntries={[path]}><Probe /><AppRoutes /></MemoryRouter>)
  return fetcher
}
afterEach(()=>{setSession(null);vi.unstubAllGlobals();sessionStorage.clear()})
describe('Sandbox donation navigation',()=>{
  it('routes navbar support directly to Give-AID',()=>{visit('/');for(const link of screen.getAllByRole('link',{name:'Donate to Give-AID'}))expect(link).toHaveAttribute('href','/support-giveaid')})
  it('uses the Sandbox checkout on a completed VND campaign when the API offers it', async () => {
    const created = { id: '42', guestAccessToken: 'a'.repeat(43) }
    const fetcher = visit('/programmes/learning', url => {
      if (url === '/api/programmes/learning' || url.endsWith('/api/programmes/learning'))
        return response({ ...campaign, status: 'Completed', currency: 'VND', acceptsDonations: false, donationOpensAtUtc: null, donationClosesAtUtc: null })
      if (url.includes('/api/checkout?programmeId=1'))
        return response(checkoutInfo({ targetName: campaign.title, recipientName: 'Sandbox merchant', isCampaignSandboxTest: true }))
      if (url.endsWith('/api/guest-donations/checkout')) return response({ checkoutToken: 'sample-checkout', expiresAtUtc: '2099-01-01T00:00:00Z' })
      if (url.endsWith('/api/guest-donations')) return response(created)
      if (url.endsWith('/api/guest-donations/42')) return response({
        donation: { ...created, targetName: campaign.title, amount: '10.00', currency: 'USD', status: 'Pending', isCampaignSandboxTest: true },
        payments: [],
      })
    })
    fireEvent.click(await screen.findByRole('link', { name: 'Donate to This Campaign' }))
    const dialog = within(await screen.findByRole('dialog'))
    expect(await dialog.findByText(/Campaign fundraising totals are reported separately/)).toBeVisible()
    fireEvent.change(dialog.getByLabelText('Donor Name'), { target: { value: 'Sandbox tester' } })
    fireEvent.change(dialog.getByLabelText('Contact Email'), { target: { value: 'tester@example.invalid' } })
    fireEvent.click(dialog.getByRole('button', { name: 'Continue to Payment' }))
    await waitFor(() => expect(screen.getByLabelText('Current route')).toHaveTextContent('/donations/42'))
    const creation = fetcher.mock.calls.find(([url]) => url.endsWith('/api/guest-donations'))
    expect(JSON.parse(String(creation?.[1]?.body))).toMatchObject({
      programmeId: 1, currency: 'USD', isCampaignSandboxTest: true,
    })
  })
  it('opens checkout from campaign detail and restores focus when closed', async () => {
    visit('/programmes/learning')
    const trigger = await screen.findByRole('link', {name: 'Donate to This Campaign'})
    trigger.focus()
    fireEvent.click(trigger)
    const dialog = await screen.findByRole('dialog')
    expect(document.body.style.overflow).toBe('hidden')
    expect(await within(dialog).findAllByText('Learning Foundation')).toHaveLength(2)
    fireEvent.change(within(dialog).getByLabelText('Donation Amount (USD)'), { target: { value: '25.5' } })
    expect(within(dialog).getByText('$25.50 USD')).toBeVisible()
    fireEvent.change(within(dialog).getByLabelText('Donation Amount (USD)'), { target: { value: '10.00' } })
    fireEvent.click(within(dialog).getByRole('button', { name: 'Close Donation' }))
    fireEvent.click(within(dialog).getByRole('button', { name: 'Discard Changes' }))
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(screen.getByLabelText('Current route')).toHaveTextContent('/programmes/learning')
    expect(trigger).toHaveFocus()
  })
  it('keeps details after cancelled dismissal and clears them on discard',async()=>{visit('/donate/new');const amount=await screen.findByLabelText('Donation Amount (USD)');fireEvent.change(amount,{target:{value:'25.50'}});fireEvent.change(screen.getByLabelText('Donor Name'),{target:{value:'Private donor'}});fireEvent.click(screen.getByRole('button',{name:'Close Donation'}));expect(screen.getByRole('button',{name:'Keep Editing'})).toHaveFocus();fireEvent.click(screen.getByRole('button',{name:'Keep Editing'}));expect(amount).toHaveValue('25.50');expect(screen.getByLabelText('Donor Name')).toHaveValue('Private donor');fireEvent.click(screen.getByRole('button',{name:'Close Donation'}));fireEvent.click(screen.getByRole('button',{name:'Discard Changes'}));await waitFor(()=>expect(screen.queryByRole('dialog')).not.toBeInTheDocument())})
  it('preserves the selected USD amount across browser Back and Forward', async () => {
    visit('/programmes/learning')
    fireEvent.click(await screen.findByRole('link', { name: 'Donate to This Campaign' }))
    fireEvent.click(await screen.findByRole('button', { name: '$50.00' }))
    expect(screen.getByLabelText('Donation Amount (USD)')).toHaveValue('50.00')
    fireEvent.click(screen.getByRole('button', { name: 'Browser back' }))
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    fireEvent.click(screen.getByRole('button', { name: 'Browser forward' }))
    expect(await screen.findByLabelText('Donation Amount (USD)')).toHaveValue('50.00')
  })
  it('keeps cause links separate from direct platform support',async()=>{const fetcher=visit('/donate/new?cause=education');expect(await screen.findByRole('link',{name:'Choose a Campaign'})).toHaveAttribute('href','/donate');expect(screen.queryByRole('button',{name:'Continue to Payment'})).not.toBeInTheDocument();expect(fetcher.mock.calls.some(([u])=>u.includes('/api/checkout'))).toBe(false)})
})
