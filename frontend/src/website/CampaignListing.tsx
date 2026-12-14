import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { AppLink as Link } from '../components/AppLink'
import { useResource } from '../api/useResource'
import { useCampaignRefresh } from '../api/useCampaignRefresh'
import { DataState, Pagination } from '../components/DataStates'
import type { DirectoryEntry, PageResult } from '../shared/accounts'
import type { Programme } from '../shared/website'
import { ProgrammeCard } from './CampaignCard'
import { CampaignLoading } from './CampaignLoading'

export function ProgrammeListPage({ donate = false, events = false }: { donate?: boolean; events?: boolean }) {
  const [params, setParams] = useSearchParams()
  const requestedPage = Number(params.get('page') || 1)
  const page = Number.isInteger(requestedPage) && requestedPage >= 1 && requestedPage <= 1000000 ? requestedPage : 1
  const filters = new URLSearchParams()
  for (const key of ['search', 'status', 'ngoId', 'causeId', 'sort']) if (params.has(key)) filters.set(key, params.get(key)!)
  if (events && !params.has('status')) filters.set('status', 'Upcoming')
  if (donate) {
    filters.set('acceptsDonations', 'true')
    filters.set('includeCampaignSandboxTests', 'true')
  }
  const result = useResource<PageResult<Programme>>(`/api/programmes?page=${page}&pageSize=12&${filters}`)
  useCampaignRefresh(result.retry)
  const base = donate ? '/donate' : events ? '/events' : '/programmes'
  function pageHref(value: number) { const next = new URLSearchParams(params); next.set('page', String(value)); return `${base}?${next}` }
  function changePage(value: number) { const next = new URLSearchParams(params); next.set('page', String(value)); setParams(next) }
  return <section className="page-width content-page campaign-listing">
    <div className="campaign-listing-heading"><div><p className="eyebrow">{donate ? 'DONATE' : events ? 'EVENTS' : 'CHARITY CAMPAIGNS'}</p><h1>{donate ? 'Make a difference today' : events ? 'Be part of the next activity' : 'Find a campaign to support'}</h1>
      <p className="page-description">{events ? 'Explore campaign activity dates and locations. Open a campaign to register your interest.' : 'Meet the organizations behind each campaign, explore their goals and follow your shared progress.'}</p></div>
    </div>
    <form key={filters.toString()} className="search-form campaign-filters" aria-label="Campaign search and filters" onSubmit={event => {
      event.preventDefault(); const fields = new FormData(event.currentTarget); const next = new URLSearchParams()
      for (const key of ['search', 'status', 'ngoId', 'causeId', 'sort']) if (fields.get(key)) next.set(key, String(fields.get(key)).trim())
      if (events && !fields.get('status')) next.set('status', '')
      setParams(next)
    }}>
      <label className="campaign-search">Search Campaigns<input name="search" type="search" maxLength={100} placeholder="Search by campaign title" defaultValue={params.get('search') || ''} /></label>
      <label>Status<select name="status" defaultValue={params.get('status') ?? (events ? 'Upcoming' : '')}><option value="">All Statuses</option><option value="Upcoming">Upcoming</option><option value="Ongoing">Ongoing</option><option value="Completed">Completed</option></select></label>
      <DirectoryFilter kind="causes" selectedId={params.get('causeId') || ''} />
      <details className="campaign-more-filters" open={params.has('ngoId') || params.has('sort')}><summary>More Filters{params.has('ngoId') || params.has('sort') ? ' (active)' : ''}</summary><div className="campaign-more-filter-grid"><DirectoryFilter kind="ngos" selectedId={params.get('ngoId') || ''} /><label>Sort By<select name="sort" defaultValue={params.get('sort') || 'soonest'}><option value="soonest">Activity Date</option><option value="newest">Newest Campaigns</option><option value="ending-soon">Fundraising Ending Soon</option><option value="most-funded">Most Raised</option></select></label></div></details>
      <div className="campaign-filter-actions"><button className="button button-primary">Filter Campaigns</button><Link className="button button-outline" to={base}>Reset Filters</Link></div>
    </form>
    <div className="campaign-results-heading"><h2>{events ? 'Campaign activities' : 'Charity campaigns'}</h2>{result.data && <p role="status">{result.data.totalCount} {result.data.totalCount === 1 ? 'campaign' : 'campaigns'}</p>}</div>
    {result.loading && <CampaignLoading count={6} />}<DataState {...result} loading={false} english />
    {result.data && <>{!result.data.items.length ? <div className="campaign-empty"><h3>No campaigns match these filters.</h3><p>Try another search or reset the filters to explore more campaigns.</p><Link className="button" to={base}>Reset Filters</Link></div> : <div className="campaign-grid">{result.data.items.map(row => <ProgrammeCard key={row.id} row={row} />)}</div>}
      <Pagination english page={page} totalCount={result.data.totalCount} pageSize={12} onChange={changePage} pageHref={pageHref} />
    </>}
  </section>
}

function DirectoryFilter({ kind, selectedId }: { kind: 'ngos' | 'causes'; selectedId: string }) {
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const result = useResource<PageResult<DirectoryEntry>>(`/api/${kind}?page=${page}&pageSize=12&search=${encodeURIComponent(search)}`)
  const label = kind === 'ngos' ? 'NGO' : 'Category'
  const [selected, setSelected] = useState(selectedId ? { id: selectedId, name: `Selected ${label}` } : null)
  return <div className="lookup-filter"><details className="directory-lookup-search"><summary>Find another {kind === 'ngos' ? 'NGO' : 'category'}</summary><label>Search {kind === 'ngos' ? 'NGOs' : 'categories'}<input type="search" maxLength={100} placeholder="Search by name" value={search} onChange={event => { setSearch(event.target.value); setPage(1) }} /></label></details>
    <label>{label}<select name={kind === 'ngos' ? 'ngoId' : 'causeId'} value={selected?.id || ''} onChange={event => { const row = result.data?.items.find(x => String(x.id) === event.target.value); setSelected(row ? { id: String(row.id), name: row.name } : null) }}><option value="">All</option>{selected && !result.data?.items.some(x => String(x.id) === selected.id) && <option value={selected.id}>{selected.name}</option>}{result.data?.items.map(row => <option key={row.id} value={row.id}>{row.name}</option>)}</select></label>
    <DataState {...result} english />{result.data && result.data.totalCount > 12 && <div className="lookup-paging"><button type="button" disabled={page <= 1} onClick={() => setPage(page - 1)}>Previous</button><span>Page {page}</span><button type="button" disabled={page * 12 >= result.data.totalCount} onClick={() => setPage(page + 1)}>Next</button></div>}
  </div>
}
