import { useEffect, useRef, useState } from 'react'
import { ArrowDown, ArrowUp, Check, GripVertical, UploadCloud, X } from 'lucide-react'
import { request } from '../api/request'
import type { GalleryImage, ProgrammeChoice } from '../shared/community'
import { GalleryModal, GalleryProgrammeSelect } from './GalleryUi'
import { GalleryPhoto } from './GalleryPhoto'
import { allGalleryPages, orderedGallery } from './galleryData'

function moved<T>(rows: T[], from: number, to: number): T[] {
  if (from < 0 || to < 0 || from >= rows.length || to >= rows.length) return rows
  const next = [...rows]; const [row] = next.splice(from, 1); next.splice(to, 0, row); return next
}

export function GalleryArrangeModal({ programme, updateId, onChanged, onClose }: { programme: ProgrammeChoice; updateId?: number; onChanged: () => void; onClose: () => void }) {
  const [rows, setRows] = useState<GalleryImage[]>([])
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [revision, setRevision] = useState(0)
  const original = useRef(new Map<number, GalleryImage>())
  const dragging = useRef<number | null>(null)
  const controller = useRef<AbortController | null>(null)
  const path = `/api/admin/gallery?programmeId=${programme.id}${updateId ? `&programmeUpdateId=${updateId}` : ''}`
  useEffect(() => {
    const abort = new AbortController()
    setLoading(true); setError(''); setNotice('')
    allGalleryPages<GalleryImage>(path, abort.signal).then(items => {
      if (abort.signal.aborted) return
      original.current = new Map(items.map(row => [row.id, row])); setRows(orderedGallery(items)); setLoading(false)
    }).catch((failure: Error) => { if (!abort.signal.aborted) { setError(failure.message); setLoading(false) } })
    return () => abort.abort()
  }, [path, revision])
  useEffect(() => () => controller.current?.abort(), [])
  async function save() {
    setBusy(true); setError(''); setNotice('')
    const abort = new AbortController(); controller.current = abort
    let saved = 0
    try {
      const latest = await allGalleryPages<GalleryImage>(path, abort.signal)
      // Re-read before saving: retain current captions and refuse an outdated order.
      if (latest.length !== original.current.size || new Set(latest.map(row => row.id)).size !== original.current.size || latest.some(row => !original.current.has(row.id) || original.current.get(row.id)!.displayOrder !== row.displayOrder))
        throw new Error("The gallery changed. Reload it before reordering.")
      const current = new Map(latest.map(row => [row.id, row]))
      for (const [index, row] of rows.entries()) {
        const value = current.get(row.id)!
        if (value.displayOrder === index) continue
        const updated = await request<GalleryImage>(`/api/admin/gallery/${row.id}`, { method: 'PUT', signal: abort.signal, body: JSON.stringify({ caption: value.caption || '', displayOrder: index }) })
        original.current.set(row.id, updated); saved++
        setNotice(`Saved the order of ${saved} images…`)
      }
      onClose()
    } catch (failure) {
      if (!abort.signal.aborted) setError(`${saved ? `Saved ${saved} images. Some changes are still unsaved. ` : ''}${(failure as Error).message}`)
    } finally {
      if (!abort.signal.aborted) { setBusy(false); onChanged() }
    }
  }
  return <GalleryModal title="Reorder Images" busy={busy} onClose={onClose}>
    <div className="gallery-modal-body"><p className="gallery-organize-intro"><strong>{programme.title}</strong><span>Drag images or use the move buttons to set the order for all {rows.length} images in this gallery.</span></p>
      {loading && <p role="status" className="data-message">Loading the full gallery…</p>}
      <ol className="gallery-arrange-list">{!loading && rows.map((row, index) => <li key={row.id} draggable={!busy} onDragStart={event => { dragging.current = index; event.dataTransfer.setData('text/plain', String(row.id)); event.dataTransfer.effectAllowed = 'move' }} onDragEnd={() => { dragging.current = null }} onDragOver={event => { if (!busy) event.preventDefault() }} onDrop={event => { event.preventDefault(); if (!busy && dragging.current !== null) { setRows(value => moved(value, dragging.current!, index)); dragging.current = null } }}>
        <GripVertical size={17} aria-hidden="true" /><span className="gallery-arrange-number">{index + 1}</span><div className="gallery-arrange-thumbnail"><GalleryPhoto row={row} admin /></div><div className="gallery-arrange-description"><strong>{row.caption || row.updateTitle || row.programmeTitle}</strong><span>{row.updateTitle || "Campaign Images"}</span></div><div className="gallery-arrange-controls"><button type="button" aria-label={`Move image ${row.id} up`} disabled={busy || index === 0} onClick={() => setRows(value => moved(value, index, index - 1))}><ArrowUp size={16} /></button><button type="button" aria-label={`Move image ${row.id} down`} disabled={busy || index === rows.length - 1} onClick={() => setRows(value => moved(value, index, index + 1))}><ArrowDown size={16} /></button></div>
      </li>)}</ol>
      {error && <div role="alert" className="form-error"><p>{error}</p><button type="button" className="button" disabled={busy} onClick={() => setRevision(value => value + 1)}>Reload List</button></div>}{notice && <p role="status" className="data-message">{notice}</p>}
    </div><footer className="gallery-modal-footer"><button type="button" className="button button-outline" disabled={busy} onClick={onClose}>Cancel</button><button type="button" className="button button-primary" disabled={busy || loading || !rows.length} onClick={save}>{busy ? "Saving…" : "Save Order"}</button></footer>
  </GalleryModal>
}

type QueuedImage = { key: string; file: File; status: 'queued' | 'uploading' | 'done' | 'error'; error?: string }
function invalidFile(file: File) { return file.size === 0 || file.size > 5 * 1024 * 1024 || !['image/png', 'image/jpeg'].includes(file.type) }
function LocalThumbnail({ file }: { file: File }) {
  const [src, setSrc] = useState('')
  useEffect(() => {
    if (invalidFile(file)) return
    const url = URL.createObjectURL(file); setSrc(url)
    return () => URL.revokeObjectURL(url)
  }, [file])
  return src ? <img src={src} alt={file.name} /> : <UploadCloud size={22} aria-hidden="true" />
}

export function GalleryBatchModal({ preset, onChanged, onClose }: { preset: ProgrammeChoice | null; onChanged: () => void; onClose: () => void }) {
  const [programme, setProgramme] = useState(preset)
  const [files, setFiles] = useState<QueuedImage[]>([])
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const input = useRef<HTMLInputElement>(null)
  const orders = useRef(new Map<string, number>())
  const controller = useRef<AbortController | null>(null)
  const hasSaved = files.some(row => row.status === 'done')
  useEffect(() => () => controller.current?.abort(), [])
  function add(selected: FileList | File[]) {
    const incoming = Array.from(selected).map(file => ({ key: `${file.name}:${file.size}:${file.lastModified}`, file, status: 'queued' as const }))
    setFiles(previous => [...previous, ...incoming.filter((item, index) => !previous.some(row => row.key === item.key) && incoming.findIndex(row => row.key === item.key) === index)])
  }
  async function upload(form: HTMLFormElement) {
    if (!programme || busy || !files.length) return
    const fields = new FormData(form)
    const caption = String(fields.get('caption') || '')
    const abort = new AbortController(); controller.current = abort
    setBusy(true); setError('')
    let failed = false
    try {
      const existing = await allGalleryPages<GalleryImage>(`/api/admin/gallery?programmeId=${programme.id}`, abort.signal)
      let nextOrder = Math.max(existing.reduce((max, row) => Math.max(max, row.displayOrder), -1), ...orders.current.values()) + 1
      for (const row of files) if (!orders.current.has(row.key)) orders.current.set(row.key, nextOrder++)
      for (const row of files) {
        if (abort.signal.aborted) return
        if (row.status === 'done') continue
        const displayOrder = orders.current.get(row.key)!
        setFiles(previous => previous.map(item => item.key === row.key ? { ...item, status: 'uploading', error: undefined } : item))
        try {
          if (invalidFile(row.file)) throw new Error("Choose a valid PNG or JPEG up to 5 MB.")
          if (displayOrder > 2147483647) throw new Error("Reorder the gallery before uploading more images.")
          const body = new FormData(); body.set('file', row.file); body.set('programmeId', String(programme.id)); body.set('caption', caption); body.set('displayOrder', String(displayOrder))
          await request<GalleryImage>('/api/admin/gallery', { method: 'POST', body, signal: abort.signal })
          if (abort.signal.aborted) return
          setFiles(previous => previous.map(item => item.key === row.key ? { ...item, status: 'done', error: undefined } : item))
        } catch (failure) {
          if (abort.signal.aborted) return
          failed = true
          setFiles(previous => previous.map(item => item.key === row.key ? { ...item, status: 'error', error: (failure as Error).message } : item))
        }
      }
      if (!failed) onClose()
    } catch (failure) { if (!abort.signal.aborted) setError((failure as Error).message) }
    finally { if (!abort.signal.aborted) { setBusy(false); onChanged() } }
  }
  return <GalleryModal title="Upload Multiple Images" busy={busy} onClose={onClose}><form className="gallery-modal-form" onSubmit={event => { event.preventDefault(); void upload(event.currentTarget) }}><div className="gallery-modal-body"><fieldset disabled={busy} className="gallery-form-fields">
    <GalleryProgrammeSelect label="Campaign" selected={programme} onChange={value => { setProgramme(value); orders.current.clear() }} disabled={busy || hasSaved} />
    <p className="gallery-batch-note">Select multiple images and arrange them before uploading. Give-AID adds them to the end of the selected campaign gallery in that order.</p>
    <label className="gallery-batch-dropzone" onDragOver={event => event.preventDefault()} onDrop={event => { event.preventDefault(); if (!busy) add(event.dataTransfer.files) }}><UploadCloud size={24} aria-hidden="true" /><strong>Drop images here or browse</strong><small>Non-interlaced PNG or JPEG, up to 5 MB per image and 4,096 × 4,096 pixels</small><input ref={input} className="sr-only" type="file" aria-label="Choose Images" accept="image/png,image/jpeg" multiple onChange={event => { if (event.target.files) add(event.target.files); event.target.value = '' }} /></label>
    <ol className="gallery-upload-queue">{files.map((row, index) => <li key={row.key}><div className="gallery-queue-thumbnail"><LocalThumbnail file={row.file} /></div><div className="gallery-queue-description"><strong title={row.file.name}>{row.file.name}</strong><span>{(row.file.size / 1024).toLocaleString('en-US', { maximumFractionDigits: 1 })} KB · {row.status === 'done' ? "Uploaded" : row.status === 'uploading' ? "Loading…" : `Position ${index + 1}`}</span>{row.error && <p role="alert">{row.error}</p>}</div>{row.status === 'done' ? <Check size={18} className="gallery-queue-done" aria-label="Uploaded" /> : <div className="gallery-arrange-controls"><button type="button" aria-label={`Move ${row.file.name} up`} disabled={busy || index === 0 || hasSaved} onClick={() => setFiles(value => moved(value, index, index - 1))}><ArrowUp size={15} /></button><button type="button" aria-label={`Remove ${row.file.name}`} disabled={busy} onClick={() => setFiles(value => value.filter(item => item.key !== row.key))}><X size={15} /></button></div>}</li>)}</ol>
    <label>Shared Public Caption<textarea name="caption" maxLength={300} rows={2} placeholder="You can edit each caption after uploading." /></label>
    </fieldset>{error && <p role="alert" className="form-error">{error}</p>}{busy && <p role="status" className="data-message">Uploaded {files.filter(row => row.status === 'done').length}/{files.length} images…</p>}</div>
    <footer className="gallery-modal-footer"><button type="button" className="button button-outline" disabled={busy} onClick={onClose}>Close</button><button className="button button-primary" disabled={busy || !programme || !files.some(row => row.status !== 'done')}>{busy ? "Uploading…" : files.some(row => row.status === 'error') ? "Retry Failed Uploads" : `Upload ${files.filter(row => row.status !== 'done').length} images`}</button></footer>
  </form></GalleryModal>
}
