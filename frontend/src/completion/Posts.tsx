import { useEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { ArrowLeft, ArrowRight, Calendar, Clock, ExternalLink, Eye, FileText, FolderHeart, Handshake, MapPin, Megaphone, Monitor, Pencil, Plus, RotateCcw, Save, Search, Send, Smartphone, Users, X } from 'lucide-react'
import { initials } from '../workspace/types'
import { request } from '../api/request'
import { useResource } from '../api/useResource'
import { publicImageUrl } from '../api/client'
import { DataState, Pagination } from '../components/DataStates'
import { AppLink } from '../components/AppLink'
import { useUnsavedForm } from '../components/useUnsavedForm'
import { DonationLookup } from '../donations/DonationLookup'
import type { PageResult } from '../shared/accounts'
import type { Programme } from '../shared/website'
import { ArticlePicture, CampaignArticle } from '../website/CampaignArticle'
import { CampaignRichEditor } from '../website/CampaignRichEditor'
import { hasArticleContent, managedArticleImage } from '../website/articleSchema'
import { uploadArticleImage } from '../website/articleUpload'
import { GalleryModal } from '../community/GalleryUi'
import { BudgetPlanEditor } from './BudgetPlanEditor'
import { BudgetPlanTimeline } from './BudgetPlanTimeline'
import type { FundAllocationPlan } from './budgetPlan'
import { FormError, type CheckoutInfo } from './shared'
import { vietnamTime } from './values'
import './project-workspace.css'
import './post-editor.css'
import './posts.css'

const postKinds = { Article: 'Article', CampaignUpdate: 'Campaign Update', VolunteerOpening: 'Volunteer Opening' }
type Kind = keyof typeof postKinds
const kindIcons: Record<Kind, typeof FileText> = { Article: FileText, CampaignUpdate: Megaphone, VolunteerOpening: Users }
function formatShortDate(value: string | null) {
  if (!value) return null
  const parsed = new Date(value)
  return Number.isNaN(parsed.getTime()) ? null : parsed.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' })
}
export interface PostPartner { id: number; name: string; logoUrl: string | null; websiteUrl: string | null; description: string | null }
export interface PostContent { title: string; summary: string; bodyHtml: string; coverImageUrl: string | null; openings: number | null; requirements: string; location: string; timeCommitment: string; benefits: string; deadline: string | null; partnerIds?: number[] | null; budgetPlan?: FundAllocationPlan | null }
export interface Post { id: number; programmeId: number | null; programmeTitle: string | null; programmeSlug: string | null; kind: Kind; content: PostContent; publicPath: string; openingId: number | null; canApply: boolean; publishedAtUtc: string | null; hasUnpublishedChanges: boolean; rowVersion: string | null; partners?: PostPartner[] | null }
function partnerInitials(name: string) {
  return initials(name.replace(/^\[[^\]]+\]\s*/, ''))
}

export function PostsPage() {
  return <section className="page-width content-page"><PostsList /></section>
}

export function PostsList({ admin = false, project, kind: fixedKind, embedded = false }: { admin?: boolean; project?: number; kind?: Kind; embedded?: boolean }) {
  const [params, setParams] = useSearchParams()
  const [inlinePage, setInlinePage] = useState(1)
  const page = embedded ? inlinePage : Math.max(1, Number(params.get('page')) || 1)
  const selectedProject = project ? String(project) : params.get('programmeId') || ''
  const activeKind = fixedKind || params.get('kind') || ''
  const filter = new URLSearchParams({ page: String(page), pageSize: embedded ? '6' : '12' })
  if (selectedProject) filter.set('programmeId', selectedProject)
  if (activeKind) filter.set('kind', activeKind)
  if (params.get('search')) filter.set('search', params.get('search')!)
  if (admin && params.get('status')) filter.set('status', params.get('status')!)
  const result = useResource<PageResult<Post>>('/api/' + (admin ? 'admin/' : '') + 'posts?' + filter)
  function apply(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    const next = new URLSearchParams(params)
    next.delete('page')
    for (const key of ['search', 'kind', 'status']) {
      const value = String(form.get(key) || '').trim()
      if (value) next.set(key, value)
      else next.delete(key)
    }
    setInlinePage(1)
    setParams(next, { replace: embedded })
  }
  function selectKind(nextKind: string) {
    const next = new URLSearchParams(params)
    next.delete('page')
    if (nextKind) next.set('kind', nextKind)
    else next.delete('kind')
    setInlinePage(1)
    setParams(next, { replace: embedded })
  }
  function updateParam(key: string, value: string) {
    const next = new URLSearchParams(params)
    next.delete('page')
    if (value) next.set(key, value)
    else next.delete(key)
    setInlinePage(1)
    setParams(next, { replace: embedded })
  }
  function clearFilters() {
    const next = new URLSearchParams(params)
    for (const key of ['search', 'kind', 'status', 'programmeId', 'page']) next.delete(key)
    setInlinePage(1)
    setParams(next, { replace: embedded })
  }
  const activeStatus = params.get('status') || ''
  const hasFilters = Boolean(params.get('search') || (!fixedKind && activeKind) || (!project && selectedProject) || (admin && activeStatus))
  const headingText = fixedKind ? postKinds[fixedKind] + 's' : 'Posts'
  const showProjectFilter = !embedded && !project
  const formClass = admin
    ? showProjectFilter ? 'posts-filter-form has-status' : 'posts-filter-form'
    : showProjectFilter ? 'posts-filter-form' : 'posts-filter-form compact-form'

  return <section className={`posts-section${embedded ? ' embedded-posts' : ''}${admin && !embedded ? ' posts-section--admin' : ''}`}>
    {embedded ? (
      <div className="directory-heading">
        <h2>{headingText}</h2>
        {admin && <Link className="button button-primary" to={'/admin/posts/new' + (project ? '?programmeId=' + project : '')}><Plus size={15} aria-hidden="true" /> Create Post</Link>}
      </div>
    ) : admin ? (
      <header className="admin-list-heading posts-admin-heading">
        <div>
          <h2>Manage posts</h2>
          <p>Create and manage articles, campaign progress updates, and open volunteer roles.</p>
        </div>
        <div className="posts-admin-header-actions">
          {result.data && <span className="posts-count-pill">{result.data.totalCount} {result.data.totalCount === 1 ? 'post' : 'posts'}</span>}
          <Link className="button button-primary" to={'/admin/posts/new' + (project ? '?programmeId=' + project : '')}>
            <Plus size={15} aria-hidden="true" /> Create Post
          </Link>
        </div>
      </header>
    ) : (
      <header className="posts-page-header">
        <div className="posts-page-header-copy">
          <p className="eyebrow">COMMUNITY DISPATCH &amp; OPPORTUNITIES</p>
          <h1>{headingText}</h1>
          <p>Explore published stories, campaign milestones, and open volunteer opportunities across Give-AID.</p>
        </div>
        <div className="completion-actions">
          {result.data && <span className="posts-count-pill">{result.data.totalCount} {result.data.totalCount === 1 ? 'post' : 'posts'}</span>}
        </div>
      </header>
    )}

    {(!embedded || admin) && (
      <div className="posts-toolbar">
        {!fixedKind && !embedded && (
          <div className="posts-kind-tabs" role="group" aria-label="Filter by post category">
            <button type="button" className="posts-kind-tab" aria-pressed={!activeKind} onClick={() => selectKind('')}>All Posts</button>
            {(Object.entries(postKinds) as [Kind, string][]).map(([key, label]) => {
              const Icon = kindIcons[key]
              return <button key={key} type="button" className="posts-kind-tab" aria-pressed={activeKind === key} onClick={() => selectKind(key)}>
                <Icon size={14} aria-hidden="true" />{label}s
              </button>
            })}
          </div>
        )}
        <form key={`${params.get('search') || ''}:${activeKind}:${activeStatus}:${selectedProject}`} className={formClass} onSubmit={apply}>
          <label>
            Search posts
            <span className="posts-search-wrap">
              <Search size={15} aria-hidden="true" />
              <input name="search" type="search" maxLength={100} placeholder="Search titles, summaries…" defaultValue={params.get('search') || ''} />
            </span>
          </label>
          {showProjectFilter && (admin
            ? <DonationLookup kind="programmes" label="Project" selectedId={selectedProject} onChange={id => updateParam('programmeId', id)} />
            : <PublicProjectFilter value={selectedProject} onChange={id => updateParam('programmeId', id)} />)}
          {!fixedKind && <label>Post type<select name="kind" defaultValue={activeKind} onChange={event => updateParam('kind', event.target.value)}>
            <option value="">All types</option>{Object.entries(postKinds).map(([key, label]) => <option key={key} value={key}>{label}</option>)}
          </select></label>}
          {admin && <label>Status<select name="status" defaultValue={activeStatus} onChange={event => updateParam('status', event.target.value)}>
            <option value="">All statuses</option><option value="Draft">Draft changes</option><option value="Published">Published</option>
          </select></label>}
          <div className="posts-filter-actions">
            <button className="button button-primary posts-filter-submit">Filter Posts</button>
            {hasFilters && (
              <button type="button" className="button button-outline posts-filter-reset" onClick={clearFilters}>
                <RotateCcw size={14} aria-hidden="true" /> Clear
              </button>
            )}
          </div>
        </form>
      </div>
    )}

    <DataState {...result} english />
    {result.data && !result.data.items.length && (
      <div className="posts-empty-state">
        <FileText size={28} aria-hidden="true" />
        <h3>No posts match this view.</h3>
        <p>Try clearing your search or choosing a different post type or campaign.</p>
      </div>
    )}

    {result.data && !!result.data.items.length && (
      <div className={`posts-grid${embedded ? ' embedded-grid' : ''}`}>
        {result.data.items.map(post => {
          const KindIcon = kindIcons[post.kind]
          const published = formatShortDate(post.publishedAtUtc)
          const targetHref = admin ? '/admin/posts/' + post.id + '/edit' : post.publicPath
          const showMetaBox = post.kind === 'VolunteerOpening' && (post.content.location || post.content.timeCommitment || post.content.openings)
          return (
            <article className="post-card workflow-post-card" key={post.id}>
              {post.content.coverImageUrl ? (
                <Link to={targetHref} className="post-card-media" tabIndex={-1} aria-hidden="true">
                  <img src={publicImageUrl(post.content.coverImageUrl)} alt="" loading="lazy" />
                </Link>
              ) : (
                <div className="post-card-accent" data-kind={post.kind} aria-hidden="true" />
              )}

              <div className="post-card-body">
                <div className="post-card-badges">
                  <span className="post-kind-badge" data-kind={post.kind}>
                    <KindIcon size={12} aria-hidden="true" />
                    {postKinds[post.kind]}
                  </span>

                  {admin ? (
                    <span className={`post-status-pill ${post.publishedAtUtc && !post.hasUnpublishedChanges ? 'is-open' : 'is-draft'}`}>
                      {post.publishedAtUtc ? post.hasUnpublishedChanges ? 'Published · Draft changes' : 'Published' : 'Draft'}
                    </span>
                  ) : post.kind === 'VolunteerOpening' && post.publishedAtUtc && (
                    <span className={`post-status-pill ${post.canApply ? 'is-open' : 'is-closed'}`}>
                      {post.canApply ? 'Applications Open' : 'Applications Closed'}
                    </span>
                  )}
                </div>

                {post.programmeTitle && (
                  <p className="post-card-programme" title={post.programmeTitle}>
                    <FolderHeart size={13} aria-hidden="true" />
                    <span>{post.programmeTitle}</span>
                  </p>
                )}

                <h3 className="post-card-title">
                  <Link to={targetHref}>{post.content.title}</Link>
                </h3>

                {post.content.summary && <p className="post-card-summary">{post.content.summary}</p>}

                {post.partners && post.partners.length > 0 && (
                  <div className="post-card-partners" aria-label="Supporting partners">
                    {post.partners.slice(0, 2).map(partner => (
                      <span key={partner.id} className="post-partner-chip" title={partner.name}>
                        <Handshake size={12} aria-hidden="true" />
                        <span>{partner.name}</span>
                      </span>
                    ))}
                    {post.partners.length > 2 && (
                      <span className="post-partner-chip post-partner-chip--more">+{post.partners.length - 2}</span>
                    )}
                  </div>
                )}

                {showMetaBox && (
                  <div className="post-card-meta">
                    {post.content.location && (
                      <div className="post-card-meta-row" title={post.content.location}>
                        <MapPin size={13} aria-hidden="true" />
                        <span>{post.content.location}</span>
                      </div>
                    )}
                    {post.content.timeCommitment && (
                      <div className="post-card-meta-row" title={post.content.timeCommitment}>
                        <Clock size={13} aria-hidden="true" />
                        <span>{post.content.timeCommitment}</span>
                      </div>
                    )}
                    {post.content.openings && (
                      <div className="post-card-meta-row">
                        <Users size={13} aria-hidden="true" />
                        <span>{post.content.openings} {post.content.openings === 1 ? 'opening' : 'openings'}</span>
                      </div>
                    )}
                  </div>
                )}

                <footer className="post-card-footer">
                  <span className="post-card-date">
                    {published && <><Calendar size={13} aria-hidden="true" />{published}</>}
                  </span>
                  <div className="post-card-admin-links">
                    {admin && post.openingId && (
                      <Link className="post-admin-pill" to={'/admin/applications?opportunityId=' + post.openingId + (post.programmeId ? '&programmeId=' + post.programmeId : '')}>
                        <Users size={13} aria-hidden="true" /> Review Applications
                      </Link>
                    )}
                    {admin && post.publishedAtUtc && (
                      <Link className="post-admin-icon-btn" to={post.publicPath} title="View public post" aria-label={`View public post: ${post.content.title}`}>
                        <ExternalLink size={13} aria-hidden="true" />
                      </Link>
                    )}
                    {admin ? (
                      <Link className="post-admin-pill post-admin-pill--primary" to={targetHref}>
                        <Pencil size={13} aria-hidden="true" /> Edit
                      </Link>
                    ) : (
                      <Link className="post-card-cta" to={targetHref}>
                        {post.kind === 'VolunteerOpening' && post.canApply ? 'View & Apply' : 'Read more'}
                        <ArrowRight size={14} aria-hidden="true" />
                      </Link>
                    )}
                  </div>
                </footer>
              </div>
            </article>
          )
        })}
      </div>
    )}

    {result.data && result.data.totalCount > result.data.pageSize && <Pagination page={page} pageSize={result.data.pageSize} totalCount={result.data.totalCount} english onChange={value => {
      if (embedded) setInlinePage(value)
      else { const next = new URLSearchParams(params); next.set('page', String(value)); setParams(next) }
    }} />}
  </section>
}

function PublicProjectFilter({ value, onChange }: { value: string; onChange: (id: string) => void }) {
  const projects = useResource<PageResult<Programme>>('/api/programmes?pageSize=50')
  return <label>Project<select value={value} onChange={e => onChange(e.target.value)}>
    <option value="">All projects</option>
    {projects.data?.items.map(project => <option value={project.id} key={project.id}>{project.title}</option>)}
  </select></label>
}

export function PostPage() {
  const { id } = useParams()
  const result = useResource<Post>('/api/posts/' + id)
  return <section className="page-width content-page">
    <div className="post-detail-shell">
      <Link className="post-back-pill" to="/posts"><ArrowLeft size={14} aria-hidden="true" />All Posts</Link>
      <DataState {...result} english />
      {result.data && <>
        <PostArticle post={result.data} content={result.data.content} publishedAtUtc={result.data.publishedAtUtc} />
        <div className="post-detail-actions">
          {result.data.openingId && <Link className="button button-primary" to={result.data.publicPath}>View Volunteer Opening</Link>}
          {result.data.kind === 'CampaignUpdate' && result.data.programmeSlug && result.data.programmeId && <CampaignCheckoutLink id={result.data.programmeId} slug={result.data.programmeSlug} />}
        </div>
      </>}
    </div>
  </section>
}

export function CampaignCheckoutLink({ id, slug }: { id: number; slug: string }) {
  const checkout = useResource<CheckoutInfo>(`/api/checkout?programmeId=${id}`)
  if (!checkout.data?.canPay) return null
  return <AppLink className="button button-primary" to={'/donate/new?programme=' + encodeURIComponent(slug)}>Donate to This Campaign</AppLink>
}

export function PostArticle({ post, content, partners, showStatus = true, publishedAtUtc }: { post: Pick<Post, 'kind' | 'programmeSlug' | 'programmeTitle' | 'canApply' | 'partners'>; content: PostContent; partners?: PostPartner[] | null; showStatus?: boolean; publishedAtUtc?: string | null }) {
  const KindIcon = kindIcons[post.kind]
  const published = formatShortDate(publishedAtUtc ?? null)
  const partnerList = partners ?? post.partners ?? []
  return <article className="workflow-post-article">
    <header className="workflow-post-article-header">
      <div className="workflow-post-article-meta">
        <span className="post-kind-badge" data-kind={post.kind}><KindIcon size={12} aria-hidden="true" />{postKinds[post.kind]}</span>
        {post.programmeSlug && <Link className="post-card-programme" to={'/programmes/' + encodeURIComponent(post.programmeSlug)}><FolderHeart size={13} aria-hidden="true" />{post.programmeTitle}</Link>}
        {published && <span className="post-card-date"><Calendar size={13} aria-hidden="true" />{published}</span>}
      </div>
      <h1>{content.title}</h1>
      {content.summary && <p className="page-description">{content.summary}</p>}
    </header>
    {content.coverImageUrl && <div className="workflow-post-cover">{managedArticleImage(content.coverImageUrl) ? <ArticlePicture src={content.coverImageUrl} alt="" /> : <img src={publicImageUrl(content.coverImageUrl)} alt="" />}</div>}
    <CampaignArticle html={content.bodyHtml} legacy={content.bodyHtml ? '' : content.summary} />
    {content.budgetPlan && content.budgetPlan.items.length > 0 && (
      <BudgetPlanTimeline plan={content.budgetPlan} compact />
    )}
    {partnerList.length > 0 && (
      <section className="post-partners-section" aria-label="Supporting partners">
        <div className="post-partners-heading">
          <span className="post-partners-eyebrow"><Handshake size={14} aria-hidden="true" /> Supporting Partners</span>
        </div>
        <div className="post-partners-grid">
          {partnerList.map(partner => (
            <div className="post-partner-card" key={partner.id}>
              <div className="post-partner-card-top">
                {partner.logoUrl ? (
                  <img className="post-partner-logo" src={publicImageUrl(partner.logoUrl)} alt={partner.name} referrerPolicy="no-referrer" />
                ) : (
                  <span className="post-partner-monogram" aria-hidden="true">{partnerInitials(partner.name)}</span>
                )}
                <div className="post-partner-card-titles">
                  <strong>{partner.name}</strong>
                  <span>Partner</span>
                </div>
                {partner.websiteUrl && (
                  <a className="post-partner-link" href={partner.websiteUrl} target="_blank" rel="noopener noreferrer" aria-label={`Visit ${partner.name} website`}>
                    <ExternalLink size={14} aria-hidden="true" />
                  </a>
                )}
              </div>
              {partner.description && <p className="post-partner-desc">{partner.description}</p>}
            </div>
          ))}
        </div>
      </section>
    )}
    {post.kind === 'VolunteerOpening' && <section className="post-volunteer-box">
      {showStatus && <span className={`post-status-pill ${post.canApply ? 'is-open' : 'is-closed'}`}>{post.canApply ? 'Applications Open' : 'Applications Closed'}</span>}
      <dl className="completion-facts">
        <div><dt>Openings</dt><dd>{content.openings || '—'}</dd></div>
        <div><dt>Time commitment</dt><dd>{content.timeCommitment}</dd></div>
        <div><dt>Location or format</dt><dd>{content.location}</dd></div>
        {content.deadline && <div><dt>Apply by</dt><dd>{vietnamTime(content.deadline)}</dd></div>}
      </dl>
      <h2>Requirements</h2><p className="detail-description">{content.requirements}</p>
      {content.benefits && <><h2>Benefits</h2><p className="detail-description">{content.benefits}</p></>}
    </section>}
  </article>
}

export function AdminPostEditor() {
  const { id } = useParams()
  return id ? <ExistingPost id={id} /> : <PostEditor />
}

function ExistingPost({ id }: { id: string }) {
  const result = useResource<Post>('/api/admin/posts/' + id)
  return <><DataState {...result} english />{result.data && <PostEditor key={id} initial={result.data} />}</>
}

function PostEditor({ initial }: { initial?: Post }) {
  const [params] = useSearchParams()
  const location = useLocation()
  const [row, setRow] = useState(initial)
  const [kind, setKind] = useState<Kind>(initial?.kind || (params.get('kind') === 'VolunteerOpening' ? 'VolunteerOpening' : 'Article'))
  const [project, setProject] = useState(String(initial?.programmeId || params.get('programmeId') || ''))
  const [partnerIds, setPartnerIds] = useState<number[]>(() => initial?.content.partnerIds ?? initial?.partners?.map(p => p.id) ?? [])
  const partnersQuery = useResource<PageResult<PostPartner>>('/api/admin/partners?pageSize=50')
  const availablePartners = partnersQuery.data?.items ?? []
  const selectedPartners: PostPartner[] = partnerIds
    .map(pid => availablePartners.find(p => p.id === pid) || row?.partners?.find(p => p.id === pid))
    .filter((p): p is PostPartner => Boolean(p))
  const [body, setBody] = useState(initial?.content.bodyHtml || '')
  const [cover, setCover] = useState(initial?.content.coverImageUrl || '')
  const [budgetPlan, setBudgetPlan] = useState<FundAllocationPlan | null>(() => initial?.content.budgetPlan ?? null)
  const [preview, setPreview] = useState<PostContent>()
  const [notice, setNotice] = useState(() => typeof location.state?.postNotice === 'string' ? location.state.postNotice : '')
  const [mobilePreview, setMobilePreview] = useState(false)
  const [busy, setBusy] = useState(false)
  const [uploading, setUploading] = useState(false)
  const [coverBusy, setCoverBusy] = useState(false)
  const [error, setError] = useState<unknown>()
  const coverUpload = useRef<AbortController>(null)
  const saving = useRef(false)
  const unsaved = useUnsavedForm(), navigate = useNavigate()
  useEffect(() => () => coverUpload.current?.abort(), [])
  const entry = row?.content
  const projectWorkspace = project ? '/admin/programmes/' + project + '?tab=Posts' : '/admin/posts'

  function values(form: HTMLFormElement): PostContent {
    const fields = new FormData(form)
    const text = (name: string) => String(fields.get(name) || '')
    return {
      title: text('title').trim(), summary: text('summary').trim(), bodyHtml: body, coverImageUrl: cover || null,
      openings: text('openings') ? Number(text('openings')) : null, requirements: text('requirements'),
      location: text('location'), timeCommitment: text('timeCommitment'), benefits: text('benefits'),
      deadline: text('deadline') ? text('deadline') + ':00+07:00' : null,
      partnerIds: partnerIds.length > 0 ? partnerIds : null,
      budgetPlan: kind !== 'VolunteerOpening' && budgetPlan && budgetPlan.items.length > 0 ? budgetPlan : null,
    }
  }

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (saving.current || uploading || coverBusy) return
    const submitter = (event.nativeEvent as SubmitEvent).submitter
    const publish = submitter?.getAttribute('value') === 'publish'
    const content = values(event.currentTarget)
    if (!content.title) { setError(new Error('Please enter a post title.')); return }
    if (kind !== 'Article' && !project) { setError(new Error('Choose a campaign for this post.')); return }
    if (content.budgetPlan && content.budgetPlan.items.length > 0) {
      if (content.budgetPlan.items.some(item => !item.title.trim())) { setError(new Error('Enter a purpose title for every Use of Funds timeline item.')); return }
      const totalPct = content.budgetPlan.items.reduce((sum, item) => sum + (Number(item.percentage) || 0), 0)
      if (totalPct > 100.05) { setError(new Error('Planned Use of Funds percentages cannot exceed 100%.')); return }
    }
    if (publish && (!content.summary || !hasArticleContent(content.bodyHtml))) { setError(new Error('Add a summary and article body before publishing.')); return }
    saving.current = true
    setBusy(true); setError(null); setNotice('')
    try {
      const saved = await request<Post>('/api/admin/posts' + (row ? '/' + row.id : ''), {
        method: row ? 'PUT' : 'POST', body: JSON.stringify({ ...content, kind, programmeId: project ? Number(project) : null, publish, rowVersion: row?.rowVersion }),
      })
      const message = publish ? 'Post published.' : 'Draft saved.'
      setRow(saved); unsaved.markSaved(); setNotice(message)
      if (!row) navigate('/admin/posts/' + saved.id + '/edit', { replace: true, state: { postNotice: message } })
    } catch (failure) { setError(failure) }
    finally { saving.current = false; setBusy(false) }
  }

  async function upload(file: File | undefined) {
    if (!file || saving.current || coverUpload.current) return
    if (!['image/png', 'image/jpeg'].includes(file.type) || !file.size || file.size > 5 * 1024 * 1024) { setError(new Error('Choose a PNG or JPEG cover image up to 5 MB.')); return }
    const controller = new AbortController()
    coverUpload.current = controller
    setCoverBusy(true); setError(null)
    try { setCover(await uploadArticleImage(file, () => {}, controller.signal)); unsaved.onChange(); setNotice('') }
    catch (failure) { if (!controller.signal.aborted) setError(failure) }
    finally { if (!controller.signal.aborted) { setCoverBusy(false); coverUpload.current = null } }
  }

  async function close() {
    if (!row || saving.current || !window.confirm('Close this opening to new applications?')) return
    saving.current = true
    setBusy(true); setError(null)
    try {
      await request('/api/admin/posts/' + row.id + '/close', { method: 'PUT', body: JSON.stringify({ rowVersion: row.rowVersion }) })
      setRow(await request<Post>('/api/admin/posts/' + row.id))
      setNotice('Applications closed.')
    } catch (failure) { setError(failure) }
    finally { saving.current = false; setBusy(false) }
  }

  return <div className="post-editor-page"><Link className="post-editor-back" to={projectWorkspace}><ArrowLeft size={16} aria-hidden="true" />{project ? 'Campaign Posts' : 'All Posts'}</Link>
    <header className="post-editor-heading"><div className="post-editor-heading-icon"><FileText size={23} aria-hidden="true" /></div><div><h2>{row ? 'Edit Post' : 'Create Post'}</h2><p>Write your article, add images, and preview it before publishing.</p></div></header>
    {notice && <p className="post-editor-notice" role="status">{notice}</p>}
    <form className="editor-form workflow-post-editor post-rich-layout" ref={unsaved.ref} onChange={() => { unsaved.onChange(); setNotice('') }} onSubmit={save} aria-busy={busy}>
      <fieldset disabled={busy} className="post-editor-fields">
      <div className="completion-panel post-writing-panel">
        <label>Title<input name="title" required maxLength={150} defaultValue={entry?.title} placeholder="Post title" /></label>
        <label>Summary<textarea name="summary" maxLength={300} rows={3} defaultValue={entry?.summary} placeholder="A short summary for article cards…" /></label>
        <div className="post-body-heading"><h3>{kind === 'VolunteerOpening' ? 'Responsibilities and Role Details' : 'Article body'}</h3><span>Rich Text Editor</span></div>
        <CampaignRichEditor initialHtml={entry?.bodyHtml} legacy="" label="Article body" disabled={busy} onUploading={setUploading} onChange={draft => { setBody(draft.html); unsaved.onChange(); setNotice('') }} />
        {kind !== 'VolunteerOpening' && (
          <BudgetPlanEditor
            value={budgetPlan}
            currency="USD"
            disabled={busy}
            onChange={next => { setBudgetPlan(next); unsaved.onChange(); setNotice('') }}
          />
        )}
        {kind === 'VolunteerOpening' && <>
          <div className="post-body-heading"><h3>Volunteer Opening Details</h3></div>
          <label>Number of Openings<input name="openings" type="number" min="1" max="10000" defaultValue={entry?.openings || 1} /></label>
          <label>Requirements<textarea name="requirements" maxLength={5000} defaultValue={entry?.requirements} /></label>
          <label>Time Commitment<input name="timeCommitment" maxLength={300} defaultValue={entry?.timeCommitment} /></label>
          <label>Location or Participation Format<input name="location" maxLength={300} defaultValue={entry?.location} /></label>
          <label>Benefits (Optional)<textarea name="benefits" maxLength={2000} defaultValue={entry?.benefits} /></label>
          <label>Application Deadline (Vietnam Time)<input name="deadline" type="datetime-local" defaultValue={entry?.deadline ? new Date(Date.parse(entry.deadline) + 7 * 3600000).toISOString().slice(0, 16) : ''} /></label>
        </>}
      </div>
      <aside className="completion-panel post-publish-panel">
        <h3>Publishing</h3>
        <label>Post Type<select value={kind} disabled={!!row} onChange={e => setKind(e.target.value as Kind)}>
          <option value="Article">Article</option><option value="CampaignUpdate">Campaign Update</option><option value="VolunteerOpening">Volunteer Opening</option>
        </select></label>
        <DonationLookup kind="programmes" label="Campaign" selectedId={project} disabled={!!row} onChange={setProject} />
        {kind === 'Article' && <p className="post-editor-hint">Leave the campaign blank for a general article.</p>}
        <div className="post-partner-picker">
          <label>
            Supporting Partners
            <select
              value=""
              disabled={busy}
              onChange={event => {
                const picked = Number(event.target.value)
                if (picked && !partnerIds.includes(picked)) {
                  setPartnerIds(prev => [...prev, picked])
                  unsaved.onChange(); setNotice('')
                }
              }}
            >
              <option value="">Add a partner card…</option>
              {availablePartners.filter(p => !partnerIds.includes(p.id)).map(partner => (
                <option key={partner.id} value={partner.id}>{partner.name}</option>
              ))}
            </select>
          </label>
          {selectedPartners.length > 0 && (
            <div className="post-selected-partners">
              {selectedPartners.map(partner => (
                <span key={partner.id} className="post-selected-partner-tag">
                  <Handshake size={12} aria-hidden="true" />
                  <span>{partner.name}</span>
                  <button
                    type="button"
                    aria-label={`Remove ${partner.name}`}
                    disabled={busy}
                    onClick={() => {
                      setPartnerIds(prev => prev.filter(pid => pid !== partner.id))
                      unsaved.onChange(); setNotice('')
                    }}
                  >
                    <X size={12} aria-hidden="true" />
                  </button>
                </span>
              ))}
            </div>
          )}
          <p className="post-editor-hint">Selected partners display as cards inside the article.</p>
        </div>
        <label className="post-cover-input">Cover Image<input type="file" accept="image/png,image/jpeg" disabled={coverBusy} onChange={event => { void upload(event.target.files?.[0]); event.target.value = '' }} /></label>
        {coverBusy && <p role="status" className="post-editor-hint">Uploading cover image…</p>}
        {cover && <div className="post-cover-preview">{managedArticleImage(cover) ? <ArticlePicture src={cover} alt="Cover image preview" /> : <img src={publicImageUrl(cover)} alt="Cover image preview" />}<button className="button button-quiet" type="button" disabled={coverBusy} onClick={() => { setCover(''); unsaved.onChange(); setNotice('') }}>Remove Cover</button></div>}
        <p className="post-editor-hint">PNG/JPEG up to 5 MB. Insert article images directly in the editor.</p>
        <div className="post-publication-state"><span>Saved Status</span><strong>{row?.publishedAtUtc ? row.hasUnpublishedChanges ? 'Published · Draft changes' : 'Published' : row ? 'Draft' : 'Not saved'}</strong></div>
        <div className="post-editor-actions">
          <button className="button" type="submit" value="draft" disabled={busy || uploading || coverBusy}><Save size={16} aria-hidden="true" />{busy ? 'Saving…' : 'Save Draft'}</button>
          <button className="button" type="button" disabled={busy || uploading || coverBusy} onClick={() => { if (unsaved.ref.current) { setMobilePreview(false); setPreview(values(unsaved.ref.current)) } }}><Eye size={16} aria-hidden="true" />Preview</button>
          <button className="button button-primary" type="submit" value="publish" disabled={busy || uploading || coverBusy}><Send size={16} aria-hidden="true" />{row?.publishedAtUtc ? 'Update Post' : 'Publish'}</button>
        </div>
        {row?.publishedAtUtc && <Link to={row.publicPath} target="_blank" rel="noreferrer">View Published Post ↗</Link>}
        {row?.openingId && row.canApply && <button type="button" className="button" onClick={close} disabled={busy}>Close Applications</button>}
        <FormError error={error} />
      </aside>
      </fieldset>
    </form>
    {preview && <GalleryModal title="Preview Article" busy={false} onClose={() => setPreview(undefined)} className="post-preview-dialog">
      <div className="post-preview-toolbar"><p>Unpublished preview</p><div aria-label="Preview Size"><button type="button" aria-pressed={!mobilePreview} onClick={() => setMobilePreview(false)}><Monitor size={16} aria-hidden="true" />Desktop</button><button type="button" aria-pressed={mobilePreview} onClick={() => setMobilePreview(true)}><Smartphone size={16} aria-hidden="true" />Phone</button></div></div>
      <div className="post-preview-canvas"><div className="post-preview-page" data-mobile={mobilePreview}><PostArticle post={{ kind, programmeSlug: row?.programmeSlug || null, programmeTitle: row?.programmeTitle || null, canApply: false }} content={preview} partners={selectedPartners} showStatus={false} /></div></div>
    </GalleryModal>}
  </div>
}
