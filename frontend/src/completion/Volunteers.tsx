import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { ArrowUpRight, Briefcase, Calendar, ClipboardList, Clock, ExternalLink, History, Mail, MapPin, Pencil, Phone, Plus, RefreshCw, RotateCcw, Search, Send, User, Users, Video, X } from 'lucide-react'
import { initials } from '../workspace/types'
import { useResource } from '../api/useResource'
import { request } from '../api/request'
import { useSession } from '../auth/session'
import { DataState, Pagination } from '../components/DataStates'
import { StatusBadge } from '../components/StatusBadge'
import { DonationLookup } from '../donations/DonationLookup'
import type { PageResult } from '../shared/accounts'
import { FieldError, FileButton, FormError, PdfViewer } from './shared'
import { englishApplicationLabels as labels, vietnamTime } from './values'
import { PostArticle } from './Posts'
import type { Post } from './Posts'
import './completion.css'

interface Opportunity { id: number; title: string; description: string; requirements: string; location: string; timeCommitment: string; deadlineUtc: string; programmeId: number | null; status: string; canApply: boolean; rowVersion: string | null }
interface Interview { id: number; startsAtUtc: string; mode: string; location: string; contact: string; instructions: string; revision: number; emailStatus: string; emailError: string | null; rowVersion: string; durationMinutes?: number; isCancelled?: boolean }
interface Application { id: number; opportunityId: number; position: string; fullName: string; email: string; phone: string; motivation: string; status: string; internalNotes: string | null; rowVersion: string; interview: Interview | null }
const emailStatuses: Record<string, string> = { Pending: 'Pending', Sending: 'Pending', Failed: 'Failed', Sent: 'Accepted by Gmail', NeedsReview: 'Needs Review' }
const toVietnamInput = (date?: string) => date ? new Date(Date.parse(date) + 7 * 3600000).toISOString().slice(0, 16) : ''

export function OpportunitiesPage({ admin = false }: { admin?: boolean }) {
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page') || 1))
  const currentSearch = params.get('search') || ''
  const currentStatus = params.get('status') || ''
  const hasFilters = Boolean(currentSearch || currentStatus)
  const args = new URLSearchParams(params)
  args.set('page', String(page)); args.set('pageSize', '12')
  const result = useResource<PageResult<Opportunity>>('/api/' + (admin ? 'admin/volunteers/opportunities' : 'volunteer-opportunities') + '?' + args)

  function updateFilter(patch: Record<string, string>) {
    const next = new URLSearchParams(params)
    next.delete('page')
    for (const [key, value] of Object.entries(patch)) {
      if (value) next.set(key, value)
      else next.delete(key)
    }
    setParams(next)
  }

  function clearFilters() {
    setParams(new URLSearchParams())
  }

  if (admin) {
    const statusPills = [
      { key: '', label: 'All openings', tone: 'all' },
      { key: 'Published', label: 'Published', tone: 'published' },
      { key: 'Draft', label: 'Draft', tone: 'draft' },
      { key: 'Closed', label: 'Closed', tone: 'closed' },
    ] as const

    return (
      <section className="admin-openings">
        <div className="admin-list-heading">
          <div>
            <h2>Volunteer openings</h2>
            <p>Publish volunteer positions, monitor application deadlines, and jump directly into applicant reviews.</p>
          </div>
          <Link className="button button-primary" to="/admin/posts/new?kind=VolunteerOpening">
            <Plus size={15} aria-hidden="true" /> Create Volunteer Opening
          </Link>
        </div>

        <div className="app-stage-bar" role="group" aria-label="Filter openings by status">
          {statusPills.map(pill => (
            <button
              key={pill.label}
              type="button"
              className={`app-stage-pill${currentStatus === pill.key ? ' is-active' : ''}`}
              aria-pressed={currentStatus === pill.key}
              onClick={() => updateFilter({ status: pill.key })}
            >
              <span className={`vol-status-dot vol-status-dot--${pill.tone}`} aria-hidden="true" />
              {pill.label}
            </button>
          ))}
        </div>

        <form
          key={`${currentSearch}:${currentStatus}`}
          className="search-form vol-filter-form"
          onSubmit={event => {
            event.preventDefault()
            const fields = new FormData(event.currentTarget)
            updateFilter({
              search: String(fields.get('search') || '').trim(),
              status: String(fields.get('status') || ''),
            })
          }}
        >
          <label className="admin-record-query">
            Search positions
            <span className="app-search-wrap">
              <Search size={15} aria-hidden="true" />
              <input name="search" type="search" maxLength={100} placeholder="Search by title or location…" defaultValue={currentSearch} />
            </span>
          </label>
          <label>
            Status
            <select name="status" defaultValue={currentStatus} onChange={event => updateFilter({ status: event.target.value })}>
              <option value="">All statuses</option>
              <option value="Draft">Draft</option>
              <option value="Published">Published</option>
              <option value="Closed">Closed</option>
            </select>
          </label>
          <div className="admin-list-controls">
            <button type="submit" className="button button-primary">Search</button>
            {hasFilters && (
              <button type="button" className="button button-outline" onClick={clearFilters}>
                <RotateCcw size={14} aria-hidden="true" /> Clear filters
              </button>
            )}
          </div>
        </form>

        <DataState {...result} english />

        {result.data && (
          <div className="app-results-bar">
            <p className="admin-application-count" role="status">
              {result.data.totalCount} {result.data.totalCount === 1 ? 'opening' : 'openings'}
              {result.data.items.length > 0 && ` · Showing ${(page - 1) * result.data.pageSize + 1}–${(page - 1) * result.data.pageSize + result.data.items.length}`}
            </p>
          </div>
        )}

        {result.data && !result.data.items.length && (
          <div className="admin-empty-results">
            <Briefcase size={24} aria-hidden="true" />
            <p>No volunteer opportunities match your search.</p>
            {hasFilters && (
              <button type="button" className="button button-outline" onClick={clearFilters}>
                <RotateCcw size={14} aria-hidden="true" /> Clear filters
              </button>
            )}
          </div>
        )}

        {result.data && result.data.items.length > 0 && (
          <div className="vol-opening-list">
            {result.data.items.map(row => (
              <article key={row.id} className={`vol-opening-row vol-opening-row--${row.status.toLowerCase()}`}>
                <div className="vol-row-main">
                  <span className="vol-row-icon" aria-hidden="true">
                    <Briefcase size={17} />
                  </span>
                  <div className="vol-row-info">
                    <h3>{row.title}</h3>
                    <div className="vol-row-meta">
                      <span className="app-meta-chip">
                        <MapPin size={12} aria-hidden="true" /> {row.location}
                      </span>
                      <span className="app-meta-chip">
                        <Clock size={12} aria-hidden="true" /> {row.timeCommitment}
                      </span>
                      <span className="app-meta-chip">
                        <Calendar size={12} aria-hidden="true" /> Apply by {vietnamTime(row.deadlineUtc)}
                      </span>
                    </div>
                  </div>
                </div>

                <div className="vol-row-status">
                  <StatusBadge status={row.status}>{row.status}</StatusBadge>
                </div>

                <div className="vol-row-actions">
                  <Link className="button button-outline app-open-btn" to={'/admin/applications?opportunityId=' + row.id}>
                    <Users size={14} aria-hidden="true" /> Review Applications
                  </Link>
                  <Link className="button button-outline" to={'/admin/volunteers/' + row.id + '/edit'}>
                    <Pencil size={14} aria-hidden="true" /> Manage Opening
                  </Link>
                  {row.status === 'Published' ? (
                    <Link className="vol-public-link" to={'/volunteers/' + row.id} title="View public opening page" aria-label={`View public page for ${row.title}`}>
                      <ExternalLink size={15} aria-hidden="true" />
                    </Link>
                  ) : (
                    <span className="vol-public-spacer" aria-hidden="true" />
                  )}
                </div>
              </article>
            ))}
          </div>
        )}

        {result.data && result.data.totalCount > result.data.pageSize && (
          <Pagination
            page={page}
            pageSize={result.data.pageSize}
            totalCount={result.data.totalCount}
            english
            onChange={next => setParams(previous => { const copy = new URLSearchParams(previous); copy.set('page', String(next)); return copy })}
          />
        )}
      </section>
    )
  }

  return <section className="page-width content-page">
    <div className="directory-heading"><h1>Volunteer Opportunities</h1></div>
    <form className="search-form" onSubmit={event => {
      event.preventDefault()
      const fields = new FormData(event.currentTarget)
      setParams({ search: String(fields.get('search') || '') })
    }}><label>Search positions<input name="search" maxLength={100} defaultValue={currentSearch} /></label>
      <button className="button">Search</button></form>
    <DataState {...result} english />
    <div className="completion-grid">{result.data?.items.map(row => <article className="completion-panel" key={row.id}>
      <p className="eyebrow">{row.canApply ? 'Applications Open' : 'Applications Closed'}</p>
      <h2>{row.title}</h2><p>{row.location} · {row.timeCommitment}</p><p>Apply by {vietnamTime(row.deadlineUtc)}</p>
      <Link className="button" to={'/volunteers/' + row.id}>View Opening</Link>
    </article>)}</div>
    {result.data && !result.data.items.length && <p>No volunteer opportunities match your search.</p>}
    {result.data && result.data.totalCount > result.data.pageSize && <Pagination page={page} pageSize={result.data.pageSize} totalCount={result.data.totalCount} english
      onChange={next => setParams(previous => { const copy = new URLSearchParams(previous); copy.set('page', String(next)); return copy })} />}
  </section>
}

export function OpportunityDetail() {
  const { id = '' } = useParams()
  const result = useResource<Opportunity>('/api/volunteer-opportunities/' + id)
  const editorial = useResource<Post>('/api/posts/opening/' + id)
  const session = useSession()
  const [error, setError] = useState<unknown>()
  const [busy, setBusy] = useState(false)
  const navigate = useNavigate()

  async function apply(e: FormEvent<HTMLFormElement>) {
    e.preventDefault(); setError(null)
    const form = new FormData(e.currentTarget)
    const field = e.currentTarget.elements.namedItem('cv') as HTMLInputElement | null
    const file = field?.files?.[0]
    if (!(file instanceof File) || file.type !== 'application/pdf' || file.size === 0 || file.size > 5 * 1024 * 1024) { setError(new Error('Upload a PDF CV up to 5 MB.')); return }
    form.set('cv', file)
    setBusy(true)
    try { const a = await request<Application>('/api/volunteer-opportunities/' + id + '/applications', { method: 'POST', body: form }); navigate('/user/applications/' + a.id, { state: { submitted: true } }) }
    catch (failure) { setError(failure) }
    finally { setBusy(false) }
  }
  const row = result.data
  return <section className="page-width content-page"><div className="post-detail-shell"><Link className="post-back-pill" to="/volunteers">← Volunteer Opportunities</Link><DataState {...result} english />
    {row && <>
      {editorial.data?.content ? <PostArticle post={editorial.data} content={editorial.data.content} publishedAtUtc={editorial.data.publishedAtUtc} /> : <OpportunityPreview opportunity={row} />}
      {row.canApply ? session ? <form className="completion-panel editor-form" onSubmit={apply}>
        <h2>Apply Now</h2>
        <label>Full name<input name="fullName" required maxLength={150} defaultValue={session.user.fullName} /><FieldError error={error} name="FullName" /></label>
        <label>Contact email<input name="email" required type="email" maxLength={254} defaultValue={session.user.email} /><FieldError error={error} name="Email" /></label>
        <label>Phone<input name="phone" required maxLength={25} autoComplete="tel" /><FieldError error={error} name="Phone" /></label>
        <label>Why would you like to volunteer?<textarea name="motivation" required maxLength={4000} /><FieldError error={error} name="Motivation" /></label>
        <label>CV · PDF · up to 5 MB<input name="cv" type="file" accept="application/pdf,.pdf" required /><FieldError error={error} name="Cv" /></label>
        <p>You and authorized project recruiters can view your CV.</p>
        <FormError error={error} />
        <button className="button button-primary" disabled={busy}>{busy ? 'Submitting…' : 'Submit Application'}</button>
      </form> : <div className="post-detail-actions"><Link className="button button-primary" to="/login" state={{ from: '/volunteers/' + id }}>Sign In to Apply</Link></div>
        : <p className="data-message">Applications Closed</p>}
    </>}
  </div></section>
}

function OpportunityPreview({ opportunity: row }: { opportunity: Opportunity }) {
  return <article className="completion-panel" lang="en-US">
    <h1>{row.title}</h1><p className="detail-description">{row.description}</p><h2>Requirements</h2>
    <p className="detail-description">{row.requirements}</p>
    <dl className="completion-facts"><div><dt>Location or format</dt><dd>{row.location}</dd></div>
      <div><dt>Time commitment</dt><dd>{row.timeCommitment}</dd></div><div><dt>Application deadline</dt><dd>{vietnamTime(row.deadlineUtc)}</dd></div>
    </dl>
  </article>
}

export function AdminOpportunityEditor() {
  const { id } = useParams()
  return id ? <ExistingOpportunity id={id} /> : <Link className="button button-primary" to="/admin/posts/new?kind=VolunteerOpening">Create Volunteer Opening</Link>
}

function ExistingOpportunity({ id }: { id: string }) {
  const result = useResource<Opportunity>('/api/admin/volunteers/opportunities/' + id)
  const editorial = useResource<Post>('/api/posts/opening/' + id)
  return <><DataState {...result} english />
    {editorial.data?.content ? <Link to={'/admin/posts/' + editorial.data.id + '/edit'}>Edit in Posts</Link> : result.data && <LegacyOpportunityForm key={id} row={result.data} />}
  </>
}

function LegacyOpportunityForm({ row }: { row: Opportunity }) {
  const [project, setProject] = useState(String(row.programmeId || ''))
  const [error, setError] = useState<unknown>()
  const [notice, setNotice] = useState('')
  const [version, setVersion] = useState(row.rowVersion)
  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); setError(null)
    const entries = Object.fromEntries(new FormData(event.currentTarget))
    try {
      const saved = await request<Opportunity>('/api/admin/volunteers/opportunities/' + row.id, { method: 'PUT', body: JSON.stringify({
        ...entries, deadlineUtc: new Date(String(entries.deadline) + '+07:00').toISOString(), programmeId: project ? Number(project) : null, rowVersion: version,
      }) })
      setVersion(saved.rowVersion); setNotice('Opening saved.')
    } catch (failure) { setError(failure) }
  }
  return <form className="editor-form completion-panel" onSubmit={save}>
    <h2>Edit Volunteer Opening</h2>
    <DonationLookup kind="programmes" label="Project" selectedId={project} onChange={setProject} />
    <label>Position<input name="title" defaultValue={row.title} required maxLength={200} /></label>
    <label>Description<textarea name="description" defaultValue={row.description} required maxLength={10000} /></label>
    <label>Requirements<textarea name="requirements" defaultValue={row.requirements} required maxLength={5000} /></label>
    <label>Location<input name="location" defaultValue={row.location} required maxLength={300} /></label>
    <label>Time commitment<input name="timeCommitment" defaultValue={row.timeCommitment} required maxLength={300} /></label>
    <label>Application deadline (Vietnam time)<input name="deadline" type="datetime-local" defaultValue={toVietnamInput(row.deadlineUtc)} required /></label>
    <label>Status<select name="status" defaultValue={row.status}><option>Draft</option><option>Published</option><option>Closed</option></select></label>
    <button className="button button-primary">Save Opening</button>
    {notice && <p role="status">{notice}</p>}<FormError error={error} />
  </form>
}

export function ApplicationsPage({ admin = false, project }: { admin?: boolean; project?: number }) {
  const [params, setParams] = useSearchParams()
  const location = useLocation()
  const requestedPage = Number(params.get('page') || 1)
  const page = Number.isInteger(requestedPage) && requestedPage > 0 && requestedPage <= 1000000 ? requestedPage : 1
  const query = new URLSearchParams(params)
  query.set('page', String(page)); query.set('pageSize', '12')
  if (project) query.set('programmeId', String(project))
  const base = admin ? '/admin/applications' : '/user/applications'
  const result = useResource<PageResult<Application>>('/api/' + (admin ? 'admin/volunteers/applications' : 'applications') + '?' + query)
  const fields = admin ? ['search', 'status', 'opportunityId', 'emailStatus'] : ['status']
  const currentStatus = params.get('status') || ''
  const currentEmailStatus = params.get('emailStatus') || ''
  const hasFilters = [...fields, 'programmeId'].some(key => Boolean(params.get(key)))
  const filtersKey = [...fields, 'programmeId'].map(key => params.get(key) || '').join(':')

  function update(key: string, value: string) {
    const next = new URLSearchParams(params); next.delete('page')
    if (key === 'programmeId') next.delete('opportunityId')
    if (value) next.set(key, value); else next.delete(key)
    setParams(next, { state: location.state })
  }
  function clearFilters() {
    const next = new URLSearchParams(params)
    for (const key of [...fields, 'programmeId', 'page']) next.delete(key)
    setParams(next, { state: location.state })
  }
  return <section className={admin ? 'admin-applications' : undefined}>
    {admin ? <div className="admin-list-heading">
      <div><h2>Review applications</h2><p>Find applicants, review CVs and check interview email status.</p></div>
      {!project && <Link className="button button-primary" to="/admin/posts/new?kind=VolunteerOpening"><Plus size={15} aria-hidden="true" /> New volunteer opening</Link>}
    </div> : <h2>My Applications</h2>}

    {admin && (
      <div className="app-stage-bar" role="group" aria-label="Filter by application stage">
        <button
          type="button"
          className={`app-stage-pill${currentStatus === '' ? ' is-active' : ''}`}
          aria-pressed={currentStatus === ''}
          onClick={() => update('status', '')}
        >
          <span className="app-stage-dot app-stage-dot--all" aria-hidden="true" />
          All stages
        </button>
        {Object.entries(labels).map(([key, title]) => (
          <button
            key={key}
            type="button"
            className={`app-stage-pill${currentStatus === key ? ' is-active' : ''}`}
            aria-pressed={currentStatus === key}
            onClick={() => update('status', key)}
          >
            <span className={`app-stage-dot app-stage-dot--${key.toLowerCase()}`} aria-hidden="true" />
            {title}
          </button>
        ))}
        <button
          type="button"
          className={`app-stage-pill app-stage-pill--alert${currentEmailStatus === 'NeedsAction' ? ' is-active' : ''}`}
          aria-pressed={currentEmailStatus === 'NeedsAction'}
          onClick={() => update('emailStatus', currentEmailStatus === 'NeedsAction' ? '' : 'NeedsAction')}
        >
          <Mail size={13} aria-hidden="true" />
          Email needs attention
        </button>
      </div>
    )}

    <form className={admin ? 'search-form admin-application-filter' : 'search-form'} key={filtersKey} onSubmit={event => {
      event.preventDefault(); const data = new FormData(event.currentTarget)
      const next = new URLSearchParams(params); next.delete('page')
      for (const key of fields) {
        const value = String(data.get(key) || '').trim()
        if (value) next.set(key, value); else next.delete(key)
      }
      setParams(next, { state: location.state })
    }}>
      {admin && <>
        <label className="admin-record-query">
          Search applicants
          <span className="app-search-wrap">
            <Search size={15} aria-hidden="true" />
            <input name="search" type="search" placeholder="Name or email…" defaultValue={params.get('search') || ''} maxLength={100} />
          </span>
        </label>
        {!project && <DonationLookup kind="programmes" label="Campaign" selectedId={params.get('programmeId') || ''} onChange={id => update('programmeId', id)} />}
        <OpeningFilter project={project || Number(params.get('programmeId'))} selected={params.get('opportunityId') || ''} onChange={value => update('opportunityId', value)} />
        <label>Email status<select name="emailStatus" defaultValue={currentEmailStatus} onChange={event => update('emailStatus', event.target.value)}><option value="">Any status</option><option value="NeedsAction">Needs attention</option></select></label>
      </>}
      <label>Status<select name="status" defaultValue={currentStatus} onChange={admin ? event => update('status', event.target.value) : undefined}><option value="">All statuses</option>{Object.entries(labels).map(([key, title]) => <option value={key} key={key}>{title}</option>)}</select></label>
      <div className="admin-list-controls">
        <button type="submit" className={admin ? 'button button-primary' : 'button'}>Filter Applications</button>
        {admin && hasFilters && <button type="button" className="button button-outline" onClick={clearFilters}><RotateCcw size={14} aria-hidden="true" /> Clear filters</button>}
      </div>
    </form>

    <DataState {...result} english />

    {admin && result.data && (
      <div className="app-results-bar">
        <p className="admin-application-count" role="status">
          {result.data.totalCount} {result.data.totalCount === 1 ? 'application' : 'applications'}
          {result.data.items.length > 0 && ` · Showing ${(page - 1) * result.data.pageSize + 1}–${(page - 1) * result.data.pageSize + result.data.items.length}`}
        </p>
      </div>
    )}

    {result.data && !result.data.items.length && (admin ? (
      <div className="admin-empty-results">
        <ClipboardList size={24} aria-hidden="true" />
        <p>No applications match this view.</p>
        {hasFilters && <button type="button" className="button button-outline" onClick={clearFilters}><RotateCcw size={14} aria-hidden="true" /> Clear filters</button>}
      </div>
    ) : <p>No applications match this view.</p>)}

    {admin ? (
      result.data && result.data.items.length > 0 && (
        <div className="app-review-list">
          {result.data.items.map(row => {
            const emailTone = row.interview?.emailStatus === 'Sent' ? 'sent' : row.interview?.emailStatus === 'Failed' || row.interview?.emailStatus === 'NeedsReview' ? 'alert' : 'pending'
            return (
              <article key={row.id} className={`app-review-row app-review-row--${row.status.toLowerCase()}`}>
                <div className="app-row-identity">
                  <span className="app-row-avatar" aria-hidden="true">{initials(row.fullName)}</span>
                  <div className="app-row-person">
                    <h3>{row.fullName}</h3>
                    <p><Mail size={12} aria-hidden="true" /><span>{row.email}</span></p>
                  </div>
                </div>

                <div className="app-row-role">
                  <p className="app-row-position"><Briefcase size={13} aria-hidden="true" /><span>{row.position}</span></p>
                  <div className="app-row-meta">
                    {row.interview ? (
                      <>
                        <span className="app-meta-chip">
                          <Calendar size={12} aria-hidden="true" />
                          {row.interview.isCancelled ? 'Interview canceled' : vietnamTime(row.interview.startsAtUtc)}
                        </span>
                        <span className={`app-meta-chip app-meta-chip--${emailTone}`}>
                          <Mail size={12} aria-hidden="true" />
                          Interview email · {emailStatuses[row.interview.emailStatus] || row.interview.emailStatus}
                        </span>
                      </>
                    ) : (
                      <span className="app-meta-muted">No interview scheduled yet</span>
                    )}
                  </div>
                </div>

                <div className="app-row-status">
                  <StatusBadge status={row.status}>{labels[row.status] || row.status}</StatusBadge>
                </div>

                <div className="app-row-action">
                  <Link
                    className="button button-outline app-open-btn"
                    to={base + '/' + row.id}
                    state={{ applicationsReturnTo: location.pathname + location.search, applicationsReturnState: location.state }}
                  >
                    Open Application &amp; CV <ArrowUpRight size={15} aria-hidden="true" />
                  </Link>
                </div>
              </article>
            )
          })}
        </div>
      )
    ) : (
      <div className="completion-grid">{result.data?.items.map(row => <article key={row.id} className="completion-panel">
        <h3>{row.position}</h3><span className="status-badge">{labels[row.status]}</span>
        {row.interview && <p>{row.interview.isCancelled ? 'Interview canceled' : vietnamTime(row.interview.startsAtUtc)}</p>}
        <Link className="text-link" to={base + '/' + row.id}>
          View Application &amp; Schedule <ArrowUpRight size={15} aria-hidden="true" />
        </Link>
      </article>)}</div>
    )}

    {result.data && result.data.totalCount > result.data.pageSize && <Pagination page={page} pageSize={result.data.pageSize} totalCount={result.data.totalCount}
      onChange={value => update('page', String(value))} english />}
  </section>
}

function OpeningFilter({ project, selected, onChange }: { project: number; selected: string; onChange?: (value: string) => void }) {
  const result = useResource<PageResult<Opportunity>>('/api/admin/volunteers/opportunities?pageSize=50' + (project ? '&programmeId=' + project : ''))
  return <label>Opening<select name="opportunityId" defaultValue={selected} onChange={onChange ? event => onChange(event.target.value) : undefined}><option value="">All openings</option>
    {selected && !result.data?.items.some(o => String(o.id) === selected) && <option value={selected}>Selected opening {selected}</option>}
    {result.data?.items.map(row => <option value={row.id} key={row.id}>{row.title}</option>)}
  </select></label>
}

export function ApplicationDetail({ admin = false }: { admin?: boolean }) {
  const { id = '' } = useParams()
  const { state } = useLocation()
  const from = state?.applicationsReturnTo
  const adminBack = typeof from === 'string' && /^\/admin\/(?:applications|programmes\/[0-9]+)(?:\?|$)/.test(from) ? from : '/admin/applications'
  const base = '/api/' + (admin ? 'admin/volunteers/applications/' : 'applications/') + id
  const result = useResource<Application>(base, { keepPreviousData: true })
  const app = result.data
  const [error, setError] = useState<unknown>()
  const [busy, setBusy] = useState(false)
  const [notice, setNotice] = useState('')
  const [preview, setPreview] = useState<{ subject: string; body: string }>()
  useEffect(() => {
    if (!admin || !app?.interview || !['Pending', 'Sending'].includes(app.interview.emailStatus)) return
    const timer = window.setInterval(result.retry, 2500)
    return () => window.clearInterval(timer)
  }, [admin, app?.interview, result.retry])

  async function submit(path: string, method: 'POST' | 'PUT', data: object, success: string) {
    setBusy(true); setError(null); setNotice('')
    try { await request(base + path, { method, body: JSON.stringify(data) }); setNotice(success); setPreview(undefined); result.retry() }
    catch (failure) { setError(failure) }
    finally { setBusy(false) }
  }
  function scheduleInput(form: HTMLFormElement) {
    const data = new FormData(form)
    return { startsAt: String(data.get('startsAt')) + ':00+07:00', durationMinutes: Number(data.get('duration')), mode: data.get('mode'),
      location: data.get('location'), contact: data.get('contact'), instructions: data.get('instructions'),
      applicationRowVersion: app?.rowVersion, rowVersion: app?.interview?.rowVersion }
  }

  const emailTone = app?.interview?.emailStatus === 'Sent' ? 'sent'
    : app?.interview?.emailStatus === 'Failed' || app?.interview?.emailStatus === 'NeedsReview' ? 'alert' : 'pending'

  return (
    <section className={admin ? 'app-detail-page' : 'app-detail-page app-detail-page--member'}>
      <div className="app-detail-backbar">
        <Link className="app-back-link" to={admin ? adminBack : '/user/applications'} state={admin ? state?.applicationsReturnState : undefined}>
          ← {admin ? 'Applications' : 'My Applications'}
        </Link>
      </div>

      {!app && <DataState {...result} english />}
      {notice && <p role="status" className="data-message app-detail-notice">{notice}</p>}
      <FormError error={error} />

      {app && (
        <>
          {/* Candidate Hero Header */}
          <section className={`app-detail-hero app-detail-hero--${app.status.toLowerCase()}`}>
            <div className="app-detail-hero-top">
              <div className="app-detail-identity">
                <span className="app-detail-avatar" aria-hidden="true">{initials(app.fullName)}</span>
                <div className="app-detail-titles">
                  <p className="app-detail-candidate">{app.fullName}</p>
                  <h2>{app.position}</h2>
                  <div className="app-detail-contacts">
                    <a href={`mailto:${encodeURIComponent(app.email)}`}>
                      <Mail size={13} aria-hidden="true" /> {app.email}
                    </a>
                    {app.phone && (
                      <a href={`tel:${app.phone.replace(/[^+\d]/g, '')}`}>
                        <Phone size={13} aria-hidden="true" /> {app.phone}
                      </a>
                    )}
                  </div>
                </div>
              </div>
              <div className="app-detail-status">
                <StatusBadge status={app.status}>{labels[app.status] || app.status}</StatusBadge>
              </div>
            </div>

            {app.status === 'Submitted' && !admin && (
              <p className="app-detail-submitted-note">Your application has been submitted and is waiting for organizer review.</p>
            )}

            {app.motivation && (
              <div className="app-detail-motivation">
                <span className="app-detail-section-label">Applicant motivation</span>
                <p>{app.motivation}</p>
              </div>
            )}

            <div className="app-detail-cv-bar">
              <PdfViewer path={base + '/cv'} label={admin ? 'Preview CV' : 'Preview My CV'} />
              <FileButton path={base + '/cv'} label={admin ? 'Download CV' : 'Download My CV'} name="cv.pdf" />
            </div>
          </section>

          {/* Main 2-column workspace for Admin, single column for Member */}
          <div className={admin ? 'app-detail-grid' : 'app-detail-single'}>
            <div className="app-detail-primary">
              {app.interview && (
                <section className="app-detail-card">
                  <header className="app-card-head">
                    <div>
                      <p className="app-card-eyebrow">Interview schedule</p>
                      <h3>{app.interview.isCancelled ? 'Interview Canceled' : admin ? 'Current Interview' : 'Your Interview'}</h3>
                    </div>
                    {admin && (
                      <div className="app-interview-badges">
                        <span className={`app-meta-chip app-meta-chip--${emailTone}`}>
                          <Mail size={12} aria-hidden="true" />
                          <span>{emailStatuses[app.interview.emailStatus] || app.interview.emailStatus}</span>
                        </span>
                        <span className="app-version-chip">Version {app.interview.revision}</span>
                      </div>
                    )}
                  </header>

                  {app.interview.isCancelled ? (
                    <p className="app-interview-canceled-note">Awaiting a new interview schedule.</p>
                  ) : (
                    <>
                      <dl className="app-interview-facts">
                        <div>
                          <dt><Calendar size={13} aria-hidden="true" /> Date &amp; Time</dt>
                          <dd>{vietnamTime(app.interview.startsAtUtc)}</dd>
                        </div>
                        <div>
                          <dt>{app.interview.mode === 'Online' ? <Video size={13} aria-hidden="true" /> : <MapPin size={13} aria-hidden="true" />} Format</dt>
                          <dd>
                            {app.interview.mode === 'Online' ? 'Online' : 'In Person'}
                            {app.interview.durationMinutes ? ` · ${app.interview.durationMinutes} minutes` : ''}
                          </dd>
                        </div>
                        <div>
                          <dt><MapPin size={13} aria-hidden="true" /> Location / Link</dt>
                          <dd>
                            {/^https?:\/\//i.test(app.interview.location) ? (
                              <a href={app.interview.location} target="_blank" rel="noopener noreferrer">{app.interview.location}</a>
                            ) : app.interview.location}
                          </dd>
                        </div>
                        <div>
                          <dt><User size={13} aria-hidden="true" /> Contact</dt>
                          <dd>{app.interview.contact}</dd>
                        </div>
                      </dl>

                      {app.interview.instructions && (
                        <div className="app-interview-instructions">
                          <span className="app-detail-section-label">Preparation instructions</span>
                          <p>{app.interview.instructions}</p>
                        </div>
                      )}
                    </>
                  )}

                  {admin && app.interview.emailError && (
                    <p role="status" className="app-email-error">{app.interview.emailError}</p>
                  )}

                  {admin && (app.interview.emailStatus === 'Failed' || (!app.interview.isCancelled && app.status === 'InterviewScheduled')) && (
                    <footer className="app-card-actions">
                      {app.interview.emailStatus === 'Failed' && (
                        <button
                          className="button button-primary"
                          type="button"
                          disabled={busy}
                          onClick={() => submit('/interview/resend', 'POST', {}, 'The current email is queued for retry.')}
                        >
                          <RefreshCw size={14} aria-hidden="true" /> Retry Email
                        </button>
                      )}
                      {!app.interview.isCancelled && app.status === 'InterviewScheduled' && (
                        <button
                          className="button app-btn-danger"
                          type="button"
                          disabled={busy}
                          onClick={() => {
                            if (window.confirm('Cancel this interview and queue a cancellation email?')) void submit('/interview/cancel', 'POST',
                              { applicationRowVersion: app.rowVersion, rowVersion: app.interview!.rowVersion }, 'Interview canceled. An email is queued.')
                          }}
                        >
                          <X size={14} aria-hidden="true" /> Cancel Interview
                        </button>
                      )}
                    </footer>
                  )}
                </section>
              )}

              {admin && ['Screened', 'InterviewScheduled'].includes(app.status) && (
                <form
                  key={app.interview?.revision || 'new'}
                  className="app-detail-card editor-form app-schedule-form"
                  onSubmit={event => {
                    event.preventDefault(); void submit('/interview', 'PUT', scheduleInput(event.currentTarget), 'Interview saved. The email is queued.')
                  }}
                >
                  <header className="app-card-head">
                    <div>
                      <p className="app-card-eyebrow">Interview invitation</p>
                      <h3>{app.interview && !app.interview.isCancelled ? 'Reschedule Interview' : 'Schedule Interview'}</h3>
                    </div>
                  </header>

                  <div className="app-form-grid">
                    <label>
                      Date and time (Vietnam time)
                      <input name="startsAt" type="datetime-local" required defaultValue={app.interview?.isCancelled ? '' : toVietnamInput(app.interview?.startsAtUtc)} />
                    </label>
                    <label>
                      Duration in minutes
                      <input name="duration" type="number" min="5" max="480" required defaultValue={app.interview?.durationMinutes || 30} />
                    </label>
                    <label>
                      Format
                      <select name="mode" defaultValue={app.interview?.mode || 'Online'}>
                        <option value="Online">Online</option>
                        <option value="InPerson">In Person</option>
                      </select>
                    </label>
                    <label>
                      Contact person
                      <input name="contact" required maxLength={300} placeholder="Coordinator name & email" defaultValue={app.interview?.contact} />
                    </label>
                  </div>

                  <label>
                    Location or HTTPS meeting link
                    <input name="location" required maxLength={500} placeholder="https://meet.google.com/... or room address" defaultValue={app.interview?.location} />
                    <FieldError error={error} name="Location" />
                  </label>

                  <label>
                    Preparation instructions
                    <textarea name="instructions" maxLength={4000} rows={3} placeholder="What the applicant should bring or prepare…" defaultValue={app.interview?.instructions} />
                  </label>

                  <div className="app-card-actions">
                    <button
                      type="button"
                      className="button button-outline"
                      disabled={busy}
                      onClick={async event => {
                        const form = event.currentTarget.form
                        if (!form?.reportValidity()) return
                        try { setPreview(await request(base + '/interview/preview', { method: 'POST', body: JSON.stringify(scheduleInput(form)) })); setError(null) }
                        catch (failure) { setError(failure) }
                      }}
                    >
                      <Mail size={14} aria-hidden="true" /> Preview Email
                    </button>
                    <button className="button button-primary" disabled={busy}>
                      <Send size={14} aria-hidden="true" /> Save Interview &amp; Send Invitation
                    </button>
                  </div>

                  {preview && (
                    <section className="completion-preview">
                      <h4>{preview.subject}</h4>
                      <pre>{preview.body}</pre>
                    </section>
                  )}
                </form>
              )}

              {admin && <ApplicationHistory base={base} revision={app.rowVersion} />}
            </div>

            {admin && (
              <aside className="app-detail-sidebar">
                <form
                  key={app.status}
                  className="app-detail-card editor-form app-review-form"
                  onSubmit={event => {
                    event.preventDefault(); const data = new FormData(event.currentTarget)
                    void submit('/review', 'PUT', { status: data.get('status'), internalNotes: data.get('notes'), rowVersion: app.rowVersion }, 'Application saved.')
                  }}
                >
                  <header className="app-card-head">
                    <div>
                      <p className="app-card-eyebrow">Decision &amp; notes</p>
                      <h3>Review Application</h3>
                    </div>
                  </header>

                  <label>
                    Status
                    <select name="status" defaultValue={app.status}>
                      {Object.entries(labels).filter(([status]) => status === app.status ||
                        app.status === 'Submitted' && ['Screened', 'Rejected'].includes(status) || app.status === 'Screened' && status === 'Rejected' ||
                        app.status === 'InterviewScheduled' && ['Accepted', 'Rejected'].includes(status)).map(([key, title]) => <option key={key} value={key}>{title}</option>)}
                    </select>
                  </label>

                  <label>
                    Internal notes
                    <textarea name="notes" rows={5} maxLength={5000} placeholder="Add private review notes for the team…" defaultValue={app.internalNotes || ''} />
                  </label>

                  <button className="button button-primary app-review-submit" disabled={busy}>
                    Save Review
                  </button>
                </form>
              </aside>
            )}
          </div>
        </>
      )}
    </section>
  )
}

function ApplicationHistory({ base, revision }: { base: string; revision: string }) {
  const result = useResource<{ id: number; status: string; createdAtUtc: string }[]>(base + '/history?version=' + encodeURIComponent(revision))
  return (
    <details className="app-detail-card app-history-card">
      <summary>
        <History size={15} aria-hidden="true" />
        <span>Application Status History</span>
      </summary>
      <div className="app-history-body">
        <DataState {...result} english />
        {Array.isArray(result.data) && (result.data.length ? (
          <ul className="app-history-timeline">
            {result.data.map(row => (
              <li key={row.id}>
                <span className="app-history-dot" aria-hidden="true" />
                <div>
                  <strong>{labels[row.status] || row.status}</strong>
                  <time><Clock size={12} aria-hidden="true" /> {vietnamTime(row.createdAtUtc)}</time>
                </div>
              </li>
            ))}
          </ul>
        ) : <p className="app-history-empty">No status changes recorded.</p>)}
      </div>
    </details>
  )
}
