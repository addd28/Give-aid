import { useUiText } from '../locales/ui'
import { lazy, Suspense, useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { Eye, Filter, ImagePlus, ListOrdered, Pencil, Plus, Trash2, UploadCloud } from 'lucide-react'
import { publicImageUrl } from '../api/client'
import { request } from '../api/request'
import { useResource } from '../api/useResource'
import { DataState, Pagination } from '../components/DataStates'
import type { PageResult } from '../shared/accounts'
import type { GalleryImage, ProgrammeChoice } from '../shared/community'
import type { Programme, ProgrammeUpdate } from '../shared/website'
import { GalleryFileInput, GalleryModal, GalleryProgrammeSelect } from './GalleryUi'
import { useCommunityAction } from './useCommunityAction'
import { GalleryLightbox, PublicGalleryGrid } from './PublicGallery'
import type { GalleryLightboxImage } from './PublicGallery'
import { allGalleryPages, orderedGallery } from './galleryData'
import { GalleryPhoto } from './GalleryPhoto'
const LazyArrange = lazy(() => import('./GalleryOrganize').then(module => ({ default: module.GalleryArrangeModal })))
const LazyBatch = lazy(() => import('./GalleryOrganize').then(module => ({ default: module.GalleryBatchModal })))
const GalleryArrangeModal = (props: React.ComponentProps<typeof LazyArrange>) => <Suspense fallback={<DataState loading retry={() => {}} />}><LazyArrange {...props} /></Suspense>
const GalleryBatchModal = (props: React.ComponentProps<typeof LazyBatch>) => <Suspense fallback={<DataState loading retry={() => {}} />}><LazyBatch {...props} /></Suspense>
import './gallery-admin.css'

export function GalleryPage() {
  const t = useUiText()
  const [programme, setProgramme] = useState<ProgrammeChoice | null>(null)
  return <section className="page-width content-page public-gallery-page"><header className="public-gallery-heading"><div><p className="eyebrow">{t("GIVE-AID MOMENTS")}</p><h1>{t("Every photo tells a story.")}</h1><p>{t("Explore campaign activities. Select a photo to see the full picture and read its story.")}</p></div><GalleryProgrammeSelect admin={false} label={t("Explore by Campaign")} selected={programme} onChange={setProgramme} allowClear /></header><GalleryFeed key={programme?.id || 'all'} programmeId={programme?.id} /></section>
}
export function ProgrammeGallery({ programmeId, coverImageUrl, campaignTitle, campaign, featured = false }: { programmeId: number; coverImageUrl?: string | null; campaignTitle?: string; campaign?: Programme; featured?: boolean }) {
  return <section className={featured ? 'campaign-gallery' : 'related-programmes'} aria-label="Campaign photos">{!featured && <h2>Campaign Photos</h2>}<GalleryFeed programmeId={programmeId} featured={featured} coverImageUrl={coverImageUrl} campaignTitle={campaignTitle} campaign={campaign} /></section>
}
function GalleryFeed({ programmeId, updateId, admin = false, onChanged, onEdit, onPreview, onFilterProgramme, onTotalCount, featured = false, coverImageUrl, campaignTitle, campaign }: { programmeId?: number; updateId?: number; admin?: boolean; onChanged?: () => void; onEdit?: (row: GalleryImage) => void; onPreview?: (row: GalleryImage) => void; onFilterProgramme?: (row: GalleryImage) => void; onTotalCount?: (value: number | undefined) => void; featured?: boolean; coverImageUrl?: string | null; campaignTitle?: string; campaign?: Programme }) {
  const t = useUiText()
  const [page, setPage] = useState(1)
  const result = useResource<PageResult<GalleryImage>>(`/api/${admin ? 'admin/' : ''}gallery?page=${page}&pageSize=12${programmeId ? `&programmeId=${programmeId}` : ''}${updateId ? `&programmeUpdateId=${updateId}` : ''}`)
  useEffect(() => { onTotalCount?.(result.data?.totalCount) }, [onTotalCount, result.data?.totalCount])
  if (featured) {
    const sources: GalleryLightboxImage[] = [...(coverImageUrl ? [{ src: publicImageUrl(coverImageUrl)!, caption: campaignTitle || 'Campaign cover', campaign }] : []), ...orderedGallery(result.data?.items || []).map(row => ({ src: publicImageUrl(row.imageUrl)!, caption: row.caption || row.updateTitle || row.programmeTitle, row, campaign }))]
    // Managed covers may also belong to the gallery; show them once and retain their credit caption.
    const images = [...new Map(sources.map(image => [image.src, image])).values()]
    return <><GalleryPreview key={`${programmeId}:${page}`} images={images} loading={result.loading} /><DataState {...result} loading={false} english />{result.data && result.data.totalCount > 12 && <Pagination english page={page} totalCount={result.data.totalCount} pageSize={12} onChange={setPage} />}</>
  }
  return <><DataState {...result} english={!admin} />{result.data && <>{!result.data.items.length && (admin ? <div className="admin-gallery-empty"><ImagePlus size={32} aria-hidden="true" /><h3>{t("No photos yet.")}</h3><p>{t("Choose another campaign or upload the first photo.")}</p></div> : <p className="data-message">{t("No public photos for this selection yet.")}</p>)}{admin ? <div className="admin-gallery-grid">{orderedGallery(result.data.items).map(row => <GalleryCard key={row.id} row={row} admin={admin} onChanged={onChanged || result.retry} onEdit={onEdit} onPreview={onPreview} onFilterProgramme={onFilterProgramme} filtered={Boolean(programmeId)} />)}</div> : <PublicGalleryGrid items={result.data.items} />}<Pagination english={!admin} page={page} totalCount={result.data.totalCount} pageSize={12} onChange={setPage} /></>}</>
}
function GalleryPreview({ images, loading }: { images: GalleryLightboxImage[]; loading: boolean }) {
  const t = useUiText()
  const [selected, setSelected] = useState(0)
  const [expanded, setExpanded] = useState(false)
  const image = images[selected] || images[0]
  if (!image) return loading ? <div className="campaign-gallery-loading" role="status" aria-label="Loading campaign photos" /> : <div className="campaign-gallery-empty">No campaign images have been published yet.</div>
  return <><figure className="campaign-gallery-main"><button type="button" className="campaign-gallery-expand" aria-label={(t("View photo and story: ") + (image.caption))} onClick={() => setExpanded(true)}><img src={image.src} alt={image.caption} referrerPolicy="no-referrer" /><span>{t("View Photo and Story ↗")}</span></button><figcaption>{image.caption}</figcaption></figure>{images.length > 1 && <div className="campaign-gallery-thumbnails" aria-label="Choose campaign photo">{images.map((item, index) => <button key={`${item.src}:${index}`} type="button" aria-label={`Show photo ${index + 1}: ${item.caption}`} aria-pressed={selected === index} onClick={() => setSelected(index)}><img src={item.src} alt="" loading="lazy" referrerPolicy="no-referrer" /></button>)}</div>}{loading && <p role="status" className="data-message">Loading additional campaign photos…</p>}{expanded && <GalleryLightbox images={images} initial={selected} onClose={() => setExpanded(false)} />}</>
}
function GalleryCard({ row, admin, onChanged, onEdit, onPreview, onFilterProgramme, filtered = false }: { row: GalleryImage; admin: boolean; onChanged: () => void; onEdit?: (row: GalleryImage) => void; onPreview?: (row: GalleryImage) => void; onFilterProgramme?: (row: GalleryImage) => void; filtered?: boolean }) {
  const action = useCommunityAction()
  const [confirmDelete, setConfirmDelete] = useState(false)
  return <figure className={admin ? 'admin-gallery-card' : 'gallery-card'} aria-label={`Photo ${row.id}`}>
    {admin ? (
      <div className="admin-gallery-photo">
        <button
          type="button"
          className="admin-gallery-photo-trigger"
          aria-label={`Preview Image ${row.id}`}
          onClick={() => onPreview?.(row)}
        >
          <GalleryPhoto row={row} admin={admin} />
          <span className="admin-gallery-zoom" aria-hidden="true"><Eye size={13} /> Preview</span>
        </button>
        <span className="admin-gallery-order">Order {row.displayOrder}</span>
      </div>
    ) : <GalleryPhoto row={row} admin={admin} />}
    <figcaption>
      {admin && !filtered && row.programmeId && onFilterProgramme ? (
        <button
          type="button"
          className="admin-gallery-campaign-btn"
          title={`Filter gallery by ${row.programmeTitle}`}
          onClick={() => onFilterProgramme(row)}
        >
          <strong>{row.programmeTitle}</strong>
          <Filter size={12} aria-hidden="true" />
        </button>
      ) : (
        <strong title={row.programmeTitle}>{row.programmeTitle}</strong>
      )}
      {row.updateTitle && <p className={admin ? 'admin-gallery-update' : undefined} title={row.updateTitle}>{row.updateTitle}</p>}
      {row.caption ? <p className={admin ? 'admin-gallery-caption' : undefined} title={row.caption}>{row.caption}</p> : admin && <p className="admin-gallery-caption admin-gallery-caption--empty">No caption added yet.</p>}
    </figcaption>
    {admin && <><div className="admin-gallery-actions"><button type="button" className="gallery-card-edit" aria-label={`Edit Image ${row.id}`} disabled={action.busy} onClick={() => onEdit?.(row)}><Pencil size={14} aria-hidden="true" /> Edit</button>
      {!confirmDelete && <button type="button" className="gallery-card-delete" aria-label={`Delete Image ${row.id}`} disabled={action.busy} onClick={() => setConfirmDelete(true)}><Trash2 size={14} aria-hidden="true" /> Delete</button>}</div>
      {confirmDelete && <div className="admin-gallery-delete-confirm"><p>Delete this image from the gallery?</p><div><button className="button button-danger" disabled={action.busy} onClick={() => action.run(() => request(`/api/admin/gallery/${row.id}`, { method: 'DELETE' }), onChanged)}>Confirm Image Deletion {row.id}</button><button className="button button-quiet" disabled={action.busy} onClick={() => setConfirmDelete(false)}>Keep Image</button></div></div>}
      {action.notice && <p role="status" className="data-message">{action.notice}</p>}</>}
  </figure>
}

function GalleryPhotoPreviewModal({ row, onEdit, onClose }: { row: GalleryImage; onEdit: () => void; onClose: () => void }) {
  return (
    <GalleryModal title="Photo Preview" busy={false} onClose={onClose}>
      <div className="gallery-modal-body gallery-preview-modal-body">
        <div className="gallery-preview-stage">
          <GalleryPhoto row={row} admin />
        </div>
        <div className="gallery-preview-meta">
          <div className="gallery-preview-head">
            <strong>{row.programmeTitle}</strong>
            <span className="admin-gallery-count">Order {row.displayOrder}</span>
          </div>
          {row.updateTitle && <p className="admin-gallery-update">{row.updateTitle}</p>}
          <p className="gallery-preview-caption">{row.caption || 'No public caption added yet.'}</p>
        </div>
      </div>
      <footer className="gallery-modal-footer">
        <button type="button" className="button button-outline" onClick={onClose}>Close</button>
        <button type="button" className="button button-primary" onClick={onEdit}><Pencil size={14} aria-hidden="true" /> Edit Details</button>
      </footer>
    </GalleryModal>
  )
}
function GalleryEditModal({ row, onChanged, onClose }: { row: GalleryImage; onChanged: () => void; onClose: () => void }) {
  const action = useCommunityAction()
  return <GalleryModal title="Edit Image" busy={action.busy} onClose={onClose}>
    <form className="gallery-modal-form" onSubmit={async event => {
      event.preventDefault(); const fields = new FormData(event.currentTarget)
      if (await action.run(() => request(`/api/admin/gallery/${row.id}`, { method: 'PUT', body: JSON.stringify({ caption: String(fields.get('caption') || ''), displayOrder: Number(fields.get('displayOrder')) }) }), onChanged)) onClose()
    }}><div className="gallery-modal-body"><div className="gallery-edit-preview"><GalleryPhoto row={row} admin /><strong>{row.programmeTitle}</strong>{row.updateTitle && <span>{row.updateTitle}</span>}</div>
      <fieldset disabled={action.busy} className="gallery-form-fields"><label>Caption {row.id} · Public<textarea name="caption" maxLength={300} defaultValue={row.caption || ''} rows={3} /></label><label className="gallery-order-field">Image Order {row.id}<input name="displayOrder" type="number" min={0} max={2147483647} required defaultValue={row.displayOrder} /></label></fieldset>
      {action.notice && <p role="status" className="form-error">{action.notice}</p>}
    </div><footer className="gallery-modal-footer"><button type="button" className="button button-outline" disabled={action.busy} onClick={onClose}>Cancel</button><button className="button button-primary" aria-label={`Save Image ${row.id}`} disabled={action.busy}>{action.busy ? "Saving…" : "Save Changes"}</button></footer></form>
  </GalleryModal>
}
export function AdminGalleryPage() {
  const [params] = useSearchParams()
  const programmeId = Number(params.get('programme'))
  return programmeId > 0 && Number.isInteger(programmeId) ? <PresetGallery key={programmeId} id={programmeId} /> : <GalleryManager />
}
function PresetGallery({ id }: { id: number }) {
  const result = useResource<ProgrammeChoice>(`/api/admin/programmes/${id}`)
  return <><DataState {...result} />{result.data && <GalleryManager preset={result.data} />}</>
}
function GalleryManager({ preset }: { preset?: ProgrammeChoice }) {
  const [programme, setProgramme] = useState<ProgrammeChoice | null>(preset || null)
  const [mode, setMode] = useState<'programme' | 'update'>('programme')
  const [update, setUpdate] = useState<ProgrammeUpdate | null>(null)
  const [revision, setRevision] = useState(0)
  const [error, setError] = useState('')
  const action = useCommunityAction()
  const [uploadOpen, setUploadOpen] = useState(false)
  const [uploadAttempted, setUploadAttempted] = useState(false)
  const [editing, setEditing] = useState<GalleryImage | null>(null)
  const [previewing, setPreviewing] = useState<GalleryImage | null>(null)
  const [totalCount, setTotalCount] = useState<number | undefined>()
  const [batchOpen, setBatchOpen] = useState(false)
  const [arrangeOpen, setArrangeOpen] = useState(false)
  const [automaticOrder, setAutomaticOrder] = useState(true)
  function refresh() { setRevision(value => value + 1) }
  return <section className="admin-gallery-manager" aria-label="Manage Gallery">
    <header className="admin-list-heading admin-gallery-header">
      <div>
        <h2 className="admin-gallery-title">
          Saved Images
          {totalCount !== undefined && <span className="admin-gallery-count">{totalCount}</span>}
        </h2>
        <p>Upload campaign photos, edit public captions, and arrange gallery order per campaign.</p>
      </div>
      <div className="admin-gallery-header-actions">
        <button type="button" className="button button-outline" onClick={() => setBatchOpen(true)}>
          <UploadCloud size={16} aria-hidden="true" /> Upload Multiple Images
        </button>
        <button type="button" className="button button-primary" onClick={() => { setError(''); setUploadAttempted(false); setAutomaticOrder(true); setUploadOpen(true) }}>
          <Plus size={16} aria-hidden="true" /> Upload Image
        </button>
      </div>
    </header>

    <div className="admin-gallery-toolbar">
      <div className="admin-gallery-toolbar-left">
        <GalleryProgrammeSelect label="Filter by Campaign" selected={programme} onChange={row => { setProgramme(row); setUpdate(null) }} allowClear />
        {!programme && <span className="gallery-reorder-hint">Select a campaign to enable reordering</span>}
      </div>
      <div className="admin-gallery-toolbar-actions">
        <button
          type="button"
          className={`button button-outline${programme && totalCount !== 0 ? ' gallery-reorder-ready' : ''}`}
          disabled={!programme || totalCount === 0}
          title={!programme ? 'Select a Campaign to Reorder Images' : 'Reorder This Gallery'}
          onClick={() => setArrangeOpen(true)}
        >
          <ListOrdered size={16} aria-hidden="true" /> Reorder Images
        </button>
      </div>
    </div>
    {!uploadOpen && action.notice && <p role="status" className="data-message">{action.notice}</p>}
    <GalleryFeed
      key={`${revision}:${programme?.id}:${mode}:${update?.id}`}
      admin
      programmeId={programme?.id}
      updateId={mode === 'update' ? update?.id : undefined}
      onChanged={refresh}
      onEdit={setEditing}
      onPreview={setPreviewing}
      onFilterProgramme={row => {
        if (row.programmeId) {
          setProgramme({ id: row.programmeId, title: row.programmeTitle, slug: '', status: 'Ongoing', endsAtUtc: '' })
          setUpdate(null)
        }
      }}
      onTotalCount={setTotalCount}
    />
    {uploadOpen && <GalleryModal title="Upload Image" busy={action.busy} onClose={() => setUploadOpen(false)}>
    <form className="gallery-modal-form" onSubmit={async event => {
      event.preventDefault(); setError(''); setUploadAttempted(true); if (!programme || mode === 'update' && !update) return
      const form = event.currentTarget; const fields = new FormData(form); const file = (form.elements.namedItem('file') as HTMLInputElement).files?.[0]
      if (!(file instanceof File) || file.size === 0 || file.size > 5 * 1024 * 1024 || !['image/png', 'image/jpeg'].includes(file.type)) { setError("Choose a valid PNG or JPEG up to 5 MB."); return }
      fields.set('file', file)
      fields.set(mode === 'programme' ? 'programmeId' : 'programmeUpdateId', String(mode === 'programme' ? programme.id : update!.id))
      if (await action.run(async () => {
        if (automaticOrder) {
          const photos = await allGalleryPages<GalleryImage>(`/api/admin/gallery?programmeId=${programme.id}`)
          const next = photos.reduce((max, row) => Math.max(max, row.displayOrder), -1) + 1
          if (next > 2147483647) throw new Error("Reorder the gallery before uploading more images.")
          fields.set('displayOrder', String(next))
        }
        return request('/api/admin/gallery', { method: 'POST', body: fields })
      }, refresh)) { form.reset(); setUploadOpen(false) }
    }}><div className="gallery-modal-body"><fieldset className="gallery-form-fields" disabled={action.busy}>
      <GalleryProgrammeSelect label="Choose a Campaign" selected={programme} onChange={row => { setProgramme(row); setUpdate(null) }} disabled={action.busy} />
      <details className="gallery-attachment-options"><summary>{mode === 'update' ? `Update: ${update?.title || "None selected"}` : "Add Image to Campaign"}</summary><label>Attach Image To<select value={mode} onChange={event => { setMode(event.target.value as typeof mode); setUpdate(null) }}><option value="programme">Projects</option><option value="update">Campaign Update</option></select></label>
        {mode === 'update' && programme && <UpdatePicker key={programme.id} programmeId={programme.id} selected={update} onChange={setUpdate} />}
        <p>Images for draft updates are visible to authorized administrators.</p>
        <p>Opening an image displays its campaign or linked update.</p>
      </details>
      <GalleryFileInput disabled={action.busy} />
      <label>Public Caption<textarea name="caption" maxLength={300} rows={3} placeholder="Describe the moment in this image…" /></label>
      <label className="gallery-auto-order"><input type="checkbox" checked={automaticOrder} onChange={event => setAutomaticOrder(event.target.checked)} /> Add to End of Gallery</label>
      <div className="gallery-order-row"><label className="gallery-order-field">Display order<input name="displayOrder" type="number" min={0} max={2147483647} defaultValue={0} disabled={automaticOrder} required /></label><span>{automaticOrder ? "Give-AID assigns the order when you upload the image." : "Lower numbers appear first."}</span></div>
    </fieldset>{error && <p role="alert" className="form-error">{error}</p>}{uploadAttempted && action.notice && <p role="status" className="form-error">{action.notice}</p>}</div>
      <footer className="gallery-modal-footer"><button type="button" className="button button-outline" disabled={action.busy} onClick={() => setUploadOpen(false)}>Cancel</button><button className="button button-primary" disabled={action.busy || !programme || mode === 'update' && !update}><ImagePlus size={17} aria-hidden="true" />{action.busy ? "Uploading…" : "Upload Image"}</button></footer></form>
    </GalleryModal>}
    {previewing && <GalleryPhotoPreviewModal row={previewing} onClose={() => setPreviewing(null)} onEdit={() => { const row = previewing; setPreviewing(null); setEditing(row) }} />}
    {editing && <GalleryEditModal row={editing} onChanged={refresh} onClose={() => setEditing(null)} />}
    {batchOpen && <GalleryBatchModal preset={programme} onChanged={refresh} onClose={() => setBatchOpen(false)} />}
    {arrangeOpen && programme && <GalleryArrangeModal programme={programme} updateId={mode === 'update' ? update?.id : undefined} onChanged={refresh} onClose={() => setArrangeOpen(false)} />}
  </section>
}
function UpdatePicker({ programmeId, selected, onChange }: { programmeId: number; selected: ProgrammeUpdate | null; onChange: (row: ProgrammeUpdate) => void }) {
  const [page, setPage] = useState(1)
  const result = useResource<PageResult<ProgrammeUpdate>>(`/api/admin/programmes/${programmeId}/updates?page=${page}&pageSize=12`)
  return <section className="community-picker"><h4>Choose Update</h4><DataState {...result} />{result.data && <>{!result.data.items.length && <p className="data-message">This campaign has no updates.</p>}<div className="target-grid">{result.data.items.map(row => <button type="button" className="target-choice" key={row.id} aria-pressed={selected?.id === row.id} onClick={() => onChange(row)}>{row.title} · {row.isPublished ? "Published" : "Draft"}</button>)}</div><Pagination page={page} totalCount={result.data.totalCount} pageSize={12} onChange={setPage} /></>}</section>
}
