import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { request } from '../api/request'
import { useResource } from '../api/useResource'
import { DataState, Pagination } from '../components/DataStates'
import { useUnsavedForm } from '../components/useUnsavedForm'
import { DonationLookup } from '../donations/DonationLookup'
import type { PageResult } from '../shared/accounts'
import { money } from '../shared/website'
import { FileButton, FormError } from './shared'
import { FundTimelineItem } from './FundsPanel'
import { vietnamTime } from './values'

interface Entry {
  id: number; programmeId: number | null; kind: 'Expense' | 'CampaignUpdate' | 'Transfer'; occurredAtUtc: string; title: string;
  description: string; outcome: string | null; amount: string; currency: string; reportedBy: string; reviewStage: string;
  correctionReason: string | null; rowVersion: string; hasDocument: boolean; documentPublicApproved: boolean; hasPublicDocument: boolean;
  reconciledAtUtc?: string; publishedAtUtc?: string; reconciledByUserId?: number; publishedByUserId?: number
}
interface Ledger { currency: string; received: string; fees: string | null; refunds: string; spent: string; transfers: string; remaining: string; feesIncomplete: boolean }
interface Revision { id: number; createdAtUtc: string; updatedByUserId: number; reason: string }
const stages: Record<string, string> = { Draft: 'Draft', AwaitingReconciliation: 'Awaiting Reconciliation', Reconciled: 'Reconciled', Published: 'Published', Returned: 'Returned for Correction' }
const actions: Record<string, string> = { Draft: 'Submit', Returned: 'Submit', AwaitingReconciliation: 'Reconcile', Reconciled: 'Publish' }
const kinds = { Expense: 'Expense', CampaignUpdate: 'Progress Update', Transfer: 'Transfer to Organization' }

export function AdminFundLedger({ project, collectOnBehalf = true }: { project?: number; collectOnBehalf?: boolean }) {
  const [params, setParams] = useSearchParams()
  const selected = project ? String(project) : params.get('programmeId') || ''
  const allProjects = !project && !selected && params.get('allProjects') === 'true'
  return <section>
    <h2>Fund Ledger</h2>
    <p>Record an expense, submit it for reconciliation, then preview and publish the verified entry.</p>
    {!project && <DonationLookup kind="programmes" label="Project (leave blank for the Give-AID General Fund)" selectedId={selected} onChange={id => {
      const next = new URLSearchParams(params); next.delete('page'); next.delete('allProjects'); if (id) next.set('programmeId', id); else next.delete('programmeId'); setParams(next)
    }} />}
    {!project && <button className="button" type="button" onClick={() => {
      const next = new URLSearchParams(params); next.delete('page'); next.delete('programmeId')
      if (allProjects) next.delete('allProjects'); else next.set('allProjects', 'true')
      setParams(next)
    }}>{allProjects ? 'View General Fund' : 'View All Project Entries'}</button>}
    <LedgerEditor key={allProjects ? 'all' : selected} allProjects={allProjects} project={selected} collectOnBehalf={collectOnBehalf} />
  </section>
}

function LedgerEditor({ project, allProjects, collectOnBehalf }: { project: string; allProjects: boolean; collectOnBehalf: boolean }) {
  const [params, setParams] = useSearchParams()
  const stage = params.get('stage') || ''
  const page = Math.max(1, Number(params.get('page')) || 1)
  const formType = params.get('new') === 'Expense' ? 'Expense' : null
  const [editing, setEditing] = useState<Entry | null>(null)
  const [formOpen, setFormOpen] = useState(!!formType)
  const args = new URLSearchParams({ page: String(page), pageSize: '12' })
  if (project) args.set('programmeId', project)
  if (allProjects) args.set('allProjects', 'true')
  if (stage) args.set('stage', stage)
  if (params.get('search')) args.set('search', params.get('search')!)
  const entries = useResource<PageResult<Entry>>('/api/admin/accountability/funds?' + args)
  const totals = useResource<Ledger>(allProjects ? null : '/api/admin/accountability/ledger' + (project ? '?programmeId=' + project : ''))
  function reload(entry: Entry) { setEditing(entry); entries.retry(); totals.retry() }
  function setFilter(key: string, value: string) {
    const next = new URLSearchParams(params); next.delete('page')
    if (value) next.set(key, value); else next.delete(key)
    setParams(next)
  }

  return <>
    <DataState {...totals} english />
    {totals.data && <dl className="completion-facts">
      {([['Donations Received', totals.data.received], ['Refunds', totals.data.refunds], ['Recorded Fees', totals.data.fees],
        ['Reconciled Expenses', totals.data.spent], ['Transfers', totals.data.transfers], ['Reported Balance', totals.data.remaining]] as const).map(([label, value]) =>
        <div key={label}><dt>{label}</dt><dd>{value == null ? 'Pending' : money(value, totals.data!.currency)}</dd></div>)}
    </dl>}
    {totals.data?.feesIncomplete && <p>Some payment fees are still pending.</p>}
    {project && <Link to={'/admin/donations?programmeId=' + project}>View project donations</Link>}
    {!project && !allProjects && <Link to="/giveaid/use-of-funds">View the public report</Link>}
    <form className="search-form" onSubmit={event => { event.preventDefault(); setFilter('search', String(new FormData(event.currentTarget).get('search') || '')) }}>
      <label>Search entries<input name="search" type="search" maxLength={100} defaultValue={params.get('search') || ''} /></label>
      <label>Stage<select value={stage} onChange={event => setFilter('stage', event.target.value)}><option value="">All stages</option>
        {Object.entries(stages).map(([key, title]) => <option key={key} value={key}>{title}</option>)}
      </select></label><button className="button">Search</button>
      {!allProjects && <button type="button" className="button button-primary" onClick={() => { setEditing(null); setFormOpen(true) }}>Record Expense</button>}
    </form>
    <DataState {...entries} english />
    {entries.data && !entries.data.items.length && <p className="data-message">No fund entries match this view.</p>}
    {entries.data && !!entries.data.items.length && <div className="table-scroll"><table className="data-table">
      <thead><tr><th>Entry</th><th>Amount</th><th>Stage</th><th>Action</th></tr></thead>
      <tbody>{entries.data.items.map(entry => <tr key={entry.id}>
        <td>{entry.title}<small className="table-subtitle">{kinds[entry.kind]}{allProjects && ' · ' + entry.reportedBy}</small></td>
        <td>{entry.kind === 'CampaignUpdate' ? '—' : money(entry.amount, entry.currency)}</td>
        <td>{stages[entry.reviewStage]}</td>
        <td><button className="button" onClick={() => { setEditing(entry); setFormOpen(true) }}>Open Entry</button></td>
      </tr>)}</tbody>
    </table></div>}
    {entries.data && entries.data.totalCount > entries.data.pageSize && <Pagination page={page} pageSize={entries.data.pageSize} totalCount={entries.data.totalCount} onChange={p => setFilter('page', String(p))} english />}
    {formOpen && (!allProjects || editing) && <EntryEditor key={editing?.id || 'new'} row={editing} project={editing?.programmeId ? String(editing.programmeId) : project} collectOnBehalf={collectOnBehalf} onSave={reload} />}
  </>
}

function EntryEditor({ row, project, collectOnBehalf, onSave }: { row: Entry | null; project: string; collectOnBehalf: boolean; onSave: (entry: Entry) => void }) {
  const [kind, setKind] = useState<Entry['kind']>(row?.kind || 'Expense')
  const [error, setError] = useState<unknown>()
  const [busy, setBusy] = useState(false)
  const [preview, setPreview] = useState<Entry>()
  const [reason, setReason] = useState('')
  const [history, setHistory] = useState<Revision[]>()
  const draft = !row || ['Draft', 'Returned'].includes(row.reviewStage)
  const endpoint = '/api/admin/accountability/funds' + (row ? '/' + row.id : '')
  const unsaved = useUnsavedForm()

  function fields(form: HTMLFormElement) {
    const data = new FormData(form)
    const get = (key: string) => String(data.get(key) || '')
    return {
      programmeId: project ? Number(project) : null, kind, occurredAtUtc: get('date') ? new Date(get('date') + '+07:00').toISOString() : '',
      title: get('title'), description: get('description'), outcome: get('outcome'), amount: kind === 'CampaignUpdate' ? '0.00' : get('amount'),
      currency: row?.currency || 'USD', reportedBy: get('reportedBy'), rowVersion: row?.rowVersion, documentPublicApproved: row?.documentPublicApproved ?? false,
    }
  }

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBusy(true); setError(null)
    try {
      onSave(await request<Entry>(endpoint, { method: row ? 'PUT' : 'POST', body: JSON.stringify(fields(event.currentTarget)) }))
      unsaved.markSaved()
    } catch (failure) { setError(failure) }
    finally { setBusy(false) }
  }

  async function transition(action: string) {
    setBusy(true); setError(null)
    try { onSave(await request<Entry>(endpoint + '/transition', { method: 'POST', body: JSON.stringify({ action, reason, rowVersion: row?.rowVersion }) })); setReason('') }
    catch (failure) { setError(failure) }
    finally { setBusy(false) }
  }

  async function upload(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!row) return
    setBusy(true); setError(null)
    const data = new FormData(event.currentTarget)
    data.set('rowVersion', row.rowVersion)
    try { await request(endpoint + '/document', { method: 'POST', body: data }); onSave(await request<Entry>(endpoint)) }
    catch (failure) { setError(failure) }
    finally { setBusy(false) }
  }

  return <section className="completion-panel">
    <h3>{row ? row.title : 'Record a Fund Entry'}</h3>
    {row && <p role="status">{stages[row.reviewStage]}{row.correctionReason && ' · ' + row.correctionReason}</p>}
    {draft && <form className="editor-form" ref={unsaved.ref} onChange={unsaved.onChange} onSubmit={save}>
      <label>Entry type<select value={kind} onChange={event => setKind(event.target.value as Entry['kind'])}>
        <option value="Expense">Expense</option><option value="CampaignUpdate">Progress Update</option>
        {project && collectOnBehalf && <option value="Transfer">Transfer to Organization</option>}
      </select></label>
      <label>Date and time (Vietnam time)<input name="date" type="datetime-local" required defaultValue={row?.occurredAtUtc ? new Date(Date.parse(row.occurredAtUtc) + 7 * 3600000).toISOString().slice(0, 16) : ''} /></label>
      <label>Title<input name="title" required maxLength={200} defaultValue={row?.title} /></label>
      <label>{kind === 'CampaignUpdate' ? 'Work completed and next steps' : 'Payment purpose'}<textarea name="description" required maxLength={10000} defaultValue={row?.description} /></label>
      <label>{kind === 'CampaignUpdate' ? 'Results to date' : 'Outcome or goods received'}<textarea name="outcome" maxLength={2000} defaultValue={row?.outcome || ''} /></label>
      {kind !== 'CampaignUpdate' && <label>Amount ({row?.currency || 'USD'})<input name="amount" inputMode="decimal" required maxLength={19} defaultValue={row?.amount || ''} /></label>}
      <label>Reporting organization<input name="reportedBy" required maxLength={200} defaultValue={row?.reportedBy} /></label>
      <div className="completion-actions">
        <button className="button button-primary" disabled={busy}>Save Draft</button>
        <button className="button" type="button" onClick={() => {
          if (!unsaved.ref.current) return
          const data = fields(unsaved.ref.current)
          if (!data.occurredAtUtc) { setError(new Error('Choose a date to preview this entry.')); return }
          if (data.kind !== 'CampaignUpdate' && !/^[0-9]{1,16}(\.[0-9]{1,2})?$/.test(data.amount)) { setError(new Error('Enter a valid amount to preview this entry.')); return }
          setPreview({ ...data, id: row?.id || 0, reviewStage: 'Draft', correctionReason: null, rowVersion: row?.rowVersion || '',
            hasDocument: row?.documentPublicApproved ?? false, hasPublicDocument: row?.hasPublicDocument ?? false })
        }}>Preview</button>
      </div>
    </form>}
    {row && <div className="editor-form">
      {row.hasDocument && <FileButton path={'/api/admin/accountability/documents/' + row.id + '?original=true'} label="View Original Evidence" />}
      <form className="editor-form" onSubmit={upload}>
        <label>Evidence (PDF, PNG, or JPEG)<input type="file" name="file" accept="application/pdf,image/png,image/jpeg" required /></label>
        <label className="checkbox-label"><input name="publicCopy" type="checkbox" value="true" />This is a separately redacted public copy</label>
        <button className="button" disabled={busy}>Upload Evidence</button>
      </form>
      {row.hasPublicDocument && !row.documentPublicApproved && <div className="completion-actions">
        <FileButton path={'/api/admin/accountability/documents/' + row.id} label="View Redacted Evidence" />
        <button className="button" disabled={busy} onClick={() => transition('ApproveEvidence')}>Approve Public Evidence</button>
      </div>}
      {row.reconciledAtUtc && <p>Reconciled by administrator {row.reconciledByUserId} · {vietnamTime(row.reconciledAtUtc)}</p>}
      {row.publishedAtUtc && <p>Published by administrator {row.publishedByUserId} · {vietnamTime(row.publishedAtUtc)}</p>}
      <div className="completion-actions">
        {actions[row.reviewStage] && <button className="button button-primary" disabled={busy} onClick={() => transition(actions[row.reviewStage])}>
          {actions[row.reviewStage] === 'Submit' ? 'Submit for Reconciliation' : actions[row.reviewStage]}
        </button>}
        {!draft && <button className="button" onClick={() => setPreview({ ...row, hasDocument: row.documentPublicApproved })}>Preview</button>}
        <button className="button" disabled={busy} onClick={async () => {
          try { setHistory(await request<Revision[]>(endpoint + '/history')) } catch (failure) { setError(failure) }
        }}>View Correction History</button>
      </div>
      {!draft && <label>Reason for correction<input value={reason} onChange={e => setReason(e.target.value)} maxLength={1000} />
        <button className="button" disabled={busy || !reason.trim()} onClick={() => transition('Return')}>Return for Correction</button>
      </label>}
      {history && <section><h4>Correction History</h4>{history.length === 0 ? <p>No corrections recorded.</p> : <ul>{history.map(item => <li key={item.id}>{vietnamTime(item.createdAtUtc)} · {item.reason} · administrator {item.updatedByUserId}</li>)}</ul>}</section>}
    </div>}
    {preview && <section className="workflow-preview" aria-label="Public timeline preview">
      <button className="button" onClick={() => setPreview(undefined)}>Close Preview</button>
      <ol className="funds-timeline"><FundTimelineItem entry={preview} /></ol>
    </section>}
    <FormError error={error} />
  </section>
}
