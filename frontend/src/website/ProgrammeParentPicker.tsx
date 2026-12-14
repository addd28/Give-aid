import { useEffect, useId, useRef, useState } from 'react'
import { Check, ChevronDown, Search } from 'lucide-react'
import { useResource } from '../api/useResource'
import { DataState } from '../components/DataStates'
import type { DirectoryEntry, PageResult } from '../shared/accounts'

const emptyChoices: DirectoryEntry[] = []

export function ProgrammeParentPicker({ kind, currentId, currentName, disabled, onChange }: { kind: 'ngos' | 'causes'; currentId?: number; currentName?: string; disabled: boolean; onChange: () => void }) {
  const id = useId()
  const input = useRef<HTMLInputElement>(null)
  const [open, setOpen] = useState(false)
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [active, setActive] = useState(-1)
  const [selection, setSelection] = useState(currentId ? { id: currentId, name: currentName || String(currentId) } : null)
  const label = kind === 'ngos' ? "Implementing Organization" : "Causes"
  const result = useResource<PageResult<DirectoryEntry>>(`/api/admin/${kind}?page=${page}&pageSize=12&search=${encodeURIComponent(search)}`)
  const choices = result.data?.items || emptyChoices
  useEffect(() => {
    if (open && active >= 0 && choices[active]) document.getElementById(`${id}-${choices[active].id}`)?.scrollIntoView?.({ block: 'nearest' })
  }, [active, choices, id, open])
  function close() { setOpen(false); setSearch(''); setPage(1); setActive(-1) }
  function select(row: DirectoryEntry) {
    if (!row.isActive && row.id !== currentId) return
    setSelection(row); close(); input.current?.focus()
    onChange()
  }
  return <div className="programme-parent-picker" onBlur={event => { if (!event.currentTarget.contains(event.relatedTarget)) close() }}
    onKeyDown={event => { if (event.key === 'Escape' && open) { event.preventDefault(); event.stopPropagation(); close(); input.current?.focus() } }}>
    <label htmlFor={id} className="programme-required-label">{label}</label>
    <input type="hidden" name={kind === 'ngos' ? 'ngoId' : 'causeId'} value={selection?.id || ''} />
    <div className="programme-parent-control">
      <input ref={input} id={id} role="combobox" type="text" autoComplete="off" maxLength={100} disabled={disabled}
        aria-expanded={open} aria-controls={`${id}-options`} aria-autocomplete="list" aria-required="true"
        aria-activedescendant={open && active >= 0 && choices[active] ? `${id}-${choices[active].id}` : undefined}
        value={open ? search : selection?.name || ''} placeholder={kind === 'ngos' ? "Choose Organization" : "Choose a Cause"}
        onClick={() => setOpen(true)}
        onChange={event => { setSearch(event.target.value); setPage(1); setActive(-1); setOpen(true) }}
        onKeyDown={event => {
          if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
            event.preventDefault(); setOpen(true)
            const enabled = choices.map((row, index) => row.isActive || row.id === currentId ? index : -1).filter(index => index >= 0)
            const position = enabled.indexOf(active)
            setActive(enabled.length ? enabled[event.key === 'ArrowDown' ? (position + 1) % enabled.length : (position <= 0 ? enabled.length : position) - 1] : -1)
          } else if (event.key === 'Enter') {
            event.preventDefault()
            if (open && active >= 0 && choices[active]) select(choices[active]); else setOpen(true)
          }
        }} />
      <button type="button" disabled={disabled} aria-label={open ? `Close List ${kind === 'ngos' ? "organizations" : "causes"}` : `Select ${kind === 'ngos' ? "organizations" : "causes"}`} aria-expanded={open}
        onClick={() => { if (open) close(); else { setOpen(true); input.current?.focus() } }}><ChevronDown size={17} aria-hidden="true" /></button>
    </div>
    {open && !disabled && <div className="programme-parent-menu">
      <p className="programme-parent-search-hint"><Search size={14} aria-hidden="true" />Search by name</p>
      <div id={`${id}-options`} role="listbox" aria-label={label}>
        {choices.map((row, index) => <button type="button" role="option" id={`${id}-${row.id}`} key={row.id} tabIndex={-1}
          aria-selected={selection?.id === row.id} disabled={!row.isActive && row.id !== currentId} data-active={active === index}
          onMouseDown={event => event.preventDefault()} onClick={() => select(row)}>
          <span>{row.name}{!row.isActive && <small>Hidden</small>}</span>{selection?.id === row.id && <Check size={16} aria-hidden="true" />}
        </button>)}
      </div>
      <DataState {...result} />
      {result.data && !choices.length && <p className="programme-parent-empty">No matching results.</p>}
      {result.data && result.data.totalCount > 12 && <div className="programme-parent-paging">
        <button type="button" disabled={page <= 1} onClick={() => { setPage(page - 1); setActive(-1) }}>Previous</button>
        <span>{page} / {Math.ceil(result.data.totalCount / 12)}</span>
        <button type="button" disabled={page * 12 >= result.data.totalCount} onClick={() => { setPage(page + 1); setActive(-1) }}>Next</button>
      </div>}
    </div>}
  </div>
}
