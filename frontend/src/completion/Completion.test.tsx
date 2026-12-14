import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AppRoutes } from '../App'
import { setSession } from '../auth/session'
import type { AuthSession } from '../shared/accounts'
import { testResponse as response } from '../test/sandbox'
import { FundsPanel } from './FundsPanel'

const opportunity={id:3,title:'Community coordinator',description:'Coordinate community logistics.',requirements:'Communication skills.',location:'Remote',timeCommitment:'Two hours weekly',deadlineUtc:'2099-01-01T00:00:00Z',programmeId:null,status:'Published',canApply:true,rowVersion:'AAAAAAAAAAE='}
const application={id:8,opportunityId:3,position:opportunity.title,userId:7,fullName:'Candidate',email:'candidate@example.invalid',phone:'0900000000',motivation:'Help local communities',status:'Screened',internalNotes:'Private notes',createdAtUtc:new Date().toISOString(),updatedAtUtc:new Date().toISOString(),rowVersion:'AAAAAAAAAAE=',interview:null}
function login(admin=false){setSession({accessToken:'completion-session',expiresAtUtc:new Date(Date.now()+1800000).toISOString(),user:{id:7,fullName:'Candidate',email:'candidate@example.invalid',role:admin?'Admin':'User'}} as AuthSession)}
function mockApi(handler:(url:string,options?:RequestInit)=>Response|undefined=()=>undefined){const fetcher=vi.fn(async(url:string,options?:RequestInit)=>{const custom=handler(url,options);if(custom)return custom;if(url.endsWith('/api/posts/opening/3'))return response(null,204);if(url.endsWith('/api/settings'))return response({siteName:'Give-AID'});if(url.endsWith('/api/volunteer-opportunities/3'))return response(opportunity);if(url.includes('/api/volunteer-opportunities?'))return response({items:[opportunity],totalCount:1,page:1,pageSize:12});if(url.endsWith('/api/applications/8')||url.endsWith('/api/admin/volunteers/applications/8'))return response(application);return response({items:[],totalCount:0,page:1,pageSize:12})});vi.stubGlobal('fetch',fetcher);return fetcher}
function visit(path:string){render(<MemoryRouter initialEntries={[path]}><AppRoutes /></MemoryRouter>)}
afterEach(()=>{setSession(null);vi.unstubAllGlobals();vi.restoreAllMocks()})
describe('volunteer and accountability screens',()=>{
  it('returns from an applicant to the same filtered results', async () => {
    login(true)
    const fetcher = mockApi(url => url.includes('/api/admin/volunteers/applications?')
      ? response({ items: [application], totalCount: 1, page: 1, pageSize: 12 }) : undefined)
    visit('/admin/applications?search=candidate&status=Screened&emailStatus=NeedsAction')
    fireEvent.click(await screen.findByRole('link', { name: 'Open Application & CV' }))
    await screen.findByRole('heading', { name: opportunity.title })
    fireEvent.click(screen.getByRole('link', { name: '← Applications' }))
    await screen.findByRole('link', { name: 'Open Application & CV' })
    expect(screen.getByRole('searchbox', { name: 'Search applicants' })).toHaveValue('candidate')
    const latest = fetcher.mock.calls.filter(([url]) => url.includes('/api/admin/volunteers/applications?')).at(-1)![0]
    expect(Object.fromEntries(new URL(latest).searchParams)).toMatchObject({ search: 'candidate', status: 'Screened', emailStatus: 'NeedsAction' })
  })
  it('configures the single Give-AID PayPal account and keeps a return link', async () => {
    login(true)
    const fetcher = mockApi((url, options) => {
      if (url.endsWith('/api/admin/recipients')) return options?.method === 'POST' ? response(null, 204) : response([])
    })
    visit('/admin/recipients?programmeId=16')
    await waitFor(() => expect(screen.getByRole('link', { name: "← Back to Campaign" })).toHaveAttribute('href', '/admin/programmes/16/edit'))
    fireEvent.change(screen.getByLabelText("Recipient Name"), { target: { value: 'Give-AID' } })
    fireEvent.change(screen.getByLabelText("Server Configuration Key"), { target: { value: 'GiveAid' } })
    fireEvent.change(screen.getByLabelText('Merchant ID Sandbox'), { target: { value: 'TESTMERCHANT' } })
    fireEvent.click(screen.getByRole('button', { name: "Save Account" }))
    await screen.findByText("Give-AID PayPal account saved. Return to the project.")
    const call = fetcher.mock.calls.find(([url, options]) => url.endsWith('/api/admin/recipients') && options?.method === 'POST')!
    expect(JSON.parse(String(call[1]?.body))).toEqual({
      name: 'Give-AID', configurationKey: 'GiveAid', merchantId: 'TESTMERCHANT', ngoId: null, isGiveAid: true, isApproved: true,
    })
  })
  it('offers public positions and directs guests to sign in',async()=>{mockApi();visit('/volunteers/3');expect(await screen.findByRole('heading',{name:'Community coordinator'})).toBeInTheDocument();expect(screen.getByRole('link',{name:'Sign In to Apply'})).toBeInTheDocument();expect(screen.queryByLabelText(/CV · PDF/)).not.toBeInTheDocument()})
  it('submits a PDF application through multipart and opens its persisted details',async()=>{login();const fetcher=mockApi((u,o)=>u.endsWith('/api/volunteer-opportunities/3/applications')&&o?.method==='POST'?response(application,201):undefined);visit('/volunteers/3');fireEvent.change(await screen.findByLabelText('Phone'),{target:{value:'0900000000'}});fireEvent.change(screen.getByLabelText('Why would you like to volunteer?'),{target:{value:'Help local communities'}});const file=new File(['%PDF-1.4\n%%EOF'],'cv.pdf',{type:'application/pdf'});fireEvent.change(screen.getByLabelText('CV · PDF · up to 5 MB'),{target:{files:[file]}});fireEvent.submit(screen.getByRole('button',{name:'Submit Application'}).closest('form')!);await screen.findByRole('button',{name:'Download My CV'});const call=fetcher.mock.calls.find(([u,o])=>u.endsWith('/applications')&&o?.method==='POST')!;expect((call[1]!.body as FormData).get('cv')).toBe(file);expect(screen.queryByText('Private notes')).not.toBeInTheDocument()})
  it('keeps the application form after a duplicate rejection',async()=>{login();mockApi((u,o)=>u.endsWith('/applications')&&o?.method==='POST'?response({title:'You have already applied for this opportunity.'},409):undefined);visit('/volunteers/3');fireEvent.change(await screen.findByLabelText('Phone'),{target:{value:'0900000000'}});fireEvent.change(screen.getByLabelText('Why would you like to volunteer?'),{target:{value:'Keep this motivation'}});fireEvent.change(screen.getByLabelText('CV · PDF · up to 5 MB'),{target:{files:[new File(['%PDF-1.4\n%%EOF'],'cv.pdf',{type:'application/pdf'})]}});fireEvent.submit(screen.getByRole('button',{name:'Submit Application'}).closest('form')!);expect(await screen.findByText(/already applied/)).toHaveAttribute('role', 'alert');expect(screen.getByLabelText('Why would you like to volunteer?')).toHaveValue('Keep this motivation')})
  it('stores the explicit Vietnam offset before showing independent email failure status',async()=>{login(true);let saved=false;const interview={id:1,startsAtUtc:'2098-06-01T02:00:00Z',timeZone:'Asia/Ho_Chi_Minh',mode:'Online',location:'https://meet.example.invalid/room',contact:'coordinator@example.invalid',instructions:'Bring your CV',revision:1,emailStatus:'Failed',emailError:'SMTP chưa cấu hình. Lịch đã được lưu.',rowVersion:'AAAAAAAAAAI='};const fetcher=mockApi((u,o)=>{if(u.endsWith('/interview')&&o?.method==='PUT'){saved=true;return response(null,204)}if(u.endsWith('/api/admin/volunteers/applications/8'))return response(saved?{...application,status:'InterviewScheduled',interview}:application)});visit('/admin/applications/8');fireEvent.change(await screen.findByLabelText('Date and time (Vietnam time)'),{target:{value:'2098-06-01T09:00'}});fireEvent.change(screen.getByLabelText('Location or HTTPS meeting link'),{target:{value:interview.location}});fireEvent.change(screen.getByLabelText('Contact person'),{target:{value:interview.contact}});fireEvent.click(screen.getByRole('button',{name:'Save Interview & Send Invitation'}));await screen.findByText("Failed");const call=fetcher.mock.calls.find(([u,o])=>u.endsWith('/interview')&&o?.method==='PUT')!;expect(JSON.parse(call[1]!.body as string)).toMatchObject({startsAt:'2098-06-01T09:00:00+07:00',applicationRowVersion:application.rowVersion});expect(screen.getByRole('button',{name:'Retry Email'})).toBeInTheDocument()})
  it('keeps screening separate from final acceptance in the Admin form',async()=>{login(true);mockApi();visit('/admin/applications/8');await screen.findByRole('option',{name:"Shortlisted"});expect(screen.queryByRole('option',{name:"Selected"})).not.toBeInTheDocument();expect(screen.getByRole('option',{name:"Not Selected"})).toBeInTheDocument()})
  it('shows a compact summary and orders expenses and outcomes newest first with public receipts and photos', async () => {
    const report = {
      currency: 'USD', received: '30.00', fees: '1.00', spent: '5.00', remaining: '24.00',
      asOfUtc: '2026-11-18T00:00:00Z', source: 'Published expenses and known fees are deducted.',
      feesIncomplete: true, containsSandboxPayments: true,
      timeline: [
        { id: 1, kind: 'Expense', title: 'Supplies', description: 'Community supplies', amount: '5.00', currency: 'USD', reportedBy: 'Community NGO', occurredAtUtc: '2026-11-16T00:00:00Z', hasDocument: true },
        { id: -2, kind: 'CampaignUpdate', title: 'Delivery completed', description: '100 children received school supplies.', amount: '0.00', currency: 'USD', reportedBy: 'Community NGO', occurredAtUtc: '2026-11-16T18:00:00Z', hasDocument: false, photos: [{ imageUrl: '/api/media/delivery.jpg', caption: 'School supplies delivered' }], detailsUrl: '/programmes/school/updates/2' },
      ],
    }
    mockApi(url => url.endsWith('/api/accountability/funds') ? response(report) : undefined)
    visit('/giveaid/use-of-funds')
    expect(await screen.findByText('$24.00')).toBeVisible()
    expect(screen.getByText(/includes PayPal Sandbox test payments/)).toBeVisible()
    expect(screen.getByText(/until all payment fees are available/)).toBeVisible()
    expect(within(screen.getByLabelText('Financial summary (USD)')).getAllByRole('definition')).toHaveLength(3)
    const timeline = screen.getByRole('list', { name: 'Published fund activity' })
    const [update, expense] = within(timeline).getAllByRole('listitem')
    expect(within(update).getByText('Nov 17, 2026')).toBeVisible()
    expect(within(update).getByText('Outcome')).toBeVisible()
    expect(within(update).getByText('100 children received school supplies.')).toBeVisible()
    expect(within(update).getByRole('img', { name: 'School supplies delivered' })).toHaveAttribute('src', 'http://localhost:5080/api/media/delivery.jpg')
    expect(within(update).getByRole('link', { name: 'Read details' })).toHaveAttribute('href', '/programmes/school/updates/2')
    expect(within(update).queryByText('$0.00')).not.toBeInTheDocument()
    expect(within(expense).getByText('$5.00')).toBeVisible()
    expect(within(expense).getByRole('link', { name: 'View receipt' })).toHaveAttribute('href', 'http://localhost:5080/api/accountability/documents/1')
    expect(within(expense).getByRole('link', { name: 'View receipt' })).toHaveAttribute('target', '_blank')
    expect(within(update).queryByRole('link', { name: 'View receipt' })).not.toBeInTheDocument()
  })
  it('requests only the selected campaign and omits unavailable receipts', async () => {
    const fetcher = mockApi(url => url.endsWith('/api/accountability/funds?programmeId=16') ? response({
      currency: 'USD', received: '25.00', fees: '0.00', spent: '10.00', remaining: '15.00', source: 'Published entries only.', asOfUtc: '2026-11-18T00:00:00Z',
      timeline: [{ id: 8, kind: 'Expense', title: 'School supplies', description: 'Books and notebooks', amount: '10.00', currency: 'USD', reportedBy: 'School NGO', occurredAtUtc: '2026-11-16T00:00:00Z', hasDocument: false }],
    }) : undefined)
    render(<MemoryRouter><FundsPanel id={16} /></MemoryRouter>)
    expect(await screen.findByText('Books and notebooks')).toBeVisible()
    expect(screen.getAllByText('$10.00')).toHaveLength(2)
    expect(screen.queryByRole('link', { name: 'View receipt' })).not.toBeInTheDocument()
    expect(fetcher.mock.calls.some(([url]) => url.endsWith('/api/accountability/funds'))).toBe(false)
  })
  it('shows the empty state when there are no published expenses or outcomes', async () => {
    mockApi(url => url.endsWith('/api/accountability/funds?programmeId=16') ? response({
      currency: 'USD', received: '0.00', fees: null, spent: '0.00', remaining: '0.00', source: 'Published entries only.', asOfUtc: '2026-11-18T00:00:00Z', timeline: [],
    }) : undefined)
    render(<MemoryRouter><FundsPanel id={16} /></MemoryRouter>)
    expect(await screen.findByText('No published activity yet')).toBeVisible()
    expect(screen.queryByRole('list', { name: 'Published fund activity' })).not.toBeInTheDocument()
  })
  it('lets admins report a progress milestone with no expense amount', async () => {
    login(true)
    const fetcher = mockApi((url, options) => {
      if (url.endsWith('/api/admin/accountability/funds') && options?.method === 'POST') {
        return response({ ...JSON.parse(String(options.body)), id: 8, updatedAtUtc: '2026-11-18T00:00:00Z', rowVersion: 'AAAAAAAAAAE=' })
      }
    })
    visit('/admin/funds?new=Expense')
    fireEvent.change(await screen.findByLabelText('Entry type'), { target: { value: 'CampaignUpdate' } })
    expect(screen.queryByLabelText('Donation Amount (USD)')).not.toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Date and time (Vietnam time)'), { target: { value: '2026-11-17T08:00' } })
    fireEvent.change(screen.getByLabelText('Title'), { target: { value: 'Packing supplies' } })
    fireEvent.change(screen.getByLabelText('Work completed and next steps'), { target: { value: 'The team is preparing supplies for delivery.' } })
    fireEvent.change(screen.getByLabelText('Reporting organization'), { target: { value: 'Give-AID' } })
    fireEvent.click(screen.getByRole('button', { name: 'Save Draft' }))
    await screen.findByRole('heading', { name: 'Packing supplies' })
    const posted = fetcher.mock.calls.find(([, options]) => options?.method === 'POST')![1]
    expect(JSON.parse(String(posted?.body))).toMatchObject({ kind: 'CampaignUpdate', amount: '0.00', currency: 'USD' })
  })
  it('retries failed interview mail without creating a new schedule',async()=>{login(true);const interview={id:1,startsAtUtc:'2098-06-01T02:00:00Z',mode:'Online',location:'https://meet.example.invalid/room',contact:'coordinator@example.invalid',instructions:'Bring your CV',revision:1,emailStatus:'Failed',emailError:'SMTP chưa cấu hình.',rowVersion:'AAAAAAAAAAI='};const fetcher=mockApi((u,o)=>u.endsWith('/api/admin/volunteers/applications/8')?response({...application,status:'InterviewScheduled',interview}):u.endsWith('/resend')&&o?.method==='POST'?response(null,204):undefined);visit('/admin/applications/8');fireEvent.click(await screen.findByRole('button',{name:'Retry Email'}));await waitFor(()=>expect(fetcher.mock.calls.some(([u,o])=>u.endsWith('/interview/resend')&&o?.method==='POST')).toBe(true));expect(fetcher.mock.calls.some(([,o])=>o?.method==='PUT')).toBe(false)})
})
