import { useEffect, useId, useRef } from 'react'
import type { ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { Search, X } from 'lucide-react'
import { useUiText } from '../locales/ui'
import './member-community.css'

export function MemberListFilter({ search, status, statuses, onApply, onClear, placeholder }: {
  search: string; status: string; statuses: Record<string, string>; onApply: (search: string, status: string) => void; onClear: () => void; placeholder: string;
}) {
  const t = useUiText()
  const id = useId()
  return <form className="member-list-filter" key={`${search}:${status}`} onSubmit={event => {
    event.preventDefault(); const fields = new FormData(event.currentTarget)
    onApply(String(fields.get('search') || ''), String(fields.get('status') || ''))
  }}>
    <div className="member-search"><Search size={17} aria-hidden="true" /><label className="sr-only" htmlFor={`${id}-search`}>Search</label><input id={`${id}-search`} type="search" name="search" maxLength={100} defaultValue={search} placeholder={placeholder} /><button type="submit">Search</button></div>
    <label className="sr-only" htmlFor={`${id}-status`}>Status</label><select id={`${id}-status`} name="status" defaultValue={status} onChange={event => {
      const form = event.currentTarget.form!
      onApply(String(new FormData(form).get('search') || ''), event.currentTarget.value)
    }}><option value="">All statuses</option>{Object.entries(statuses).map(([value, label]) => <option key={value} value={value}>{t(label)}</option>)}</select>
    {(search || status) && <button className="member-clear-filter" type="button" onClick={onClear}><X size={14} aria-hidden="true" />Clear filters</button>}
  </form>
}

export function MemberStatus({ status, label }: { status: string; label: string }) {
  return <span className="member-status" data-status={status}><span aria-hidden="true" />{label}</span>
}

export function MemberDate({ value }: { value: string | null }) {
  return value ? <time dateTime={value} title={new Date(value).toLocaleString('en-US')}>{new Date(value).toLocaleDateString('en-US', { day: '2-digit', month: 'short', year: 'numeric' })}</time> : null
}

export function MemberEmpty({ icon, title, children }: { icon: ReactNode; title: string; children: ReactNode }) {
  return <div className="member-empty"><span className="member-empty-icon" aria-hidden="true">{icon}</span><h3>{title}</h3><p>{children}</p></div>
}

export function MemberDialog({ title, description, busy, onClose, children }: { title: string; description: string; busy: boolean; onClose: () => void; children: ReactNode }) {
  const dialog = useRef<HTMLDialogElement>(null)
  const id = useId()
  useEffect(() => {
    const element = dialog.current!
    const previous = document.activeElement instanceof HTMLElement ? document.activeElement : null
    const overflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    if (typeof element.showModal === 'function') element.showModal(); else element.setAttribute('open', '')
    element.querySelector<HTMLElement>('[data-autofocus]')?.focus()
    return () => {
      document.body.style.overflow = overflow
      if (typeof element.close === 'function') element.close(); else element.removeAttribute('open')
      if (previous?.isConnected) previous.focus({ preventScroll: true })
    }
  }, [])
  return createPortal(<dialog ref={dialog} lang="en-US" className="member-dialog" aria-modal="true" aria-labelledby={`${id}-title`} aria-describedby={`${id}-description`} aria-busy={busy}
    onCancel={event => { event.preventDefault(); if (!busy) onClose() }}
    onKeyDown={event => {
      if (event.key === 'Escape') { event.preventDefault(); if (!busy) onClose() }
      if (event.key !== 'Tab') return
      const controls = [...event.currentTarget.querySelectorAll<HTMLElement>('button:not(:disabled), input:not(:disabled), select:not(:disabled), textarea:not(:disabled), a[href]')]
      const first = controls[0], last = controls.at(-1)
      if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last?.focus() }
      else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first?.focus() }
    }} onClick={event => {
      if (busy || event.target !== event.currentTarget) return
      const bounds = event.currentTarget.getBoundingClientRect()
      if (event.clientX < bounds.left || event.clientX > bounds.right || event.clientY < bounds.top || event.clientY > bounds.bottom) onClose()
    }}>
    <header className="member-dialog-heading"><div><h2 id={`${id}-title`}>{title}</h2><p id={`${id}-description`}>{description}</p></div><button type="button" className="member-icon-button" aria-label={`Close ${title.toLowerCase()}`} disabled={busy} onClick={onClose}><X size={20} aria-hidden="true" /></button></header>
    {children}
  </dialog>, document.body)
}

