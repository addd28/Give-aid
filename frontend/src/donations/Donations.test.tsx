import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AppRoutes } from '../App'
import { setSession } from '../auth/session'
import type { AuthSession } from '../shared/accounts'
import { checkoutInfo, mockCardSdk, testResponse as response } from '../test/sandbox'

const session: AuthSession={accessToken:'sandbox-member',expiresAtUtc:new Date(Date.now()+1800000).toISOString(),user:{id:7,fullName:'Member',email:'member@example.invalid',phone:null,occupation:null,organizationName:null,role:'User',isActive:true,createdAtUtc:'2026-01-01T00:00:00Z',rowVersion:'AAAAAAAAAAE='}}
const campaign={id:4,ngoId:2,title:'School supplies',slug:'school',currency:'USD'}
const donation={id:'9007199254740993',donationCode:'DONATION-ONE',userId:7,donorName:'Member',donorEmail:'member@example.invalid',programmeId:4,programmeSlug:'school',generalCauseId:null,targetName:'School supplies',recipientName:'Approved NGO',amount:'25.50',currency:'USD',status:'Pending',createdAtUtc:new Date().toISOString(),expiresAtUtc:'2099-01-01T00:00:00Z',paidAtUtc:null,canPay:true,hasOpenAttempt:false,attemptCount:0}
function mockApi(handler:(url:string,options?:RequestInit)=>Response|Promise<Response>|undefined=()=>undefined){const info=checkoutInfo();const fetcher=vi.fn(async(url:string,options?:RequestInit)=>{const custom=handler(url,options);if(custom)return custom;if(url.endsWith('/api/settings'))return response({siteName:'Give-AID'});if(url.includes('/api/checkout'))return response(url.includes('programmeId')?{...info,targetName:campaign.title,recipientName:'Approved NGO'}:info);if(url.endsWith('/api/programmes/school'))return response(campaign);if(url.endsWith('/api/donations/'+donation.id))return response({donation,payments:[]});if(url.endsWith('/configuration'))return response({...info,targetName:campaign.title,recipientName:'Approved NGO'});return response({title:'Unavailable'},404)});vi.stubGlobal('fetch',fetcher);return fetcher}
function visit(path:string){return render(<MemoryRouter initialEntries={[path]}><AppRoutes /></MemoryRouter>)}
afterEach(()=>{setSession(null);sessionStorage.clear();vi.unstubAllGlobals();vi.restoreAllMocks()})
describe('USD Sandbox donation flows',()=>{
  it.each([false,true])('normalizes cents and shows the recipient before checkout (campaign=%s)',async target=>{
    setSession(session)
    const fetcher=mockApi((url,options)=>url.endsWith('/api/donations')&&options?.method==='POST'?response(donation,201):undefined)
    visit('/donate/new'+(target?'?programme=school':''))
    fireEvent.change(await screen.findByLabelText('Donation Amount (USD)'),{target:{value:'25.5'}})
    expect(screen.getByText('$25.50 USD')).toBeVisible()
    expect(screen.getByText(target?'Approved NGO':'Give-AID approved recipient')).toBeVisible()
    fireEvent.submit(screen.getByRole('button',{name:'Continue to Payment'}).closest('form')!)
    await screen.findByRole('heading',{name:'Donation Details'})
    const call=fetcher.mock.calls.find(([url,options])=>url.endsWith('/api/donations')&&options?.method==='POST')!
    expect(JSON.parse(call[1]!.body as string)).toMatchObject({amount:'25.50',currency:'USD',isGiveAidSupport:!target})
  })
  it.each([false,true])('creates the correct destination with exact decimal money (campaign=%s)',async target=>{
    setSession(session);const fetcher=mockApi((url,o)=>url.endsWith('/api/donations')&&o?.method==='POST'?response(donation,201):undefined)
    visit('/donate/new'+(target?'?programme=school':''));fireEvent.change(await screen.findByLabelText('Donation Amount (USD)'),{target:{value:'9999999999999999.99'}})
    fireEvent.submit(screen.getByRole('button',{name:'Continue to Payment'}).closest('form')!);await screen.findByRole('heading',{name:'Donation Details'})
    const call=fetcher.mock.calls.find(([u,o])=>u.endsWith('/api/donations')&&o?.method==='POST')!,payload=JSON.parse(call[1]!.body as string)
    expect(payload).toMatchObject({programmeId:target?4:null,generalCauseId:null,isGiveAidSupport:!target,amount:'9999999999999999.99',currency:'USD'});expect(payload).not.toHaveProperty('recipientName')
  })
  it.each(['0','-1','0.001','10000000000000000','100,000','1e3'])('rejects invalid amount %s without posting',async amount=>{setSession(session);const fetcher=mockApi();visit('/donate/new');fireEvent.change(await screen.findByLabelText('Donation Amount (USD)'),{target:{value:amount}});fireEvent.submit(screen.getByRole('button',{name:'Continue to Payment'}).closest('form')!);expect(screen.getByRole('alert')).toHaveTextContent('greater than zero');expect(screen.getByLabelText('Donation Amount (USD)')).toHaveFocus();expect(fetcher.mock.calls.some(([,o])=>o?.method==='POST')).toBe(false)})
  it('blocks checkout for an unconfigured recipient',async()=>{mockApi(u=>u.endsWith('/api/checkout')?response(checkoutInfo({canPay:false,clientId:null,issue:'Recipient configuration awaiting administrator confirmation.'})):undefined);visit('/support-giveaid');expect(await screen.findByRole('button',{name:'Continue to Payment'})).toBeDisabled();expect(screen.getByText(/Recipient configuration awaiting/)).toBeInTheDocument()})
  it('reuses the same intent after losing a create response',async()=>{setSession(session);let n=0;const fetcher=mockApi((u,o)=>{if(u.endsWith('/api/donations')&&o?.method==='POST'){if(++n===1)return Promise.reject(new TypeError('lost'));return response(donation,201)}});visit('/donate/new');await screen.findByLabelText('Donation Amount (USD)');fireEvent.submit(screen.getByRole('button',{name:'Continue to Payment'}).closest('form')!);await screen.findByRole('alert');fireEvent.submit(screen.getByRole('button',{name:'Continue to Payment'}).closest('form')!);await screen.findByRole('heading',{name:'Donation Details'});const calls=fetcher.mock.calls.filter(([u,o])=>u.endsWith('/api/donations')&&o?.method==='POST');expect(calls).toHaveLength(2);expect(calls[0][1]!.body).toBe(calls[1][1]!.body)})
  it('renders hosted fields and waits for server capture before Paid',async()=>{setSession(session);const submit=mockCardSdk();let paid=false;const fetcher=mockApi(u=>{if(u.endsWith('/order'))return response({orderId:'ORDER-ONE',status:'Created'});if(u.endsWith('/capture')){paid=true;return response({status:'Succeeded',captureId:'CAPTURE-ONE'})}if(u.endsWith('/api/donations/'+donation.id))return response({donation:{...donation,status:paid?'Paid':'Pending',canPay:!paid},payments:[]})});visit('/user/donations/'+donation.id);const pay=await screen.findByRole('button',{name:'Pay $25.50 USD'});await waitFor(()=>expect(pay).toBeEnabled());expect(screen.getAllByTitle('PayPal hosted card field')).toHaveLength(4);expect(screen.queryByLabelText('Test Card Number')).not.toBeInTheDocument();fireEvent.click(pay);await screen.findByText('Paid');expect(submit).toHaveBeenCalledOnce();expect(fetcher.mock.calls.filter(([u])=>u.endsWith('/capture'))).toHaveLength(1);for(const [,o]of fetcher.mock.calls)expect(String(o?.body||'')).not.toMatch(/cvv|cardNumber|424242/)})
  it('keeps the PayPal wallet available when Card Fields are ineligible', async () => {
    setSession(session); mockCardSdk(false); mockApi(); visit('/user/donations/'+donation.id)
    expect(await screen.findByRole('button', { name: 'Pay with PayPal' })).toBeVisible()
    await waitFor(() => expect(screen.queryByRole('button', { name: 'Pay $25.50 USD' })).not.toBeInTheDocument())
  })
  it('uses the saved merchant and server capture for a wallet-only account', async () => {
    setSession(session); const submit = mockCardSdk(); let paid = false
    const config = checkoutInfo({ merchantId: 'GIVEAID_WALLET_TEST', cardFieldsEnabled: false })
    const fetcher = mockApi(u => {
      if (u.endsWith('/configuration')) return response(config)
      if (u.endsWith('/order')) return response({ orderId: 'WALLET-ONE', status: 'Created' })
      if (u.endsWith('/capture')) { paid = true; return response({ status: 'Succeeded' }) }
      if (u.endsWith('/api/donations/' + donation.id)) return response({ donation: { ...donation, status: paid ? 'Paid' : 'Pending' }, payments: [] })
    })
    visit('/user/donations/' + donation.id)
    const wallet = await screen.findByRole('button', { name: 'Pay with PayPal' })
    const sdk = Array.from(document.scripts).map(script => new URL(script.src).searchParams).find(query => query.get('client-id') === config.clientId)
    expect(sdk?.get('merchant-id')).toBe('GIVEAID_WALLET_TEST')
    expect(sdk?.get('components')).toBe('buttons')
    expect(sdk?.get('currency')).toBe('USD')
    expect(sdk?.get('locale')).toBe('en_US')
    expect(screen.queryByTitle('PayPal hosted card field')).not.toBeInTheDocument()
    fireEvent.click(wallet)
    expect(await screen.findByText('Paid')).toBeInTheDocument()
    expect(submit).not.toHaveBeenCalled()
    expect(fetcher.mock.calls.filter(([u]) => u.endsWith('/capture'))).toHaveLength(1)
  })
  it('shows server-confirmed Paid after losing the capture response',async()=>{
    setSession(session);mockCardSdk();let paid=false
    mockApi(u=>{
      if(u.endsWith('/order'))return response({orderId:'ORDER-RECOVER',status:'Created'})
      if(u.endsWith('/capture')){paid=true;return Promise.reject(new TypeError('Response lost'))}
      if(u.endsWith('/api/donations/'+donation.id))return response({donation:{...donation,status:paid?'Paid':'Pending',canPay:!paid},payments:[]})
    })
    visit('/user/donations/'+donation.id)
    const pay=await screen.findByRole('button',{name:'Pay $25.50 USD'});await waitFor(()=>expect(pay).toBeEnabled());fireEvent.click(pay)
    expect(await screen.findByText('Paid')).toBeInTheDocument()
    expect(screen.getByText('Payment confirmed by PayPal Sandbox.')).toHaveAttribute('role','status')
    expect(screen.queryByText('Refresh the donation to check its payment status before retrying.')).not.toBeInTheDocument()
  })
  it('keeps VND history without rendering a legacy card form',async()=>{setSession(session);mockApi(u=>u.endsWith('/api/donations/'+donation.id)?response({donation:{...donation,currency:'VND'},payments:[]}):undefined);visit('/user/donations/'+donation.id);expect(await screen.findByText(/Legacy simulated payments are archived/)).toBeInTheDocument();expect(screen.queryByLabelText('Test Card Number')).not.toBeInTheDocument()})
})
