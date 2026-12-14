import { useEffect, useRef, useState } from 'react'
import { Download, ExternalLink, Eye, FileText, X } from 'lucide-react'
import { ApiError, request } from '../api/request'

export function FieldError({ error, name }: { error: unknown; name: string }) {
  if (!(error instanceof ApiError)) return null
  const messages = Object.entries(error.fields).filter(([key]) => key.split('.').at(-1)?.toLowerCase() === name.toLowerCase()).flatMap(([, value]) => value)
  return messages.length ? <small className="field-error" role="alert">{messages.join(' ')}</small> : null
}

export function FormError({ error }: { error: unknown }) {
  return error ? <p className="form-error" role="alert">{error instanceof Error ? error.message : String(error)}</p> : null
}

export function FileButton({ path, label, name = 'document.pdf' }: { path: string; label: string; name?: string }) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<unknown>(null)
  async function download() {
    setBusy(true); setError(null)
    try {
      const blob = await request<Blob>(path, { headers: { Accept: 'application/pdf,image/png,image/jpeg' } }, 'blob')
      const url = URL.createObjectURL(blob), a = document.createElement('a')
      a.href = url; a.download = name; a.click(); setTimeout(() => URL.revokeObjectURL(url), 10000)
    } catch (e) { setError(e) } finally { setBusy(false) }
  }
  return (
    <>
      <button type="button" className="button button-outline" disabled={busy} onClick={download}>
        <Download size={14} aria-hidden="true" />
        {busy ? '…' : label}
      </button>
      <FormError error={error} />
    </>
  )
}

export function PdfViewer({ path, label }: { path: string; label: string }) {
  const [url, setUrl] = useState('')
  const [error, setError] = useState<unknown>(null)
  const [busy, setBusy] = useState(false)
  const dialog = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    const el = dialog.current
    if (url && el && !el.open) {
      if (typeof el.showModal === 'function') el.showModal()
      else el.setAttribute('open', '')
    }
    return () => { if (url) URL.revokeObjectURL(url) }
  }, [url])

  async function open() {
    setBusy(true); setError(null)
    try {
      const raw = await request<Blob>(path, { headers: { Accept: 'application/pdf' } }, 'blob')
      const pdfBlob = raw.type === 'application/pdf' ? raw : new Blob([raw], { type: 'application/pdf' })
      setUrl(URL.createObjectURL(pdfBlob))
    } catch (e) { setError(e) } finally { setBusy(false) }
  }

  function close() {
    dialog.current?.close()
    setUrl('')
  }

  return (
    <>
      <button className="button button-primary" type="button" disabled={busy} onClick={open}>
        <Eye size={14} aria-hidden="true" />
        {busy ? 'Loading…' : label}
      </button>
      <FormError error={error} />
      {url && (
        <dialog
          className="cv-preview"
          ref={dialog}
          onClose={() => setUrl('')}
          onClick={event => { if (event.target === event.currentTarget) close() }}
        >
          <div className="cv-preview-shell">
            <header className="cv-preview-header">
              <div className="cv-preview-title">
                <FileText size={17} aria-hidden="true" />
                <h3>CV Preview</h3>
              </div>
              <div className="cv-preview-actions">
                <a className="button button-outline" href={url} target="_blank" rel="noopener noreferrer">
                  <ExternalLink size={14} aria-hidden="true" /> Open in New Tab
                </a>
                <FileButton path={path} label="Download PDF" name="cv.pdf" />
                <button className="button button-outline cv-preview-close" type="button" onClick={close}>
                  <X size={15} aria-hidden="true" /> Close
                </button>
              </div>
            </header>
            <div className="cv-preview-body">
              <iframe title="Private PDF CV" src={url} className="cv-preview-frame" />
            </div>
          </div>
        </dialog>
      )}
    </>
  )
}

export type { CheckoutInfo } from './values'
