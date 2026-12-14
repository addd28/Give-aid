import { useUiText } from '../locales/ui'
import { useState } from 'react'
import { DataState, Pagination } from '../components/DataStates'
import { useResource } from '../api/useResource'
import type { PageResult } from '../shared/accounts'
import type { Programme } from '../shared/website'
import type { ProgrammeChoice } from '../shared/community'

export function CommunityFilter({ statuses, onChange }: { statuses: Record<string, string>; onChange: (filter: string) => void }) {
  const t = useUiText()
  return <form className="search-form" onSubmit={event => {
    event.preventDefault(); const fields = new FormData(event.currentTarget)
    onChange(new URLSearchParams({ search: String(fields.get('search') || ''), status: String(fields.get('status') || '') }).toString())
  }}><label>{t("Search")}<input type="search" name="search" maxLength={100} /></label><label>{t("Status")}<select name="status"><option value="">{t("All")}</option>{Object.entries(statuses).map(([value, label]) => <option key={value} value={value}>{t(label)}</option>)}</select></label><button className="button">{t("Filter Results")}</button></form>
}
export function ProgrammePicker({ selected, onChange, admin = false, registrationOnly = false }: { selected: ProgrammeChoice | null; onChange: (row: ProgrammeChoice) => void; admin?: boolean; registrationOnly?: boolean }) {
  const t = useUiText()
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const result = useResource<PageResult<Programme>>(`/api/${admin ? 'admin/' : ''}programmes?page=${page}&pageSize=6&search=${encodeURIComponent(search)}`)
  return <section className="community-picker"><label>{t("Find a Campaign")}<input type="search" maxLength={100} value={search} onChange={event => { setSearch(event.target.value); setPage(1) }} /></label><DataState {...result} />{result.data && <><div className="target-grid">{result.data.items.map(row => <button type="button" key={row.id} aria-pressed={selected?.id === row.id} className="target-choice" disabled={registrationOnly && (!['Upcoming', 'Ongoing'].includes(row.status) || Date.parse(row.endsAtUtc) <= Date.now())} onClick={() => onChange(row)}>{row.title}</button>)}</div><Pagination page={page} totalCount={result.data.totalCount} pageSize={6} onChange={setPage} /></>}<p>{t("Selected campaign: ")}<strong>{selected?.title || t("None selected")}</strong></p></section>
}
