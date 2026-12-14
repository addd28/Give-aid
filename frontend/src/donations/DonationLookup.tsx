import { useEffect, useId, useRef, useState } from 'react'
import { ChevronDown, Search, X } from 'lucide-react'
import { useResource } from '../api/useResource'
import { request } from '../api/request'
import type { PageResult } from '../shared/accounts'
import { DataState } from '../components/DataStates'
import './donation-lookup.css'

type Choice = { id: number; name?: string; title?: string }
export function DonationLookup({ kind, label, selectedId, onChange, disabled = false }: { kind: 'causes' | 'ngos' | 'programmes'; label: string; selectedId: string; onChange: (id: string) => void; disabled?: boolean }) {
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [open, setOpen] = useState(false)
  const [choices, setChoices] = useState<Choice[]>([])
  const [selected, setSelected] = useState<Choice | null>(null)
  const [active, setActive] = useState(-1)
  const id = useId()
  const root = useRef<HTMLDivElement>(null)
  const result = useResource<PageResult<Choice>>(`/api/admin/${kind}?page=${page}&pageSize=12&search=${encodeURIComponent(search)}`)
  useEffect(() => {
    if (!result.data) return
    setChoices(previous => page === 1 ? result.data!.items : [...previous, ...result.data!.items.filter(row => !previous.some(item => item.id === row.id))])
  }, [page, result.data])
  useEffect(() => {
    if (!selectedId) { setSelected(null); return }
    const controller = new AbortController()
    request<Choice>(`/api/admin/${kind}/${encodeURIComponent(selectedId)}`, { signal: controller.signal }).then(row => { if (!controller.signal.aborted) setSelected(row) }).catch(() => {})
    return () => controller.abort()
  }, [kind, selectedId])
  useEffect(() => { if (open && active >= 0) document.getElementById(`${id}-${choices[active]?.id}`)?.scrollIntoView?.({ block: 'nearest' }) }, [active, choices, id, open])
  useEffect(() => {
    if (!open) return
    function outside(event: PointerEvent) { if (!root.current?.contains(event.target as Node)) setOpen(false) }
    document.addEventListener('pointerdown', outside)
    return () => document.removeEventListener('pointerdown', outside)
  }, [open])
  function choose(row: Choice | null) { setSelected(row); onChange(row ? String(row.id) : ''); setOpen(false); setSearch(''); setPage(1); setActive(-1) }
  const value = choices.find(row => String(row.id) === selectedId) || (String(selected?.id) === selectedId ? selected : null)
  return <div ref={root} className="donation-lookup" onBlur={event => { if (!event.currentTarget.contains(event.relatedTarget)) setOpen(false) }}>
    <label htmlFor={id}>{label}</label><div className="donation-lookup-control"><Search size={15} aria-hidden="true" /><input className="donation-lookup-input" id={id} role="combobox" aria-autocomplete="list" aria-expanded={open && !disabled} aria-controls={`${id}-list`} aria-activedescendant={open && active >= 0 && choices[active] ? `${id}-${choices[active].id}` : undefined} autoComplete="off" maxLength={100} disabled={disabled}
      placeholder="All" value={open ? search : selectedId ? value?.name || value?.title || `Selected #${selectedId}` : ''}
      onFocus={() => setOpen(true)} onClick={() => setOpen(true)} onChange={event => { setSearch(event.target.value); setPage(1); setChoices([]); setActive(-1); setOpen(true) }}
      onKeyDown={event => {
        if (event.key === 'ArrowDown' || event.key === 'ArrowUp') { event.preventDefault(); setOpen(true); setActive(value => event.key === 'ArrowDown' ? Math.min(value + 1, choices.length - 1) : value <= 0 ? choices.length - 1 : value - 1) }
        else if (event.key === 'Enter' && open) { event.preventDefault(); if (choices[active]) choose(choices[active]) }
        else if (event.key === 'Escape') { event.preventDefault(); setOpen(false); setActive(-1) }
        else if (event.key === 'Tab') setOpen(false)
      }} />{selectedId ? <button type="button" aria-label={`Clear Filter ${label.toLowerCase()}`} disabled={disabled} onClick={() => choose(null)}><X size={14} /></button> : <ChevronDown size={14} aria-hidden="true" />}</div>
    {open && !disabled && <div className="donation-lookup-dropdown"><div role="listbox" id={`${id}-list`} aria-label={label}><button type="button" role="option" aria-selected={!selectedId} tabIndex={-1} onMouseDown={event => event.preventDefault()} onClick={() => choose(null)}>All</button>{choices.map((row, index) => <button key={row.id} id={`${id}-${row.id}`} type="button" role="option" tabIndex={-1} aria-selected={selectedId === String(row.id)} data-active={active === index} onMouseDown={event => event.preventDefault()} onClick={() => choose(row)}>{row.name || row.title}</button>)}</div><DataState {...result} />{!result.loading && !result.error && !choices.length && <p className="data-message">No matching options.</p>}{result.data && choices.length < result.data.totalCount && <button type="button" className="donation-lookup-more" onMouseDown={event => event.preventDefault()} onClick={() => setPage(value => value + 1)}>Show More</button>}</div>}
  </div>
}
