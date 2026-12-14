import { checkoutInfo, mockCardSdk } from '../test/sandbox'
import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AppRoutes } from '../App'
import { setSession } from '../auth/session'
import { guestAccess } from './guestAccess'

const token = 'a'.repeat(43)
const row = { id: '9876543210987654', donationCode: 'GUEST-TEST', userId: null, donorName: 'Khách thử', donorEmail: 'guest@example.invalid',
  programmeId: null, generalCauseId: null, isGiveAidSupport:true, recipientName:'Give-AID approved recipient', targetName: 'Donate to Give-AID', amount: '100.25', currency: 'USD', message: null, isAnonymous: true,
  status: 'Pending', createdAtUtc: new Date().toISOString(), expiresAtUtc: new Date(Date.now()+1800000).toISOString(), paidAtUtc: null,
  canPay: true, hasOpenAttempt: false, attemptCount: 0, guestAccessToken: token,
  guestAccessExpiresAtUtc: new Date(Date.now()+86400000).toISOString(), receiptEmailStatus: 'Pending' }
const response = (value: unknown, status=200) => new Response(JSON.stringify(value), {status,headers:{'Content-Type':'application/json'}})
function visit(path='/donate/new') { return render(<MemoryRouter initialEntries={[path]}><AppRoutes /></MemoryRouter>) }
function mockApi(loseFirst=false) {
  let paid=false, creates=0; const info=checkoutInfo()
  const fetcher=vi.fn(async(url:string, options?:RequestInit)=>{
    if(url.includes('/api/checkout'))return response(info)
    if(url.endsWith('/configuration'))return new Headers(options?.headers).get('X-Donation-Access')===token
      ? response(info) : response({title:'Donation capability is required.'},404)
    if(url.endsWith('/order'))return response({orderId:'GUEST-ORDER',status:'Created'})
    if(url.endsWith('/capture')){paid=true;return response({status:'Succeeded'})}
    if(url.endsWith('/api/settings'))return response({siteName:'GIVE-AID',contactEmail:'contact@example.invalid'})
    if(url.endsWith('/api/causes/giao-duc'))return response({id:3,name:'Giáo dục'})
    if(url.includes('/api/causes?'))return response({items:[{id:3,name:'Giáo dục'}],totalCount:1,page:1,pageSize:6})
    if(url.endsWith('/api/guest-donations/checkout'))return response({checkoutToken:'signed-test-checkout',expiresAtUtc:new Date(Date.now()+86400000).toISOString()})
    if(url.endsWith('/api/guest-donations')) { if(loseFirst && ++creates===1)throw new TypeError('Lost response'); return response(row,201) }
    if(url.endsWith(`/api/guest-donations/${row.id}/payments`)) {paid=true;return response({status:'Succeeded'})}
    if(url.endsWith(`/api/guest-donations/${row.id}`))return response({donation:{...row,guestAccessToken:null,status:paid?'Paid':'Pending',canPay:!paid},payments:[]})
    return response({title:'Không tìm thấy khoản quyên góp hoặc quyền tra cứu đã hết hạn.'},404)
  })
  vi.stubGlobal('fetch',fetcher);return fetcher
}
async function fill() {
  fireEvent.change(await screen.findByLabelText('Donation Amount (USD)'),{target:{value:'100.25'}})
  fireEvent.change(screen.getByLabelText('Donor Name'),{target:{value:'Khách thử'}})
  fireEvent.change(screen.getByLabelText('Contact Email'),{target:{value:'guest@example.invalid'}})
}
function submit(){fireEvent.submit(screen.getByRole('button',{name:'Continue to Payment'}).closest('form')!)}
afterEach(()=>{setSession(null);sessionStorage.clear();vi.unstubAllGlobals();window.history.replaceState({},'','/')})

describe('guest donations',()=>{
  it('continues as a guest through hosted Sandbox fields without signing in',async()=>{
    mockCardSdk();const fetcher=mockApi();visit();await fill();submit()
    expect(await screen.findByRole('heading',{name:'Donation Details'})).toBeInTheDocument()
    expect(screen.queryByRole('heading',{name:'Welcome back'})).not.toBeInTheDocument()
    const creation=fetcher.mock.calls.find(([url])=>url.endsWith('/api/guest-donations'))!
    expect(new Headers(creation[1]?.headers).get('X-Guest-Checkout')).toBe('signed-test-checkout')
    expect(JSON.parse(creation[1]!.body as string)).toMatchObject({donorName:'Khách thử',donorEmail:'guest@example.invalid',amount:'100.25'})
    const pay=await screen.findByRole('button',{name:'Pay $100.25 USD'}); await vi.waitFor(()=>expect(pay).toBeEnabled());fireEvent.click(pay)
    expect(await screen.findByText('Paid')).toBeInTheDocument()
    const payment=fetcher.mock.calls.find(([url])=>url.endsWith('/capture'))!
    expect(new Headers(payment[1]?.headers).get('X-Donation-Access')).toBe(token)
    expect(screen.getByRole('link',{name:'Save Your Private Donation Link'})).toHaveAttribute('href',`/donations/${row.id}#access=${token}`)
    expect(localStorage.length).toBe(0)
  })
  it('reuses checkout scope and idempotency key after losing the create response',async()=>{
    const fetcher=mockApi(true);visit();await fill();submit()
    expect(await screen.findByRole('alert')).toHaveTextContent('Could not connect to the server')
    submit();await screen.findByRole('heading',{name:'Donation Details'})
    const creates=fetcher.mock.calls.filter(([url])=>url.endsWith('/api/guest-donations'))
    expect(creates).toHaveLength(2)
    expect(JSON.parse(creates[0][1]!.body as string).idempotencyKey).toBe(JSON.parse(creates[1][1]!.body as string).idempotencyKey)
    expect(fetcher.mock.calls.filter(([url])=>url.endsWith('/api/guest-donations/checkout'))).toHaveLength(1)
    expect(sessionStorage.getItem(`giveaid-donation-${row.id}`)).toBe(token)
  })
  it('rejects an invalid guest email before checkout or creation',async()=>{
    const fetcher=mockApi();visit();await fill()
    fireEvent.change(screen.getByLabelText('Contact Email'),{target:{value:'invalid'}});submit()
    expect(screen.getByRole('alert')).toHaveTextContent('valid contact email')
    expect(fetcher.mock.calls.some(([,options])=>options?.method==='POST')).toBe(false)
  })
  it('shows access denial with no donor details when no capability is present',async()=>{
    const fetcher=mockApi();visit('/donations/123')
    expect(await screen.findByRole('alert')).toHaveTextContent('quyền tra cứu đã hết hạn')
    expect(screen.queryByText('guest@example.invalid')).not.toBeInTheDocument()
    const read=fetcher.mock.calls.find(([url])=>url.endsWith('/api/guest-donations/123'))!
    expect(new Headers(read[1]?.headers).get('X-Donation-Access')).toBe('')
  })
  it('imports a fragment capability, removes it from the address and keeps it donation-specific',()=>{
    window.history.replaceState({},'',`/donations/123#access=${token}`)
    expect(guestAccess('123')).toBe(token);expect(window.location.hash).toBe('')
    expect(guestAccess('124')).toBe('')
  })
  it.each(['/user/donations','/user/registrations','/user/queries','/user/invitations','/admin/donations'])('keeps personal route %s protected',path=>{
    mockApi();visit(path);expect(screen.getByRole('heading',{name:'Welcome back'})).toBeInTheDocument()
  })
})
