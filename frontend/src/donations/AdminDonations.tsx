import { useRef, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { ArrowUpRight, Building2, CircleHelp, FolderHeart, HeartHandshake, ListFilter, RefreshCw, Search, Wallet } from 'lucide-react'
import { useResource } from '../api/useResource'
import { DataState, Pagination } from '../components/DataStates'
import { StatusBadge } from '../components/StatusBadge'
import type { PageResult } from '../shared/accounts'
import type { Donation, DonationBreakdown, DonationStatistics } from '../shared/donations'
import { donationStatuses } from '../shared/donations'
import { dateTime, money } from '../shared/website'
import { DonationLookup } from './DonationLookup'
import './admin-donations.css'

const filterKeys = ['search', 'status', 'targetType', 'causeId', 'ngoId', 'programmeId', 'needsReview', 'fromDate', 'toDate'] as const
const views = [['donations', "Transactions"], ['Cause', "Cause"], ['Programme', "Campaign"], ['Ngo', 'Theo NGO']] as const
type View = typeof views[number][0]

export function AdminDonationsPage() {
  const [params, setParams] = useSearchParams()
  const filter = new URLSearchParams()
  for (const key of filterKeys) if (params.get(key)) filter.set(key, params.get(key)!)
  const filtered = filter.size > 0
  const currency = params.get('currency') === 'VND' ? 'VND' : 'USD'
  filter.set('currency', currency)
  const query = filter.toString()
  const requestedPage = Number(params.get('page') || 1)
  const page = Number.isInteger(requestedPage) && requestedPage > 0 && requestedPage <= 1000000 ? requestedPage : 1
  const view: View = views.some(([value]) => value === params.get('view')) ? params.get('view') as View : 'donations'
  const result = useResource<PageResult<Donation>>(view === 'donations' ? `/api/admin/donations?page=${page}&pageSize=12&${query}` : null, { keepPreviousData: true })
  const statistics = useResource<DonationStatistics>(`/api/admin/donations/statistics?${query}`, { keepPreviousData: true })
  const [revision, setRevision] = useState(0)
  const [error, setError] = useState('')
  const tabs = useRef<(HTMLButtonElement | null)[]>([])
  const form = useRef<HTMLFormElement>(null)
  function change(patch: Record<string, string>, resetPage = true) {
    setError('')
    const next = new URLSearchParams(params)
    for (const [key, value] of Object.entries(patch)) if (value) next.set(key, value); else next.delete(key)
    if (resetPage) next.delete('page')
    setParams(next)
  }
  function refresh() { result.retry(); statistics.retry(); setRevision(value => value + 1) }
  function clear() {
    setError('')
    form.current?.reset()
    const next = new URLSearchParams()
    if (view !== 'donations') next.set('view', view)
    if (currency === 'VND') next.set('currency', currency)
    setParams(next)
  }
  const advanced = ['targetType', 'causeId', 'ngoId', 'programmeId', 'fromDate', 'toDate'].some(key => params.has(key)) ||
    !['', 'Paid', 'Pending'].includes(params.get('status') || '')
  const targetType = params.get('targetType') || ''
  const stats = statistics.data
  return <div className="admin-donations"><div className="donation-manager-heading">
    <div><h2>Donation Reports</h2><p>Find transactions and review confirmed amounts by destination.</p></div>
    <div className="donation-manager-controls">
      <label>Currency <select value={currency} onChange={event => change({ currency: event.target.value })}>
        <option value="USD">USD · Sandbox</option><option value="VND">VND · Historical</option>
      </select></label>
      <button type="button" className="button button-outline" disabled={result.loading || statistics.loading} onClick={refresh}><RefreshCw size={15} aria-hidden="true" /> Refresh</button>
    </div>
  </div><section className="donation-manager-metrics" aria-label={filtered ? 'Filtered Totals' : 'Platform Totals'} aria-busy={statistics.loading}>
    <DataState {...statistics} loading={statistics.loading && !stats} />{stats && <>
      <button type="button" className="donation-manager-metric donation-manager-metric--primary" onClick={() => change({ status: 'Paid', needsReview: '' })}><span><Wallet size={18} aria-hidden="true" /> Paid</span><strong>{money(stats.paidAmount, currency)}</strong><small>{stats.paidCount} successful donations</small></button>
      <button type="button" className="donation-manager-metric" onClick={() => change({ targetType: 'Programme' })}><span><FolderHeart size={18} aria-hidden="true" /> Campaign</span><strong>{money(stats.programmePaidAmount, currency)}</strong><small>Assigned to a campaign</small></button>
      <button type="button" className="donation-manager-metric" onClick={() => change({ targetType: 'GeneralCause', ngoId: '', programmeId: '' })}><span><HeartHandshake size={18} aria-hidden="true" /> Cause Fund</span><strong>{money(stats.generalCausePaidAmount, currency)}</strong><small>Donated directly to a cause fund</small></button>
      <button type="button" className="donation-manager-metric" onClick={() => change({ needsReview: 'true', status: '' })}><span><CircleHelp size={18} /> Needs Review</span><strong>{stats.openAttemptCount ?? '—'}</strong><small>Payment is processing or unconfirmed</small></button>
    </>}</section>
    <p className="donation-manager-scope">{filtered ? `Confirmed ${currency} totals for these filters.` : `Confirmed ${currency} totals across the platform.`} Campaign checkout tests appear as <strong>Sandbox test</strong> in the transaction list and are excluded from these totals.</p>
    <section className="donation-manager-panel" aria-label="Find Donations"><form ref={form} className="donation-manager-filters" onSubmit={event => {
      event.preventDefault(); const fields = new FormData(event.currentTarget); const from = String(fields.get('fromDate') || ''), to = String(fields.get('toDate') || '')
      if (from && to && from > to) { setError("The start date must be on or before the end date."); return }
      setError(''); change({ search: String(fields.get('search') || '').trim(), fromDate: from, toDate: to })
    }}><div className="donation-manager-search"><label htmlFor="donation-admin-search" className="sr-only">Search by code, donor, or purpose</label><Search size={18} aria-hidden="true" /><input key={params.get('search') || ''} id="donation-admin-search" type="search" name="search" maxLength={100} placeholder="Search code, name, email, or campaign…" defaultValue={params.get('search') || ''} /><button type="submit" className="button button-primary">Search</button></div>
      <details className="donation-manager-advanced" open={advanced || undefined}><summary><ListFilter size={16} aria-hidden="true" /> More filters</summary>
      <div className="donation-manager-filter-row"><label>Donation Type<select value={targetType} onChange={event => {
        const target = event.target.value
        change({ targetType: target, ...(target === 'GeneralCause' || target === 'GiveAid' ? { programmeId: '', ngoId: '' } : {}), ...(target === 'GiveAid' ? { causeId: '' } : {}) })
      }}><option value="">All</option><option value="GiveAid">Donate to Give-AID</option><option value="Programme">Donate to This Campaign</option><option value="GeneralCause">Cause Fund</option></select></label>
      <DonationLookup kind="causes" label="Cause" selectedId={params.get('causeId') || ''} disabled={targetType === 'GiveAid'} onChange={id => change({ causeId: id, programmeId: '' })} />
      <DonationLookup kind="ngos" label="Organizing NGO" selectedId={params.get('ngoId') || ''} disabled={targetType === 'GeneralCause' || targetType === 'GiveAid'} onChange={id => change({ ngoId: id, programmeId: '', ...(id ? { targetType: 'Programme' } : {}) })} />
      <label>Status<select value={params.get('status') || ''} onChange={event => change({ status: event.target.value, needsReview: '' })}><option value="">All Statuses</option>{Object.entries(donationStatuses).map(([key, label]) => <option key={key} value={key}>{label}</option>)}</select></label></div>
      <div><DonationLookup kind="programmes" label="Projects" selectedId={params.get('programmeId') || ''} disabled={targetType === 'GeneralCause' || targetType === 'GiveAid'} onChange={id => change({ programmeId: id, ...(id ? { targetType: 'Programme', causeId: '', ngoId: '' } : {}) })} /><label>Created From<input key={params.get('fromDate') || ''} type="date" name="fromDate" defaultValue={params.get('fromDate') || ''} /></label><label>Created Through<input key={params.get('toDate') || ''} type="date" name="toDate" defaultValue={params.get('toDate') || ''} /></label><span>Dates use Vietnam time. Select Search to apply them.</span></div></details>
      {filtered && <button className="donation-manager-clear" type="button" onClick={clear}>Clear Filters</button>}{error && <p role="alert" className="form-error">{error}</p>}
    </form><div className="donation-manager-quick" aria-label="Status Shortcuts">{[['', "All"], ['Paid', "Paid"], ['Pending', "Awaiting Payment"], ['review', "Needs Review"]].map(([key, label]) => <button type="button" key={key} aria-pressed={key === 'review' ? params.get('needsReview') === 'true' : !params.has('needsReview') && (params.get('status') || '') === key} onClick={() => change({ status: key === 'review' ? '' : key, needsReview: key === 'review' ? 'true' : '' })}>{label}</button>)}</div>
      <div className="donation-manager-tabs" role="tablist" aria-label="Donation View">{views.map(([key, label], index) => <button type="button" key={key} id={`donation-tab-${key}`} role="tab" aria-selected={view === key} tabIndex={view === key ? 0 : -1} aria-controls="donation-view" ref={node => { tabs.current[index] = node }} onClick={() => change({ view: key === 'donations' ? '' : key })} onKeyDown={event => {
        if (!['ArrowRight', 'ArrowLeft', 'Home', 'End'].includes(event.key)) return
        event.preventDefault(); const next = event.key === 'Home' ? 0 : event.key === 'End' ? views.length - 1 : (index + (event.key === 'ArrowRight' ? 1 : -1) + views.length) % views.length
        tabs.current[next]?.focus(); change({ view: views[next][0] === 'donations' ? '' : views[next][0] })
      }}>{label}</button>)}</div>
      <div role="tabpanel" id="donation-view" aria-labelledby={`donation-tab-${view}`} className="donation-manager-view">{view === 'donations' ? <><div className="donation-manager-results"><h3>Donation List</h3>{result.data && <span role="status">{result.data.totalCount} matching donations</span>}</div><DataState {...result} />{result.data && (result.data.items.length ? <div className="table-scroll donation-manager-table"><table className="data-table"><thead><tr><th>Donation</th><th>Purpose &amp; Cause</th><th>Organizing NGO</th><th>Donor</th><th>Amount</th><th>Status</th><th><span className="sr-only">Actions</span></th></tr></thead><tbody>{result.data.items.map(row => <DonationRow key={row.id} row={row} returnTo={'/admin/donations' + (params.size ? '?' + params : '')} />)}</tbody></table></div> : <div className="donation-manager-empty"><Search size={25} /><h3>No matching donations</h3><p>Try another search or clear a filter.</p><button type="button" className="button button-outline" onClick={clear}>Clear Filters</button></div>)}{result.data && <Pagination page={page} totalCount={result.data.totalCount} pageSize={12} onChange={value => change({ page: String(value) }, false)} />}</> : <Breakdown key={`${view}:${query}:${page}:${revision}`} view={view} query={query} page={page} onPage={value => change({ page: String(value) }, false)} onDrill={patch => change({ ...patch, view: '', status: 'Paid', needsReview: '' })} />}</div>
    </section>
  </div>
}

function DonationRow({ row, returnTo }: { row: Donation; returnTo: string }) {
  return <tr>
    <td><Link className="donation-code-link" to={`/admin/donations/${row.id}`} state={{ donationsReturnTo: returnTo }}>{row.donationCode}</Link><small className="table-subtitle">{dateTime(row.createdAtUtc)}</small></td>
    <td><span className="donation-target-kind" data-general={!row.programmeId}>{row.isCampaignSandboxTest ? "Sandbox test" : row.isGiveAidSupport ? "Donate to Give-AID" : row.programmeId ? "Projects" : "Cause Fund"}</span><strong className="donation-target-name">{row.targetName}</strong><small className="table-subtitle">{row.causeName || (!row.programmeId ? row.targetName : "Cause not provided")}</small></td>
    <td data-label="Organizing NGO">{row.isGiveAidSupport ? <span>{row.recipientName || 'Give-AID'}</span> : row.programmeId ? <span className="donation-ngo-name"><Building2 size={13} aria-hidden="true" />{row.ngoName || "Organization not provided"}</span> : <><span className="donation-unassigned">No NGO assigned</span><small className="table-subtitle">General Cause Fund</small></>}</td>
    <td data-label="Donor"><strong>{row.donorName}</strong><small className="table-subtitle">{row.donorEmail}</small><span className="donation-donor-kind">{row.userId === null ? "Guest" : "Member"}{row.isAnonymous ? " · Anonymous in public listings" : ''}</span></td>
    <td className="donation-manager-money" data-label="Amount">{money(row.amount, row.currency)}</td>
    <td data-label="Status"><StatusBadge status={row.status}>{donationStatuses[row.status]}</StatusBadge>{row.hasOpenAttempt && <span className="donation-needs-review">Payment Needs Review</span>}</td>
    <td><Link className="donation-detail-link" to={`/admin/donations/${row.id}`} state={{ donationsReturnTo: returnTo }}>View Details <ArrowUpRight size={14} aria-hidden="true" /></Link></td>
  </tr>
}

function Breakdown({ view, query, page, onPage, onDrill }: { view: Exclude<View, 'donations'>; query: string; page: number; onPage: (page: number) => void; onDrill: (patch: Record<string, string>) => void }) {
  const result = useResource<PageResult<DonationBreakdown>>(`/api/admin/donations/breakdown?groupBy=${view}&page=${page}&pageSize=12${query ? '&' + query : ''}`)
  function drill(row: DonationBreakdown) {
    if (row.isGiveAidSupport) { onDrill({targetType:'GiveAid',programmeId:'',ngoId:'',causeId:''}); return }
    if (view === 'Cause') onDrill({ causeId: String(row.causeId) })
    else if (view === 'Ngo') onDrill(row.ngoId ? { ngoId: String(row.ngoId), targetType: 'Programme' } : { ngoId: '', programmeId: '', targetType: 'GeneralCause' })
    else onDrill(row.programmeId ? { programmeId: String(row.programmeId), targetType: 'Programme' } : { causeId: String(row.causeId), programmeId: '', ngoId: '', targetType: 'GeneralCause' })
  }
  const currency = new URLSearchParams(query).get('currency') || 'USD'
  return <><div className="donation-manager-results"><h3>Summary {view === 'Cause' ? "by cause" : view === 'Programme' ? "by campaign or fund" : 'by organization'}</h3><span>Confirmed Payments</span></div><DataState {...result} />{result.data && <>{!result.data.items.length ? <p className="data-message">No confirmed payments match the filters.</p> : <div className="table-scroll donation-breakdown-table"><table className="data-table"><thead><tr><th>{view === 'Cause' ? "Cause" : view === 'Ngo' ? "Organization or Unassigned Fund" : "Campaign or Cause Fund"}</th><th>For a Campaign</th><th>Cause Fund</th><th>Confirmed Total</th><th>Donation Count</th><th><span className="sr-only">Actions</span></th></tr></thead><tbody>{result.data.items.map(row => <tr key={`${row.programmeId}:${row.causeId}:${row.ngoId}`}><td><strong>{row.name}</strong>{view === 'Programme' && <small className="table-subtitle">{row.programmeId ? `${row.causeName} · ${row.ngoName}` : "Cause Fund · No Assigned Organization"}</small>}</td><td className="donation-manager-money">{money(row.programmePaidAmount,currency)}</td><td className="donation-manager-money">{money(row.generalCausePaidAmount,currency)}</td><td className="donation-manager-money"><strong>{money(row.paidAmount,currency)}</strong></td><td>{row.paidCount}</td><td><button type="button" className="donation-detail-link" onClick={() => drill(row)}>View Donations <ArrowUpRight size={14} aria-hidden="true" /></button></td></tr>)}</tbody></table></div>}<Pagination page={page} totalCount={result.data.totalCount} pageSize={12} onChange={onPage} /><p className="donation-breakdown-note">{view === 'Ngo' ? "Cause funds without an assigned organization appear separately." : "Totals combine campaign donations and direct contributions to cause funds."}</p></>}</>
}
