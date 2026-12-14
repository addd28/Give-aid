import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useParams, useSearchParams } from 'react-router-dom'
import { ArrowUpRight, Building2, ClipboardList, FileText, Handshake, ReceiptText } from 'lucide-react'
import { request } from '../api/request'
import { useResource } from '../api/useResource'
import { publicImageUrl } from '../api/client'
import { DataState } from '../components/DataStates'
import type { PageResult } from '../shared/accounts'
import type { Partner, Programme } from '../shared/website'
import { PostsList } from './Posts'
import { ApplicationsPage } from './Volunteers'
import { AdminFundLedger } from './AdminFundLedger'
import { FormError } from './shared'
import './project-workspace.css'

interface Workspace {
  programme: Programme
  permissions: { content: boolean; recruitment: boolean; finance: boolean; payments: boolean }
  newApplications: number | null
  failedEmails: number | null
  expensesAwaitingReview: number | null
  paymentsAwaitingReview: number | null
}
const tabs = ['Overview', 'Posts', 'Applications', 'Organizations & Sponsors', 'Fund Ledger'] as const

export function ProjectWorkspace() {
  const { programmeId } = useParams()
  const { state } = useLocation()
  const [params, setParams] = useSearchParams()
  const result = useResource<Workspace>('/api/admin/project-workspaces/' + programmeId)
  const active = tabs.find(tab => tab === params.get('tab')) || 'Overview'
  const data = result.data

  function select(tab: string, extra: Record<string, string> = {}) {
    setParams({ tab, ...extra }, { state })
  }

  return <section className="project-workspace">
    <Link to={{ pathname: '/admin/programmes', search: state?.campaignListSearch }}>← Campaigns</Link>
    <DataState {...result} english />
    {data && <>
      <header className="project-workspace-header">
        <div><p className="eyebrow">{data.programme.ngoName}</p><h2>{data.programme.title}</h2></div>
        <div className="completion-actions">
          {data.permissions.content && <Link className="button" to={'/admin/programmes/' + data.programme.id + '/edit'} state={state}>Edit Project</Link>}
          {data.programme.status !== 'Draft' && data.programme.status !== 'Cancelled' && <Link className="button" to={'/programmes/' + encodeURIComponent(data.programme.slug)}>View Public Page <ArrowUpRight size={16} /></Link>}
        </div>
      </header>
      <nav aria-label="Project workspace" className="project-workspace-tabs">
        {tabs.filter(tab => tab === 'Overview' || tab === 'Posts' && (data.permissions.content || data.permissions.recruitment) ||
          tab === 'Applications' && data.permissions.recruitment || tab === 'Organizations & Sponsors' && (data.permissions.content || data.permissions.payments) ||
          tab === 'Fund Ledger' && data.permissions.finance).map(tab => <button className="button" type="button" aria-current={active === tab ? 'page' : undefined} onClick={() => select(tab)} key={tab}>{tab}</button>)}
      </nav>
      {active === 'Overview' && <ProjectOverview data={data} select={select} />}
      {active === 'Posts' && (data.permissions.content || data.permissions.recruitment) && <PostsList project={data.programme.id} admin embedded />}
      {active === 'Applications' && data.permissions.recruitment && <ApplicationsPage admin project={data.programme.id} />}
      {active === 'Organizations & Sponsors' && (data.permissions.content || data.permissions.payments) && <Organizations data={data} />}
      {active === 'Fund Ledger' && data.permissions.finance && <AdminFundLedger project={data.programme.id} collectOnBehalf />}
    </>}
  </section>
}

function ProjectOverview({ data, select }: { data: Workspace; select: (tab: string, extra?: Record<string, string>) => void }) {
  const { programme: project, permissions } = data
  const actions = [
    { label: 'New applications', count: data.newApplications, icon: ClipboardList, run: () => select('Applications', { status: 'Submitted' }) },
    { label: 'Expenses awaiting reconciliation', count: data.expensesAwaitingReview, icon: ReceiptText, run: () => select('Fund Ledger', { stage: 'AwaitingReconciliation' }) },
    { label: 'Interview emails to check', count: data.failedEmails, icon: FileText, run: () => select('Applications', { emailStatus: 'NeedsAction' }) },
  ]
  return <>
    <section className="completion-panel">
      <h3>Action Required</h3>
      <div className="project-actions-grid">
        {actions.filter(card => card.count !== null).map(({ label, count, run, icon: Icon }) => <button type="button" onClick={run} key={label}>
          <Icon size={19} aria-hidden="true" /><strong>{count}</strong><span>{label}</span>
        </button>)}
        {data.paymentsAwaitingReview !== null && <Link to={'/admin/donations?programmeId=' + project.id + '&needsReview=true'}>
          <ReceiptText size={19} aria-hidden="true" /><strong>{data.paymentsAwaitingReview}</strong><span>Payments requiring review</span>
        </Link>}
      </div>
    </section>
    <section className="completion-panel">
      <h3>Quick Actions</h3>
      <div className="completion-actions">
        {permissions.recruitment && <Link className="button button-primary" to={'/admin/posts/new?kind=VolunteerOpening&programmeId=' + project.id}>Create Volunteer Opening</Link>}
        {permissions.finance && <button className="button" onClick={() => select('Fund Ledger', { new: 'Expense' })}>Record Expense</button>}
        {permissions.content && <button className="button" onClick={() => select('Organizations & Sponsors', { new: 'Sponsor' })}>Add Sponsor</button>}
      </div>
    </section>
  </>
}

interface Sponsor { partnerId: number; name: string; role: string; description: string | null; displayOrder: number; logoUseApproved: boolean; isConfirmed: boolean; evidence: string }
interface Recipient { id: number; name: string; ngoId: number | null; isGiveAid: boolean; isApproved: boolean; configured: boolean }
function Organizations({ data }: { data: Workspace }) {
  return <>
    <section className="completion-panel"><h3><Building2 size={18} aria-hidden="true" /> Implementing Organization</h3>
      <p>{data.programme.ngoName}</p>
      {data.permissions.content && <Link to={'/admin/programmes/' + data.programme.id + '/edit'}>Change implementing organization</Link>}
    </section>
    {data.permissions.payments && <ProjectRecipient project={data.programme} />}
    {data.permissions.content && <ProjectSponsors project={data.programme} />}
  </>
}

function ProjectRecipient({ project }: { project: Programme }) {
  const recipients = useResource<Recipient[]>('/api/admin/programmes/' + project.id + '/recipients')
  const giveAidAccount = recipients.data?.find(row => row.isGiveAid)

  return <section className="completion-panel">
    <h3>PayPal Receiving Account</h3>
    {project.currency !== 'USD' ? <p>This project has a legacy {project.currency} ledger. New PayPal donations require a USD project.</p> : <>
      <p>All donations to this campaign go directly to the Give-AID admin PayPal account on behalf of {project.ngoName}.</p>
      <DataState {...recipients} english />
      {giveAidAccount && <p><strong>{giveAidAccount.name}</strong> · {giveAidAccount.isApproved ? 'Approved' : 'Approval Pending'} · {giveAidAccount.configured ? 'Configured' : 'Configuration Missing'}</p>}
      {recipients.data && !giveAidAccount && <p>Give-AID PayPal account has not been configured yet.</p>}
      <p><Link to={'/admin/recipients?programmeId=' + project.id}>Manage Give-AID PayPal account</Link></p>
    </>}
  </section>
}

function ProjectSponsors({ project }: { project: Programme }) {
  const [params] = useSearchParams()
  const base = '/api/admin/accountability/campaigns/' + project.id + '/sponsors'
  const existing = useResource<Sponsor[]>(base)
  const [search, setSearch] = useState('')
  const profiles = useResource<PageResult<Partner>>('/api/admin/partners?pageSize=30&search=' + encodeURIComponent(search))
  const [editing, setEditing] = useState<Sponsor | null>(null)
  const [selected, setSelected] = useState('')
  const [open, setOpen] = useState(params.get('new') === 'Sponsor')
  const [create, setCreate] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<unknown>()

  async function save(e: FormEvent<HTMLFormElement>) {
    e.preventDefault(); const data = new FormData(e.currentTarget); setBusy(true); setError(null)
    try {
      await request(base, { method: 'PUT', body: JSON.stringify({ partnerId: Number(selected), role: data.get('role'), description: data.get('description'),
        displayOrder: Number(data.get('displayOrder') || 0), evidence: data.get('evidence'), isConfirmed: data.has('confirmed'), logoUseApproved: data.has('logo') }) })
      setOpen(false); setEditing(null); existing.retry()
    } catch (failure) { setError(failure) }
    finally { setBusy(false) }
  }

  async function newProfile(e: FormEvent<HTMLFormElement>) {
    e.preventDefault(); const data = new FormData(e.currentTarget)
    const value = (key: string) => String(data.get(key) || '').trim() || null
    setBusy(true); setError(null)
    try {
      const row = await request<Partner>('/api/admin/project-workspaces/' + project.id + '/sponsors/profile', { method: 'POST',
        body: JSON.stringify({ name: value('name'), websiteUrl: value('website'), logoUrl: value('logo'), description: value('description'), contactEmail: value('email'), isActive: true }) })
      setSearch(row.name); setSelected(String(row.id)); setCreate(false); profiles.retry()
    } catch (failure) { setError(failure) }
    finally { setBusy(false) }
  }

  return <section className="completion-panel">
    <div className="directory-heading">
      <h3><Handshake size={18} aria-hidden="true" /> Sponsors &amp; Partners</h3>
      <button type="button" className="button" onClick={() => { setSelected(''); setEditing(null); setOpen(true) }}>Add Sponsor</button>
    </div>
    <DataState {...existing} english />
    {existing.data?.map(row => <div className="completion-actions" key={row.partnerId}>
      <p><strong>{row.name}</strong> · {row.role} · {row.isConfirmed ? 'Published' : 'Pending approval'}</p>
      <button className="button" onClick={() => { setEditing(row); setSelected(String(row.partnerId)); setOpen(true) }}>Edit Association</button>
      <button className="button" disabled={busy} onClick={async () => {
        if (!window.confirm('Remove this sponsor from the project?')) return
        try { await request(base + '/' + row.partnerId, { method: 'DELETE' }); existing.retry() } catch (failure) { setError(failure) }
      }}>Remove</button>
    </div>)}
    {open && <form className="editor-form" key={editing?.partnerId || 'new'} onSubmit={save}>
      <label>Find a sponsor<input type="search" value={search} onChange={e => setSearch(e.target.value)} /></label>
      <label>Sponsor profile<select required value={selected} onChange={e => setSelected(e.target.value)}>
        <option value="">Choose a profile</option>
        {editing && !profiles.data?.items.some(row => row.id === editing.partnerId) && <option value={editing.partnerId}>{editing.name}</option>}
        {profiles.data?.items.map(row => <option value={row.id} key={row.id}>{row.name}</option>)}
      </select></label>
      <button type="button" className="button" onClick={() => setCreate(!create)}>Create Sponsor Profile</button>
      <label>Role<input name="role" required maxLength={100} defaultValue={editing?.role} /></label>
      <label>Contribution<textarea name="description" maxLength={1000} defaultValue={editing?.description || ''} /></label>
      <label>Display order<input name="displayOrder" type="number" min="0" max="10000" defaultValue={editing?.displayOrder || 0} /></label>
      <label>Internal confirmation notes<textarea name="evidence" maxLength={2000} defaultValue={editing?.evidence} /></label>
      <label className="checkbox-label"><input type="checkbox" name="confirmed" defaultChecked={editing?.isConfirmed} />Confirm and publish association</label>
      <label className="checkbox-label"><input type="checkbox" name="logo" defaultChecked={editing?.logoUseApproved} />Approve logo for public display</label>
      <button className="button button-primary" disabled={busy}>Save Association</button>
    </form>}
    {create && <form className="editor-form workflow-preview completion-panel" onSubmit={newProfile}>
      <h4>New Sponsor Profile</h4><label>Name<input name="name" required maxLength={150} /></label>
      <label>Website<input name="website" type="url" maxLength={500} /></label>
      <label>Logo URL<input name="logo" type="url" maxLength={500} /></label>
      <label>Public contact email<input name="email" type="email" maxLength={254} /></label>
      <label>Public description<textarea name="description" maxLength={1000} /></label>
      <button className="button button-primary" disabled={busy}>Save Sponsor Profile</button>
    </form>}
    <FormError error={error} />
    {selected && profiles.data?.items.find(p => String(p.id) === selected && p.logoUrl) && <p><img alt="Sponsor logo" src={publicImageUrl(profiles.data.items.find(p => String(p.id) === selected)?.logoUrl)} /></p>}
  </section>
}

interface GmailState { configured: boolean; connected: boolean; mailbox: string | null; expectedMailbox: string | null }
export function GmailSettings() {
  const [params] = useSearchParams()
  const result = useResource<GmailState>('/api/admin/gmail')
  const [error, setError] = useState<unknown>()
  const [notice, setNotice] = useState('')
  const [busy, setBusy] = useState(false)

  async function connect() {
    setBusy(true); setError(null)
    try { const response = await request<{ url: string }>('/api/admin/gmail/connect', { method: 'POST' }); window.location.assign(response.url) }
    catch (failure) { setError(failure); setBusy(false) }
  }

  async function sendTest(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const email = new FormData(event.currentTarget).get('email')
    setBusy(true); setError(null); setNotice('')
    try {
      await request('/api/admin/gmail/test', { method: 'POST', body: JSON.stringify({ email }) })
      setNotice('Gmail accepted the test message.')
    } catch (failure) { setError(failure) }
    finally { setBusy(false) }
  }

  return <section className="completion-panel"><h2>Gmail Settings</h2><p>Connect the designated recruiting mailbox to send interview invitations.</p>
    <DataState {...result} english />{result.data && <>
      <p><strong>{result.data.connected ? 'Connected' : result.data.configured ? 'Disconnected' : 'Configuration required'}</strong>
        {(result.data.mailbox || result.data.expectedMailbox) && ' · ' + (result.data.mailbox || result.data.expectedMailbox)}</p>
      {!result.data.configured && <p>Configure the Gmail OAuth client, callback URL, and designated sending mailbox on the API server.</p>}
      {params.get('result') === 'failed' && <p role="alert">Gmail connection failed. Reconnect using the designated mailbox.</p>}
      <button type="button" className="button button-primary" onClick={connect} disabled={busy || !result.data.configured}>{result.data.connected ? 'Reconnect' : 'Connect Gmail'}</button>
      {result.data.connected && <form className="editor-form" onSubmit={sendTest}>
        <label>Designated test inbox<input name="email" type="email" maxLength={254} required /></label>
        <button className="button" disabled={busy}>Send Test Email</button>
      </form>}
    </>}{notice && <p role="status">{notice}</p>}<FormError error={error} />
  </section>
}
