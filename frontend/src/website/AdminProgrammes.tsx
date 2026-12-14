import { useUnsavedForm } from '../components/useUnsavedForm'
import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { ArrowUpRight, ChevronDown, Plus, Search } from 'lucide-react'
import { request } from '../api/request'
import { useResource } from '../api/useResource'
import { DataState, Pagination } from '../components/DataStates'
import { StatusBadge } from '../components/StatusBadge'
import type { PageResult } from '../shared/accounts'
import type { Programme, ProgrammeUpdate } from '../shared/website'
import { dateTime, money, programmeStatus, programmeStatuses } from '../shared/website'
import { ProgrammeEditorForm } from './ProgrammeEditorForm'

export function AdminProgrammeList() {
  const [params, setParams] = useSearchParams()
  const search = (params.get('search') || '').trim().slice(0, 100)
  const requestedStatus = params.get('status') || ''
  const status = Object.hasOwn(programmeStatuses, requestedStatus) ? requestedStatus : ''
  const requestedPage = Number(params.get('page') || 1)
  const page = Number.isInteger(requestedPage) && requestedPage > 0 && requestedPage <= 1000000 ? requestedPage : 1
  const sorts = { newest: 'Recently added', soonest: 'Activity date', 'ending-soon': 'Fundraising closing date', 'most-funded': 'Most raised' }
  const requestedSort = params.get('sort') || ''
  const sort = Object.hasOwn(sorts, requestedSort) ? requestedSort : 'newest'
  const query = new URLSearchParams({ page: String(page), pageSize: '12', sort })
  if (search) query.set('search', search)
  if (status) query.set('status', status)
  const filtered = Boolean(search || status || sort !== 'newest')
  const returnState = { campaignListSearch: params.size ? '?' + params.toString() : '' }
  const [expanded, setExpanded] = useState<number | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const result = useResource<PageResult<Programme>>(`/api/admin/programmes?${query}`, { keepPreviousData: true })

  function apply(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = new FormData(event.currentTarget)
    const next = new URLSearchParams()
    const keyword = String(fields.get('search') || '').trim()
    const nextStatus = String(fields.get('status') || '')
    const nextSort = String(fields.get('sort') || '')
    if (keyword) next.set('search', keyword)
    if (nextStatus) next.set('status', nextStatus)
    if (nextSort !== 'newest') next.set('sort', nextSort)
    setExpanded(null)
    setParams(next)
  }

  function reset() {
    setExpanded(null)
    setParams({})
  }

  async function cancel(row: Programme) {
    if (!window.confirm(`Hide campaign “${row.title}”? This cancels the campaign and stops donations. Transaction history stays available.`)) return
    setBusy(true); setError('')
    try {
      await request(`/api/admin/programmes/${row.id}`, { method: 'DELETE', body: JSON.stringify({ rowVersion: row.rowVersion }) })
      setExpanded(null)
      result.retry()
    }
    catch (failure) { setError((failure as Error).message) } finally { setBusy(false) }
  }

  return <section className="admin-campaigns">
    <div className="admin-list-heading">
      <div><h2>Campaign directory</h2><p>Manage campaign details, published updates and fundraising.</p></div>
      <Link className="button button-primary" to="/admin/programmes/new" state={returnState}><Plus size={17} aria-hidden="true" /> New campaign</Link>
    </div>
    <form className="search-form admin-record-filter" key={`${search}:${status}:${sort}`} onSubmit={apply}>
      <label className="admin-record-query">Find a campaign<input name="search" type="search" maxLength={100} defaultValue={search} placeholder="Enter a campaign name…" /></label>
      <label>Status<select name="status" defaultValue={status}><option value="">All statuses</option>
        {Object.entries(programmeStatuses).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
      </select></label>
      <label>Sort by<select name="sort" defaultValue={sort}>
        {Object.entries(sorts).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
      </select></label>
      <div className="admin-list-controls">
        <button className="button button-primary" type="submit"><Search size={16} aria-hidden="true" /> Apply</button>
        {(filtered || page > 1) && <button className="button button-outline" type="button" onClick={reset}>{filtered ? 'Clear filters' : 'Return to first page'}</button>}
      </div>
    </form>
    {error && <p role="alert" className="form-error">{error} <button type="button" onClick={result.retry}>Reload list</button></p>}
    <DataState {...result} loading={result.loading && !result.data} />
    {result.data && <section className="admin-record-results" aria-label="Campaign results" aria-busy={result.loading}>
      <header className="admin-results-heading">
        <h3>Campaigns</h3><span role="status">{result.data.totalCount} {result.data.totalCount === 1 ? 'campaign' : 'campaigns'}</span>
      </header>
      {result.data.items.length ? <ul className="admin-record-list">
        {result.data.items.map(row => {
          const project = `/admin/programmes/${row.id}`
          const open = expanded === row.id
          const donationCount = row.successfulDonationCount ?? 0
          return <li key={row.id}>
            <div className="admin-campaign-row">
              <div className="admin-campaign-name">
                <Link to={project} state={returnState}>{row.title}</Link>
                <small>{[row.ngoName, row.causeName].filter(Boolean).join(' · ')}</small>
              </div>
              <div><StatusBadge status={row.status}>{programmeStatus(row.status)}</StatusBadge></div>
              <div className="admin-campaign-amount">
                <strong>{money(row.raisedAmount, row.currency)}</strong><small>{donationCount} confirmed {donationCount === 1 ? 'donation' : 'donations'}</small>
              </div>
              <div className="admin-row-buttons">
                <Link className="button button-outline" to={project + '/edit'} state={returnState} aria-label={`Edit ${row.title}`}>Edit</Link>
                <button className="button button-outline" type="button" aria-label={`More actions for ${row.title}`}
                  aria-expanded={open} aria-controls={open ? `campaign-actions-${row.id}` : undefined}
                  onClick={() => setExpanded(open ? null : row.id)}>More <ChevronDown size={14} aria-hidden="true" /></button>
              </div>
            </div>
            {open && <div className="admin-campaign-extra" id={`campaign-actions-${row.id}`}>
              <Link to={project + '/updates'} state={returnState}>Updates <ArrowUpRight size={14} aria-hidden="true" /></Link>
              <Link to={`/admin/donations?programmeId=${row.id}&currency=${encodeURIComponent(row.currency)}`}>Donations <ArrowUpRight size={14} aria-hidden="true" /></Link>
              <Link to={`/admin/registrations?programmeId=${row.id}`}>Registrations <ArrowUpRight size={14} aria-hidden="true" /></Link>
              {row.status !== 'Cancelled' && <button type="button" disabled={busy || result.loading} onClick={() => void cancel(row)}>Hide campaign</button>}
            </div>}
          </li>
        })}
      </ul> : <div className="admin-empty-results">
        <Search size={23} aria-hidden="true" /><p>No campaigns match these filters.</p>
        {filtered && <button className="button button-outline" type="button" onClick={reset}>Clear filters</button>}
      </div>}
      {result.data.totalCount > 12 && <Pagination page={page} totalCount={result.data.totalCount} pageSize={12} onChange={value => {
        setExpanded(null)
        const next = new URLSearchParams(params)
        if (value === 1) next.delete('page')
        else next.set('page', String(value))
        setParams(next)
      }} />}
    </section>}
  </section>
}

export function AdminProgrammeEditor() {
  const { programmeId } = useParams()
  return programmeId ? <ExistingProgramme id={programmeId} /> : <ProgrammeEditorForm />
}
function ExistingProgramme({ id }: { id: string }) {
  const result = useResource<Programme>(`/api/admin/programmes/${encodeURIComponent(id)}`)
  return <><DataState {...result} />{result.data && <ProgrammeEditorForm key={id + result.data.rowVersion} row={result.data} reload={result.retry} />}</>
}

export function AdminUpdatesList() {
  const { programmeId } = useParams()
  const location = useLocation()
  const [page, setPage] = useState(1)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const root = `/admin/programmes/${programmeId}/updates`
  const result = useResource<PageResult<ProgrammeUpdate>>(`/api${root}?page=${page}&pageSize=12`)
  async function hide(row: ProgrammeUpdate) {
    if (!window.confirm(`Hide update “${row.title}” from the public site? It will remain available as a draft.`)) return
    setError(''); setBusy(true)
    try { await request(`/api${root}/${row.id}`, { method: 'DELETE', body: JSON.stringify({ rowVersion: row.rowVersion }) }); result.retry() }
    catch (failure) { setError((failure as Error).message) } finally { setBusy(false) }
  }
  return <><Link className="text-link" to={{ pathname: '/admin/programmes', search: location.state?.campaignListSearch }}>← Campaigns</Link><div className="directory-heading"><h2>Progress Updates</h2><Link className="button button-primary" to={`${root}/new`}>Create Update</Link></div>{error && <p role="alert" className="form-error">{error}<button onClick={result.retry}>Reload List</button></p>}<DataState {...result} />{result.data && <>{!result.data.items.length && <p className="data-message">No updates yet.</p>}<div className="table-scroll"><table className="data-table"><thead><tr><th>Title</th><th>Type / Publication</th><th>Actions</th></tr></thead><tbody>{result.data.items.map(row => <tr key={row.id}><td>{row.title}</td><td>{row.updateType === 'Result' ? "Results" : "Progress"}<small className="table-subtitle">{row.isPublished ? dateTime(row.publishedAtUtc) : "Draft"}</small></td><td className="row-actions"><Link to={`${root}/${row.id}/edit`}>View / Edit</Link>{row.isPublished && <button disabled={busy} onClick={() => hide(row)}>Hide Update</button>}</td></tr>)}</tbody></table></div><Pagination page={page} totalCount={result.data.totalCount} pageSize={12} onChange={setPage} /></>}</>
}
export function AdminUpdateEditor() {
  const { programmeId, updateId } = useParams()
  return updateId ? <ExistingUpdate programmeId={programmeId!} updateId={updateId} /> : <UpdateForm programmeId={programmeId!} />
}
function ExistingUpdate({ programmeId, updateId }: { programmeId: string; updateId: string }) {
  const result = useResource<ProgrammeUpdate>(`/api/admin/programmes/${programmeId}/updates/${updateId}`)
  return <><DataState {...result} />{result.data && <UpdateForm programmeId={programmeId} row={result.data} reload={result.retry} />}</>
}
function UpdateForm({ programmeId, row, reload }: { programmeId: string; row?: ProgrammeUpdate; reload?: () => void }) {
  const unsaved = useUnsavedForm()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const navigate = useNavigate()
  const root = `/admin/programmes/${programmeId}/updates`
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); setError('')
    const form = new FormData(event.currentTarget)
    const payload = { ...Object.fromEntries(form.entries()), isPublished: form.has('isPublished'), ...(row ? { rowVersion: row.rowVersion } : {}) }
    if (!String(form.get('title') || '').trim() || !String(form.get('content') || '').trim()) { setError("Enter a title and body."); return }
    setBusy(true)
    try { await request(`/api${root}${row ? `/${row.id}` : ''}`, { method: row ? 'PUT' : 'POST', body: JSON.stringify(payload) }); unsaved.markSaved(); navigate(root) }
    catch (failure) { setError((failure as Error).message) } finally { setBusy(false) }
  }
  return <><h2>{row ? "Edit Update" : "Create Update"}</h2><form ref={unsaved.ref} onChange={unsaved.onChange} className="editor-form" onSubmit={submit}><label>Title · Public · English *<input name="title" required maxLength={200} defaultValue={row?.title} /></label><label>Body · Public · English *<textarea name="content" required maxLength={30000} rows={10} defaultValue={row?.content} /></label><label>Update Type<select name="updateType" defaultValue={row?.updateType || 'Progress'}><option value="Progress">Progress</option><option value="Result">Results</option></select></label><label className="checkbox-label"><input type="checkbox" name="isPublished" defaultChecked={row?.isPublished} /> Publish Now</label>{error && <div role="alert" className="form-error">{error}{reload && <button type="button" onClick={reload}>Reload Data</button>}</div>}<div className="form-actions"><button className="button button-primary" disabled={busy}>{busy ? "Saving…" : "Save Update"}</button><Link className="button button-quiet" to={root}>Go Back</Link></div></form></>
}
