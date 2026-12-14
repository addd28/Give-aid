import { useUiText } from '../locales/ui'
import { useEffect, useId, useRef, useState } from 'react'
import type { KeyboardEventHandler, ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { ChevronDown, ImagePlus, Search, UploadCloud, X } from 'lucide-react'
import { useResource } from '../api/useResource'
import { DataState } from '../components/DataStates'
import type { PageResult } from '../shared/accounts'
import type { ProgrammeChoice } from '../shared/community'
import './gallery-admin.css'

export function GalleryModal({ title, busy, onClose, children, className = '', onKeyDown }: { title: string; busy: boolean; onClose: () => void; children: ReactNode; className?: string; onKeyDown?: KeyboardEventHandler<HTMLDialogElement> }) {
  const t = useUiText()
  const dialog = useRef<HTMLDialogElement>(null)
  const titleId = useId()
  useEffect(() => {
    const element = dialog.current!
    const previousFocus = document.activeElement instanceof HTMLElement ? document.activeElement : null
    const overflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    if (typeof element.showModal === 'function') element.showModal()
    else element.setAttribute('open', '')
    return () => {
      document.body.style.overflow = overflow
      if (typeof element.close === 'function') element.close()
      else element.removeAttribute('open')
      if (previousFocus?.isConnected) previousFocus.focus({ preventScroll: true })
    }
  }, [])
  function dismiss() { if (!busy) onClose() }
  return createPortal(<dialog ref={dialog} className={`gallery-modal ${className}`} lang="en-US" aria-labelledby={titleId} aria-modal="true" aria-busy={busy} onKeyDown={onKeyDown}
    onCancel={event => { event.preventDefault(); dismiss() }}
    onClick={event => {
      if (event.target !== event.currentTarget) return
      const bounds = event.currentTarget.getBoundingClientRect()
      if (event.clientX < bounds.left || event.clientX > bounds.right || event.clientY < bounds.top || event.clientY > bounds.bottom) dismiss()
    }}>
    <header className="gallery-modal-header"><div className="gallery-modal-icon"><ImagePlus size={22} aria-hidden="true" /></div><h2 id={titleId}>{title}</h2><button type="button" className="gallery-icon-button" aria-label={(t("Close ") + (title.toLowerCase()))} disabled={busy} onClick={dismiss}><X size={20} aria-hidden="true" /></button></header>
    {children}
  </dialog>, document.body)
}

export function GalleryProgrammeSelect({ selected, onChange, label, allowClear = false, disabled = false, admin = true }: {
  selected: ProgrammeChoice | null; onChange: (row: ProgrammeChoice | null) => void; label: string; allowClear?: boolean; disabled?: boolean; admin?: boolean;
}) {
  const t = useUiText()
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [open, setOpen] = useState(false)
  const [active, setActive] = useState(-1)
  const [choices, setChoices] = useState<ProgrammeChoice[]>([])
  const result = useResource<PageResult<ProgrammeChoice>>(`/api/${admin ? 'admin/' : ''}programmes?page=${page}&pageSize=6&search=${encodeURIComponent(search)}`)
  const root = useRef<HTMLDivElement>(null)
  const input = useRef<HTMLInputElement>(null)
  const id = useId()
  useEffect(() => {
    if (!result.data) return
    setChoices(previous => page === 1 ? result.data!.items : [...previous, ...result.data!.items.filter(row => !previous.some(item => item.id === row.id))])
  }, [result.data, page])
  useEffect(() => {
    if (!open) return
    function outside(event: PointerEvent) { if (!root.current?.contains(event.target as Node)) setOpen(false) }
    document.addEventListener('pointerdown', outside)
    return () => document.removeEventListener('pointerdown', outside)
  }, [open])
  useEffect(() => {
    if (open && active >= 0) document.getElementById(`${id}-option-${choices[active]?.id}`)?.scrollIntoView?.({ block: 'nearest' })
  }, [active, choices, id, open])
  function select(row: ProgrammeChoice | null) {
    onChange(row); setOpen(false); setActive(-1); setSearch(''); setPage(1)
  }
  return <div className="gallery-programme-select" ref={root} onBlur={event => { if (!event.currentTarget.contains(event.relatedTarget)) setOpen(false) }}>
    <label htmlFor={id}>{label}</label>
    <div className="gallery-select-control"><Search size={17} aria-hidden="true" />
      <input ref={input} id={id} role="combobox" aria-autocomplete="list" aria-expanded={open} aria-controls={`${id}-list`} aria-activedescendant={open && active >= 0 && choices[active] ? `${id}-option-${choices[active].id}` : undefined}
        type="text" autoComplete="off" maxLength={100} disabled={disabled} value={open ? search : selected?.title || ''} placeholder={allowClear ? t("All Campaigns") : t("Find and Choose a Campaign")}
        onFocus={() => { setOpen(true); setActive(-1) }} onClick={() => setOpen(true)}
        onChange={event => { setSearch(event.target.value); setPage(1); setChoices([]); setActive(-1); setOpen(true) }}
        onKeyDown={event => {
          if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
            event.preventDefault(); setOpen(true)
            setActive(value => event.key === 'ArrowDown' ? Math.min(value + 1, choices.length - 1) : value <= 0 ? choices.length - 1 : value - 1)
          } else if (event.key === 'Enter' && open) {
            event.preventDefault(); if (active >= 0 && choices[active]) select(choices[active])
          } else if (event.key === 'Escape' && open) { event.preventDefault(); event.stopPropagation(); setOpen(false); setActive(-1) }
          else if (event.key === 'Tab') setOpen(false)
        }} />
      {allowClear && selected ? <button type="button" className="gallery-select-clear" aria-label={t("Clear Campaign Filter")} disabled={disabled} onClick={() => select(null)}><X size={16} aria-hidden="true" /></button> : <ChevronDown size={16} aria-hidden="true" />}
    </div>
    {open && !disabled && <div className="gallery-select-dropdown">
      <div id={`${id}-list`} role="listbox" aria-label={label} className="gallery-select-options">
        {allowClear && !search && <button type="button" role="option" aria-selected={!selected} tabIndex={-1} onMouseDown={event => event.preventDefault()} onClick={() => select(null)}>{t("All Campaigns")}</button>}
        {choices.map((row, index) => <button type="button" role="option" id={`${id}-option-${row.id}`} key={row.id} aria-selected={selected?.id === row.id} data-active={active === index} tabIndex={-1} onMouseDown={event => event.preventDefault()} onClick={() => select(row)}>{row.title}</button>)}
      </div>
      <DataState {...result} />
      {!result.loading && !result.error && !choices.length && <p className="gallery-select-hint">{t("No matching campaigns.")}</p>}
      {result.data && choices.length < result.data.totalCount && <button type="button" className="gallery-select-more" onClick={() => { setPage(value => value + 1); input.current?.focus() }}>{t("Load More Campaigns")}</button>}
    </div>}
  </div>
}

export function GalleryFileInput({ disabled }: { disabled: boolean }) {
  const input = useRef<HTMLInputElement>(null)
  const [file, setFile] = useState<File | null>(null)
  const [preview, setPreview] = useState('')
  const [dragging, setDragging] = useState(false)
  const id = useId()
  useEffect(() => {
    if (!file || !['image/png', 'image/jpeg'].includes(file.type) || file.size > 5 * 1024 * 1024) { setPreview(''); return }
    const url = URL.createObjectURL(file)
    setPreview(url)
    return () => URL.revokeObjectURL(url)
  }, [file])
  return <div className="gallery-file-picker">
    <span className="gallery-field-label">Image File</span>
    <label htmlFor={id} className="gallery-dropzone" data-dragging={dragging} data-disabled={disabled}
      onDragOver={event => { event.preventDefault(); if (!disabled) setDragging(true) }}
      onDragLeave={event => { if (!event.currentTarget.contains(event.relatedTarget as Node | null)) setDragging(false) }}
      onDrop={event => {
        event.preventDefault(); setDragging(false)
        if (disabled || !input.current || !event.dataTransfer.files.length) return
        // Use the native file input so the existing multipart submit handler stays unchanged.
        input.current.files = event.dataTransfer.files
        setFile(input.current.files?.[0] || null)
      }}>
      <input ref={input} id={id} aria-label="Image File" className="sr-only" name="file" type="file" accept="image/png,image/jpeg" required disabled={disabled} onChange={event => setFile(event.target.files?.[0] || null)} />
      {preview ? <img className="gallery-file-preview" src={preview} alt="Selected Image Preview" /> : <><span className="gallery-dropzone-icon"><UploadCloud size={28} aria-hidden="true" /></span><strong>Drop an image here</strong><span>or <b>choose an image</b></span></>}
      <small>Non-interlaced PNG or JPEG, up to 5 MB and 4,096 × 4,096 pixels</small>
    </label>
    {file && <div className="gallery-selected-file"><div><strong title={file.name}>{file.name}</strong><span>{file.size < 1024 * 1024 ? `${(file.size / 1024).toLocaleString('en-US', { maximumFractionDigits: 1 })} KB` : `${(file.size / (1024 * 1024)).toLocaleString('en-US', { maximumFractionDigits: 2 })} MB`}</span></div>
      <button type="button" disabled={disabled} onClick={() => input.current?.click()}>Replace Image</button><button type="button" disabled={disabled} onClick={() => { if (input.current) input.current.value = ''; setFile(null) }}>Remove Selected Image</button>
    </div>}
  </div>
}
