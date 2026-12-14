import { PageMetadata } from '../seo/PageMetadata'
import { useUnsavedForm } from '../components/useUnsavedForm'
import { publicContactEmail } from '../shared/contact'
import { Fragment, useState } from 'react'
import type { FormEvent } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { ArrowRight, HeartHandshake, Sparkles } from 'lucide-react'
import { AppLink as Link } from '../components/AppLink'
import { useResource } from '../api/useResource'
import { useCampaignRefresh } from '../api/useCampaignRefresh'
import { request } from '../api/request'
import { DataState, Pagination } from '../components/DataStates'
import type { DirectoryEntry, NgoProgramme, PageResult, UserProfile } from '../shared/accounts'
import type { Programme } from '../shared/website'
import { StatusBadge } from '../components/StatusBadge'
import { initials, shortDate } from '../workspace/types'
import { ProgrammeCard } from '../website/CampaignCard'
import { CampaignLoading } from '../website/CampaignLoading'

type Kind = 'ngos' | 'causes'
const publicLabels = { ngos: 'NGO Directory', causes: 'Causes to Support' }
const labels = { ngos: "Nonprofits", causes: "Causes" }

function SearchForm({ onSearch, english = false, label }: { onSearch: (text: string) => void; english?: boolean; label?: string }) {
  return <form className="search-form" onSubmit={event => { event.preventDefault(); onSearch(String(new FormData(event.currentTarget).get('search') || '')) }}><label>{label || (english ? 'Search by Name' : "Search by Name")}<input name="search" maxLength={100} type="search" /></label><button className="button">{english ? 'Search' : "Search"}</button></form>
}

export function DirectoryPage({ kind, admin = false }: { kind: Kind; admin?: boolean }) {
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [busy, setBusy] = useState<number | null>(null)
  const [notice, setNotice] = useState('')
  const [error, setError] = useState('')
  const result = useResource<PageResult<DirectoryEntry>>(`/api/${admin ? 'admin/' : ''}${kind}?page=${page}&pageSize=12&search=${encodeURIComponent(search)}`)
  const title = admin ? labels[kind] : publicLabels[kind]
  async function hide(row: DirectoryEntry) {
    setBusy(row.id); setError(''); setNotice('')
    try { await request(`/api/admin/${kind}/${row.id}`, { method: 'DELETE' }); setNotice(`Hidden ${row.name}.`); result.retry() }
    catch (failure) { setError((failure as Error).message) } finally { setBusy(null) }
  }
  const contents = <>
    <div className="directory-heading">{admin ? <h2>{title}</h2> : <h1>{title}</h1>}{admin && <Link className="button button-primary" to={`/admin/${kind}/new`}>Create New</Link>}</div>
    <SearchForm english={!admin} onSearch={text => { setSearch(text); setPage(1) }} />
    {notice && <p role="status" className="data-message">{notice}</p>}{error && <p role="alert" className="form-error">{error}</p>}
    <DataState {...result} english={!admin} />
    {result.data && <>
      {!result.data.items.length && <p className="data-message">{admin ? "No matching results." : 'No matching results.'}</p>}
      {admin ? <div className="table-scroll"><table className="data-table"><thead><tr><th>Name</th><th>Slug</th><th>Visibility</th><th>Actions</th></tr></thead><tbody>{result.data.items.map(row => <tr key={row.id}><td>{row.name}</td><td>{row.slug}</td><td>{row.isActive ? "Public" : "Hidden"}</td><td className="row-actions"><Link to={`/admin/${kind}/${row.id}/edit`}>Edit</Link><Link to={`/admin/donations?${kind === 'ngos' ? 'ngoId' : 'causeId'}=${row.id}`}>Donate</Link>{row.isActive && <button disabled={busy !== null} onClick={() => hide(row)} aria-label={`Hide ${row.name}`}>{busy === row.id ? "Hiding…" : "Hide"}</button>}</td></tr>)}</tbody></table></div>
        : <div className="directory-grid">{result.data.items.map(row => <article className="directory-card" key={row.id}>{(row.logoUrl || row.imageUrl) && <img loading="lazy" src={row.logoUrl || row.imageUrl || ''} alt="" referrerPolicy="no-referrer" />}<h2><Link to={`/${kind}/${row.slug}`}>{row.name}</Link></h2><p>{row.description}</p><Link className="text-link" to={`/${kind}/${row.slug}`}>View Details →</Link></article>)}</div>}
      <Pagination page={page} totalCount={result.data.totalCount} pageSize={12} onChange={setPage} />
    </>}
  </>
  return admin ? contents : <section className="page-width content-page"><p className="eyebrow">TOGETHER FOR OUR COMMUNITIES</p>{contents}</section>
}

export function DirectoryDetail({ kind }: { kind: Kind }) {
  const { slug } = useParams()
  const result = useResource<DirectoryEntry>(`/api/${kind}/${encodeURIComponent(slug || '')}`)
  const row = result.data
  return <section className="page-width content-page"><PageMetadata title={row?.name || (kind === 'ngos' ? 'NGO Directory' : 'Explore Causes')} description={row?.description?.slice(0,160)} image={row?.logoUrl || row?.imageUrl} noindex={!!result.error || row?.name.startsWith('[Simulation]')} /><Link className="text-link" to={`/${kind}`}>← {publicLabels[kind]}</Link><DataState {...result} english />{row && (
    kind === 'causes' ? <>
      <div className="mt-5 overflow-hidden rounded-[22px] border border-[var(--border-subtle)] bg-[var(--surface-card)] p-6 shadow-[0_8px_28px_rgba(34,54,47,0.06)] sm:p-9">
        <div className="flex flex-col gap-6 lg:flex-row lg:items-center lg:justify-between">
          <div className="max-w-2xl">
            <span className="inline-flex items-center gap-1.5 rounded-full border border-[var(--border-subtle)] bg-[var(--surface-soft)]/70 px-3 py-1 font-mono-ticker text-[11px] font-semibold uppercase tracking-[0.14em] text-[var(--heading)]">
              <Sparkles className="size-3.5" aria-hidden="true" />
              Cause Spotlight
            </span>
            <h1 className="mt-4 !mb-3">{row.name}</h1>
            <p className="detail-description !mb-0 max-w-xl text-[var(--text-muted)]">
              {row.description || 'Explore community campaigns and partner initiatives supporting this cause.'}
            </p>
            <div className="mt-6 flex flex-wrap items-center gap-3">
              <Link className="button button-primary inline-flex items-center gap-2" to={`/donate?causeId=${row.id}`}>
                Donate to This Cause
                <ArrowRight className="size-4" aria-hidden="true" />
              </Link>
              <Link className="button button-outline" to="/programmes">
                Browse All Campaigns
              </Link>
            </div>
          </div>
          {row.imageUrl && (
            <img
              className="h-48 w-full rounded-2xl object-cover lg:h-52 lg:w-72"
              src={row.imageUrl}
              alt={row.name}
              referrerPolicy="no-referrer"
            />
          )}
        </div>
      </div>
      <CauseProgrammes key={row.id} causeId={row.id} causeName={row.name} />
    </> : <>
      <h1>{row.name}</h1>{(row.logoUrl || row.imageUrl) && <img className="detail-image" src={row.logoUrl || row.imageUrl || ''} alt="" referrerPolicy="no-referrer" />}
      <p className="detail-description">{row.description || 'The organization has not published a description yet.'}</p>
      {row.address && <p>Address: {row.address}</p>}{row.phone && <p>Phone: {row.phone}</p>}{publicContactEmail(row.email) && <p>Email: {publicContactEmail(row.email)}</p>}
      {row.websiteUrl && <p><a className="text-link" href={row.websiteUrl} target="_blank" rel="noopener noreferrer">Organization Website ↗</a></p>}
      <NgoProgrammes slug={row.slug} />
    </>
  )}</section>
}

function CauseProgrammes({ causeId, causeName }: { causeId: number; causeName: string }) {
  const [page, setPage] = useState(1)
  const result = useResource<PageResult<Programme>>(`/api/programmes?page=${page}&pageSize=12&causeId=${causeId}`)
  useCampaignRefresh(result.retry)
  return (
    <section className="related-programmes mt-10" aria-labelledby="cause-campaigns-heading">
      <div className="mb-5 flex flex-wrap items-end justify-between gap-3">
        <div>
          <p className="eyebrow !mb-1">RELATED CAMPAIGNS</p>
          <h2 id="cause-campaigns-heading" className="!m-0">Campaigns Supporting {causeName}</h2>
        </div>
        {result.data && (
          <span className="inline-flex items-center rounded-full border border-[var(--border-subtle)] bg-[var(--surface-card)] px-3.5 py-1 text-sm font-medium text-[var(--heading)]" role="status">
            {result.data.totalCount} {result.data.totalCount === 1 ? 'campaign' : 'campaigns'}
          </span>
        )}
      </div>
      {result.loading && <CampaignLoading count={3} />}
      <DataState {...result} loading={false} english />
      {result.data && (
        <>
          {!result.data.items.length ? (
            <div className="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-8 text-center">
              <div className="mx-auto mb-3 inline-flex size-11 items-center justify-center rounded-xl bg-[var(--surface-soft)] text-[var(--heading)]">
                <HeartHandshake className="size-5" aria-hidden="true" />
              </div>
              <h3 className="text-lg font-semibold text-[var(--heading)]">No published campaigns for {causeName} yet</h3>
              <p className="mx-auto mt-2 max-w-md text-sm text-[var(--text-muted)]">
                New campaigns are added as partner organizations publish them. You can explore other active campaigns or support Give-AID directly.
              </p>
              <div className="mt-5 flex flex-wrap justify-center gap-3">
                <Link className="button button-primary" to="/donate">Explore Active Campaigns</Link>
                <Link className="button button-outline" to="/support-giveaid">Donate to Give-AID</Link>
              </div>
            </div>
          ) : (
            <div className="campaign-grid">
              {result.data.items.map(programme => <ProgrammeCard key={programme.id} row={programme} />)}
            </div>
          )}
          <Pagination english page={page} totalCount={result.data.totalCount} pageSize={12} onChange={setPage} />
        </>
      )}
    </section>
  )
}

function NgoProgrammes({ slug }: { slug: string }) {
  const [page, setPage] = useState(1)
  const result = useResource<PageResult<NgoProgramme>>(`/api/ngos/${encodeURIComponent(slug)}/programmes?page=${page}&pageSize=12`)
  const status = { Upcoming: 'Upcoming', Ongoing: 'Ongoing', Completed: 'Completed' }
  return <section className="related-programmes"><h2>Campaigns by This NGO</h2><DataState {...result} english />{result.data && <>{!result.data.items.length && <p className="data-message">No public campaigns have been published yet.</p>}<div className="directory-grid">{result.data.items.map(row => <article className="directory-card" key={row.id}><p className="eyebrow">{status[row.status]}</p><h3><Link to={`/programmes/${row.slug}`}>{row.title}</Link></h3><p>{row.causeName}</p><p>{new Date(row.startsAtUtc).toLocaleDateString('en-US')} – {new Date(row.endsAtUtc).toLocaleDateString('en-US')}</p></article>)}</div><Pagination english page={page} totalCount={result.data.totalCount} pageSize={12} onChange={setPage} /></>}</section>
}

export function DirectoryEditor({ kind }: { kind: Kind }) {
  const { id } = useParams()
  return id ? <ExistingEditor kind={kind} id={id} /> : <EditorForm kind={kind} />
}

function ExistingEditor({ kind, id }: { kind: Kind; id: string }) {
  const result = useResource<DirectoryEntry>(`/api/admin/${kind}/${encodeURIComponent(id)}`)
  return <><DataState {...result} />{result.data && <EditorForm kind={kind} row={result.data} />}</>
}

function EditorForm({ kind, row }: { kind: Kind; row?: DirectoryEntry }) {
  const unsaved = useUnsavedForm()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const navigate = useNavigate()
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); setError('')
    const form = new FormData(event.currentTarget)
    const values = Object.fromEntries(form.entries())
    if (!String(values.name).trim()) { setError("Enter a name."); return }
    const payload = { ...values, isActive: form.has('isActive'), ...(kind === 'causes'
      ? { displayOrder: Number(values.displayOrder) }
      : { email: String(values.email || '').trim() || null }) }
    setBusy(true)
    try {
      await request(`/api/admin/${kind}${row ? `/${row.id}` : ''}`, { method: row ? 'PUT' : 'POST', body: JSON.stringify(payload) })
      navigate(`/admin/${kind}`)
    } catch (failure) { setError((failure as Error).message) } finally { setBusy(false) }
  }
  return <><h2>{row ? "Edit" : "Create New"} · {labels[kind]}</h2><form ref={unsaved.ref} onChange={unsaved.onChange} className="editor-form" onSubmit={submit}>
    <label>Public Name *<input name="name" required maxLength={kind === 'ngos' ? 150 : 100} defaultValue={row?.name} /></label>
    <label>Slug<input name="slug" required pattern="[a-z0-9]+(-[a-z0-9]+)*" maxLength={kind === 'ngos' ? 160 : 120} defaultValue={row?.slug} /></label><p className="field-hint">Use lowercase letters, numbers and hyphens, such as for-children.</p>
    <label>Public Description<textarea name="description" rows={6} maxLength={kind === 'ngos' ? 10000 : 1000} defaultValue={row?.description || ''} /></label>
    <label>{kind === 'ngos' ? "Logo URL" : "Image URL"}<input name={kind === 'ngos' ? 'logoUrl' : 'imageUrl'} type="url" pattern="https?://.*" maxLength={500} defaultValue={(kind === 'ngos' ? row?.logoUrl : row?.imageUrl) || ''} /></label>
    {kind === 'ngos' ? <>
      <label>Contact Email<input name="email" type="email" maxLength={254} defaultValue={row?.email || ''} /></label>
      <label>Phone<input name="phone" type="tel" pattern="[0-9+(). \-]*" maxLength={25} defaultValue={row?.phone || ''} /></label>
      <label>Public Address<input name="address" maxLength={300} defaultValue={row?.address || ''} /></label>
      <label>Website<input name="websiteUrl" type="url" pattern="https?://.*" maxLength={500} defaultValue={row?.websiteUrl || ''} /></label>
    </> : <label>Display order<input name="displayOrder" type="number" min={0} max={2147483647} step={1} required defaultValue={row?.displayOrder ?? 0} /></label>}
    <label className="checkbox-label"><input type="checkbox" name="isActive" defaultChecked={row?.isActive ?? true} /> Publicly Visible</label>
    {error && <p role="alert" className="form-error">{error}</p>}
    <div className="form-actions"><button className="button button-primary" disabled={busy}>{busy ? "Saving…" : "Save Changes"}</button><Link className="button button-quiet" to={`/admin/${kind}`}>Go Back</Link></div>
  </form></>
}

export function AdminUsersPage() {
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [expanded, setExpanded] = useState<number | null>(null)
  const result = useResource<PageResult<UserProfile>>(`/api/admin/users?page=${page}&pageSize=12&search=${encodeURIComponent(search)}`)
  return <><div className="member-list-heading"><div><h2>Member</h2><p>Find members and see their contact and account details.</p></div>{result.data && <span>{result.data.totalCount} {search ? "results" : "accounts"}</span>}</div><SearchForm label="Search by name or email" onSearch={text => { setPage(1); setSearch(text); setExpanded(null) }} /><DataState {...result} />{result.data && <>{!result.data.items.length && <p className="data-message">No matching members.</p>}<div className="table-scroll"><table className="data-table"><thead><tr><th>Member</th><th>Role</th><th>Joined</th><th>Status</th><th>Details</th></tr></thead><tbody>{result.data.items.map(user => <Fragment key={user.id}><tr><td><div className="member-table-name"><span className="account-avatar" aria-hidden="true">{initials(user.fullName)}</span><div><strong>{user.fullName}</strong><small className="table-subtitle">{user.email}</small></div></div></td><td>{user.role === 'Admin' ? "Administrator" : "Member"}</td><td>{shortDate(user.createdAtUtc)}</td><td><StatusBadge status={user.isActive ? 'Approved' : 'Closed'}>{user.isActive ? "Active" : "Deactivated"}</StatusBadge></td><td><button className="member-table-detail-button" aria-expanded={expanded === user.id} aria-controls={`member-detail-${user.id}`} aria-label={`${expanded === user.id ? "Collapse" : "View Details"} ${user.fullName}`} onClick={() => setExpanded(expanded === user.id ? null : user.id)}>{expanded === user.id ? "Collapse" : "Show More"}</button></td></tr>{expanded === user.id && <tr className="member-table-expanded" id={`member-detail-${user.id}`}><td colSpan={5}><dl className="member-table-details"><div><dt>Phone Number</dt><dd>{user.phone || "Not provided"}</dd></div><div><dt>Occupation</dt><dd>{user.occupation || "Not provided"}</dd></div><div><dt>Organization</dt><dd>{user.organizationName || "Not provided"}</dd></div></dl>{user.role === 'Admin' && <Link to={`/admin/users/${user.id}/project-access`}>Manage Project Access</Link>}</td></tr>}</Fragment>)}</tbody></table></div><Pagination page={page} totalCount={result.data.totalCount} pageSize={12} onChange={value => { setPage(value); setExpanded(null) }} /></>}</>
}
