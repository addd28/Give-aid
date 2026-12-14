import { useEffect, useId, useRef, useState } from 'react'
import { ImagePlus, Upload, X } from 'lucide-react'
import { apiBaseUrl } from '../api/client'
import { request } from '../api/request'
import './cover-image-picker.css'

export type CoverImageSelection = { file: File | null; url: string | null }

function managedPath(url: string) {
  const path = url.startsWith(`${apiBaseUrl}/`) ? url.slice(apiBaseUrl.length) : url
  return /^\/api\/media\/[a-f0-9]{32}\.(png|jpg)$/i.test(path) ? path : null
}

export function CoverPreview({ selection }: { selection: CoverImageSelection }) {
  const source = selection.file || selection.url
  const [preview, setPreview] = useState<{ source: File | string; url: string } | null>(null)
  const [failed, setFailed] = useState<File | string | null>(null)
  useEffect(() => {
    if (!source) return
    const controller = new AbortController()
    let objectUrl = ''
    if (source instanceof File) {
      objectUrl = URL.createObjectURL(source)
      setPreview({ source, url: objectUrl })
    } else {
      const path = managedPath(source)
      if (path) request<Blob>(path, { signal: controller.signal }, 'blob').then(blob => {
        if (controller.signal.aborted) return
        objectUrl = URL.createObjectURL(blob)
        setPreview({ source, url: objectUrl })
      }).catch(() => { if (!controller.signal.aborted) setFailed(source) })
    }
    return () => { controller.abort(); if (objectUrl) URL.revokeObjectURL(objectUrl) }
  }, [source])
  if (!source) return null
  const src = typeof source === 'string' && !managedPath(source) ? source : preview?.source === source ? preview.url : undefined
  if (failed === source) return <p className="cover-image-unavailable">The cover image is unavailable. Choose another image.</p>
  return src ? <img src={src} alt="Cover image preview" onError={() => setFailed(source)} /> : <p className="cover-image-unavailable" role="status">Loading cover image…</p>
}

export function CoverImagePicker({ value, disabled, onChange }: { value: CoverImageSelection; disabled: boolean; onChange: (value: CoverImageSelection) => void }) {
  const input = useRef<HTMLInputElement>(null)
  const id = useId()
  const [error, setError] = useState('')
  const hasImage = Boolean(value.file || value.url)
  return <section className="cover-image-picker" aria-labelledby={`${id}-label`}>
    <span id={`${id}-label`} className="cover-image-label">Cover Image</span>
    <input ref={input} id={id} className="cover-image-input" type="file" accept="image/png,image/jpeg" aria-label="Choose Cover Image" aria-describedby={`${id}-hint${error ? ` ${id}-error` : ''}`} disabled={disabled}
      onChange={event => {
        const file = event.target.files?.[0]
        if (!file) return
        if (!['image/png', 'image/jpeg'].includes(file.type) || !file.size || file.size > 5 * 1024 * 1024) {
          setError("Choose a PNG or JPEG up to 5 MB.")
          event.target.value = ''
          return
        }
        setError(''); onChange({ file, url: null })
      }} />
    <div className={`cover-image-frame${hasImage ? ' has-image' : ''}`}>
      {hasImage ? <CoverPreview selection={value} /> : <><ImagePlus size={32} aria-hidden="true" /><span>Add a campaign cover image</span></>}
    </div>
    <div className="cover-image-actions">
      <button type="button" className="button" disabled={disabled} onClick={() => input.current?.click()}><Upload size={16} aria-hidden="true" />{hasImage ? "Replace Image" : "Choose Image"}</button>
      {hasImage && <button type="button" className="button button-quiet" disabled={disabled} onClick={() => { if (input.current) input.current.value = ''; setError(''); onChange({ file: null, url: null }) }}><X size={16} aria-hidden="true" />Remove Image</button>}
    </div>
    {value.file && <p className="cover-image-filename" title={value.file.name}>{value.file.name}</p>}
    <p id={`${id}-hint`} className="field-hint">PNG or JPEG, up to 5 MB and 4,096 × 4,096 px. The image uploads when you save the campaign.</p>
    {error && <p id={`${id}-error`} className="form-error" role="alert">{error}</p>}
  </section>
}
