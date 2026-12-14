import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { useResource } from '../api/useResource'
import { request } from '../api/request'
import { DataState, Pagination } from '../components/DataStates'
import type { PageResult } from '../shared/accounts'
import type { Partner, Programme } from '../shared/website'
import { FieldError, FormError, type CheckoutInfo } from './shared'
import './completion.css'

interface Sponsor { partnerId: number; name: string; logoUrl: string | null; websiteUrl: string | null; role: string; description: string | null; displayOrder: number; isConfirmed: boolean; logoUseApproved: boolean; evidence: string | null; contactEmail?: string | null }
function safeUrl(url: string | null) { try { const u = new URL(url || ''); return ['http:', 'https:'].includes(u.protocol) && !u.username && !u.password ? u.href : null } catch { return null } }
export function CampaignSponsors({ id }: { id: number }) {
  const result = useResource<Sponsor[]>(`/api/accountability/campaigns/${id}/sponsors`)
  return <section className="completion-panel"><h2>Sponsors &amp; Partners</h2><DataState {...result} english />{result.data && (!result.data.length ? <p>No confirmed supporting organizations have been published.</p> : <div className="completion-grid">{result.data.map(s => <article key={s.partnerId}>{s.logoUrl && <img src={s.logoUrl} alt={s.name} loading="lazy" referrerPolicy="no-referrer" />}<h3>{s.name}</h3><p><strong>{s.role}</strong></p><p>{s.description}</p>{safeUrl(s.websiteUrl) && <a className="text-link" href={safeUrl(s.websiteUrl)!} target="_blank" rel="noopener noreferrer">Visit Website ↗</a>}{s.contactEmail && <p><a href={'mailto:' + s.contactEmail}>{s.contactEmail}</a></p>}</article>)}</div>)}</section>
}
export function AdminCampaignExtrasToggle({ programme }: { programme: Programme; reload?: () => void }) {
  const [open, setOpen] = useState(false)
  return <section className="completion-panel"><button className="button" aria-expanded={open} onClick={() => setOpen(!open)}>PayPal Account, Sponsors &amp; Funds</button>{open && <AdminCampaignExtras programme={programme} />}</section>
}
function AdminCampaignExtras({ programme }: { programme: Programme }) {
  const sponsors = useResource<Sponsor[]>(`/api/admin/accountability/campaigns/${programme.id}/sponsors`)
  const [partnerPage,setPartnerPage]=useState(1), [partnerSearch,setPartnerSearch]=useState('')
  const partners = useResource<PageResult<Partner>>('/api/admin/partners?pageSize=50&page='+partnerPage+'&search='+encodeURIComponent(partnerSearch))
  const recipients = useResource<Recipient[]>('/api/admin/recipients')
  const giveAidAccount = recipients.data?.find(r => r.isGiveAid)
  const [editing, setEditing] = useState<Sponsor | null>(null), [error, setError] = useState<unknown>(null), [busy, setBusy] = useState(false)
  async function sponsor(e: FormEvent<HTMLFormElement>) {
    e.preventDefault(); setBusy(true); setError(null); const f = new FormData(e.currentTarget)
    try { await request(`/api/admin/accountability/campaigns/${programme.id}/sponsors`, { method: 'PUT', body: JSON.stringify({ partnerId: Number(f.get('partnerId')), role: f.get('role'), description: f.get('description'), displayOrder: Number(f.get('displayOrder')), isConfirmed: f.has('confirmed'), logoUseApproved: f.has('logo'), evidence: f.get('evidence') }) }); setEditing(null); sponsors.retry() } catch (ex) { setError(ex) } finally { setBusy(false) }
  }
  return <><section className="completion-panel"><h2>PayPal Receiving Account</h2>
    <p>All USD campaign donations are received centrally by the Give-AID PayPal account on behalf of {programme.ngoName}.</p>
    <DataState {...recipients} />
    {programme.currency !== 'USD' ? <p>PayPal Sandbox requires a USD campaign.</p> : giveAidAccount ? <p>Active Account <strong>{giveAidAccount.name}</strong> · {giveAidAccount.isApproved && giveAidAccount.configured ? 'Ready' : 'Configuration or Approval Needed'}</p> : recipients.data && <p>Give-AID PayPal account is not configured yet.</p>}
    <div className="completion-actions">
      <Link className="text-link" to={`/admin/recipients?programmeId=${programme.id}`}>Manage Give-AID PayPal Account →</Link>
    </div>
  </section>
    <section className="completion-panel"><h2>Sponsors &amp; Partners</h2><DataState {...sponsors} /><DataState {...partners} /><div className="completion-actions">{sponsors.data?.map(s => <div key={s.partnerId}><strong>{s.name}</strong> · {s.role} · {s.isConfirmed ? "Confirmed" : "Private"} <button className="button" onClick={() => setEditing(s)}>Edit</button><button className="button" disabled={busy} onClick={async () => { setBusy(true); setError(null); try { await request(`/api/admin/accountability/campaigns/${programme.id}/sponsors/${s.partnerId}`, { method: 'DELETE' }); sponsors.retry() } catch(ex) { setError(ex) } finally { setBusy(false) } }}>Remove</button></div>)}</div>
    <form key={editing?.partnerId || 'new'} className="editor-form" onSubmit={sponsor}><h3>{editing ? "Edit Sponsor" : "Add Sponsor"}</h3><label>Find a Partner<input type="search" value={partnerSearch} onChange={e => {setPartnerSearch(e.target.value);setPartnerPage(1)}} /></label>{partners.data && <Pagination page={partnerPage} totalCount={partners.data.totalCount} pageSize={50} onChange={setPartnerPage} />}<label>Partners<select name="partnerId" required defaultValue={editing?.partnerId || ''}><option value="">Choose a Partner</option>{editing && !partners.data?.items.some(p => p.id===editing.partnerId) && <option value={editing.partnerId}>{editing.name}</option>}{partners.data?.items.map(p => <option value={p.id} key={p.id}>{p.name}</option>)}</select></label><label>Role<input name="role" required maxLength={100} defaultValue={editing?.role} /><FieldError error={error} name="Role" /></label><label>Description<textarea name="description" maxLength={1000} defaultValue={editing?.description || ''} /></label><label>Order<input name="displayOrder" type="number" min="0" max="10000" defaultValue={editing?.displayOrder || 0} /></label><label>Confirmation Reference<textarea name="evidence" maxLength={2000} defaultValue={editing?.evidence || ''} /></label><label className="checkbox-label"><input name="confirmed" type="checkbox" defaultChecked={editing?.isConfirmed} />Confirm and Publish Relationship</label><label className="checkbox-label"><input name="logo" type="checkbox" defaultChecked={editing?.logoUseApproved} />Logo Approved for Display</label><button className="button button-primary" disabled={busy}>Save Sponsor</button>{editing && <button className="button" type="button" onClick={() => setEditing(null)}>Add Another Sponsor</button>}</form></section><FormError error={error} /><Link className="button" to={`/admin/funds?programmeId=${programme.id}`}>Open Fund Ledger →</Link></>
}
interface Recipient { id: number; name: string; configurationKey: string; merchantId: string; ngoId: number | null; isGiveAid: boolean; isApproved: boolean; configured: boolean; rowVersion: string; cardFieldsEnabled: boolean; configurationIssue: string | null }
export function AdminRecipients() {
  const [params] = useSearchParams()
  const programmeId = params.get('programmeId') || ''
  const returnUrl = /^[1-9]\d{0,9}$/.test(programmeId) ? `/admin/programmes/${programmeId}/edit` : ''
  return <RecipientDirectory key={returnUrl} returnUrl={returnUrl} />
}
function RecipientDirectory({ returnUrl }: { returnUrl: string }) {
  const result = useResource<Recipient[]>('/api/admin/recipients'), [editing, setEditing] = useState<Recipient | null>(null)
  const support = useResource<CheckoutInfo>('/api/checkout')
  const [busy, setBusy] = useState(false), [error, setError] = useState<unknown>(null)
  const [notice, setNotice] = useState('')
  const [connection, setConnection] = useState<{ id: number; text: string; connected: boolean }>()
  const [formVersion, setFormVersion] = useState(0)
  const existingGiveAid = result.data?.find(r => r.isGiveAid) ?? null
  function reset() {
    setEditing(null)
    setError(null)
    setFormVersion(version => version + 1)
  }
  async function save(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    if (busy) return
    setNotice('')
    const f = new FormData(e.currentTarget)
    setBusy(true)
    setError(null)
    try {
      await request('/api/admin/recipients' + (editing ? '/' + editing.id : ''), {
        method: editing ? 'PUT' : 'POST',
        body: JSON.stringify({ name: f.get('name'), configurationKey: f.get('configurationKey'), merchantId: f.get('merchantId'), ngoId: null, isGiveAid: true, isApproved: f.has('approved'), rowVersion: editing?.rowVersion }),
      })
      result.retry()
      support.retry()
      setConnection(undefined)
      reset()
      setNotice(returnUrl ? "Give-AID PayPal account saved. Return to the project." : "Give-AID PayPal account saved.")
    } catch (ex) { setError(ex) } finally { setBusy(false) }
  }
  async function checkConnection(recipient: Recipient) {
    setBusy(true)
    setConnection(undefined)
    try {
      await request(`/api/admin/recipients/${recipient.id}/connection-check`, { method: 'POST' })
      setConnection({ id: recipient.id, text: "PayPal Sandbox authenticated this app. Use a test transaction to verify the receiving account.", connected: true })
    } catch (ex) {
      setConnection({ id: recipient.id, text: ex instanceof Error ? ex.message : "Could not connect to PayPal Sandbox.", connected: false })
    } finally { setBusy(false) }
  }
  return <>
    {returnUrl && <Link className="text-link" to={returnUrl}>← Back to Campaign</Link>}
    <h2>Give-AID PayPal Account</h2>
    <p>All donations—both Give-AID support and individual campaigns—are received by this single Give-AID PayPal Sandbox account.</p>
    {support.data && <p>Checkout Status · {support.data.canPay ? "Donations Enabled" : "Donations Unavailable"}
      {!support.data.purpose && " · Donation purpose is unpublished"}
      {result.data && !existingGiveAid && " · Give-AID PayPal account is missing"}</p>}
    <DataState {...result} />
    {notice && <p role="status" className="data-message">{notice}</p>}
    <div className="completion-grid">{result.data?.filter(r => r.isGiveAid).map(r => <article key={r.id} className="completion-panel">
      <h3>{r.name}</h3>
      <p>Give-AID Admin Account · {r.isApproved ? "Approved" : "Approval Pending"} · {r.configured ? "Configured" : "Configuration Missing"}</p>
      <p>{r.configurationKey}</p>
      {r.configurationIssue && <p>{r.configurationIssue}</p>}
      {r.configured && <p>{r.cardFieldsEnabled ? "PayPal Wallet and Test Cards" : "PayPal Wallet"}</p>}
      <div className="completion-actions">
        <button className="button" disabled={busy} onClick={() => { setEditing(r); setError(null); setNotice('') }}>Edit</button>
        {r.configured && <button className="button" disabled={busy} onClick={() => checkConnection(r)}>Check Connection</button>}
      </div>
      {connection?.id === r.id && <p role={connection.connected ? 'status' : 'alert'}>{connection.text}</p>}
    </article>)}</div>
    {(!existingGiveAid || editing) && <form className="completion-panel editor-form" key={(editing?.id || 'new') + ':' + formVersion} onSubmit={save}>
      <h3>{editing ? "Edit Give-AID PayPal Account" : "Configure Give-AID PayPal Account"}</h3>
      <fieldset disabled={busy}>
        <label>Recipient Name<input name="name" required maxLength={150} defaultValue={editing?.name || 'Give-AID'} /><FieldError error={error} name="Name" /></label>
        <label>Server Configuration Key<input name="configurationKey" pattern="[A-Za-z][A-Za-z0-9_\x2D]{0,63}" required maxLength={64} defaultValue={editing?.configurationKey || 'GiveAid'} placeholder="GiveAid" /><FieldError error={error} name="ConfigurationKey" /></label>
        <label>Merchant ID Sandbox<input name="merchantId" required pattern="[A-Za-z0-9]{5,128}" maxLength={128} defaultValue={editing?.merchantId} /><FieldError error={error} name="MerchantId" /></label>
        <p className="field-hint">Use the server configuration key (for example, GiveAid). Store the app Client ID and Client Secret in backend user-secrets or environment variables.</p>
        <label className="checkbox-label"><input type="checkbox" name="approved" defaultChecked={editing ? editing.isApproved : true} />Approve Account for All Donations</label>
      </fieldset>
      <FormError error={error} />
      <div className="completion-actions"><button className="button button-primary" disabled={busy}>Save Account</button>{editing && <button className="button" type="button" disabled={busy} onClick={reset}>Cancel</button>}</div>
    </form>}
    <Link className="text-link" to="/admin/content">Edit Give-AID Donation Purpose →</Link>
  </>
}
