import { useEffect, useId, useRef, useState } from 'react'
import type { FormEvent, ReactNode } from 'react'
import { useLocation, useSearchParams } from 'react-router-dom'
import { BookOpen, ChartPie, ChevronLeft, ChevronRight, Clock3, Download, Heart, Search, SlidersHorizontal, UserRound, X } from 'lucide-react'
import { useResource } from '../api/useResource'
import { request } from '../api/request'
import { DataState } from '../components/DataStates'
import type { PageResult } from '../shared/accounts'
import { money } from '../shared/website'
import './campaign-transparency.css'

interface PublicDonation { donorName: string; isAnonymous: boolean; amount: string; currency: string; paidAtUtc: string | null }
const tabs = [{ key: 'story', label: 'Story', icon: BookOpen }, { key: 'updates', label: 'Updates', icon: Clock3 },
  { key: 'donations', label: 'Donations', icon: Heart }, { key: 'funds', label: 'Use of Funds', icon: ChartPie }]

export function CampaignTransparency({ slug, story, updates, funds }: { slug: string; story: ReactNode; updates: ReactNode; funds: ReactNode }) {
  const [params, setParams] = useSearchParams()
  const location = useLocation()
  const selected = params.get('tab')
  const tab = Math.max(0, tabs.findIndex(item => item.key === selected))
  const buttons = useRef<(HTMLButtonElement | null)[]>([])
  const section = useRef<HTMLElement>(null)
  const id = useId()
  useEffect(() => {
    if (location.hash === '#campaign-transparency' && selected === 'funds') {
      section.current?.scrollIntoView?.({ block: 'start' })
      section.current?.focus({ preventScroll: true })
    }
  }, [location.hash, location.key, selected])
  function setTab(index: number) {
    if (index === tab) return
    const next = new URLSearchParams(params)
    if (index === 0) next.delete('tab')
    else next.set('tab', tabs[index].key)
    setParams(next, { replace: true, preventScrollReset: true })
  }
  return <section ref={section} id="campaign-transparency" tabIndex={-1} className="campaign-transparency" aria-label="Campaign transparency">
    <div className="campaign-tabs" role="tablist" aria-label="Campaign transparency" onKeyDown={event => {
      const next = event.key === 'ArrowRight' ? (tab + 1) % 4 : event.key === 'ArrowLeft' ? (tab + 3) % 4 : event.key === 'Home' ? 0 : event.key === 'End' ? 3 : null
      if (next !== null) { event.preventDefault(); setTab(next); buttons.current[next]?.focus() }
    }}>{tabs.map(({ label, icon: Icon }, index) => <button key={label} ref={button => { buttons.current[index] = button }} type="button" id={`${id}-tab-${index}`} role="tab" aria-selected={tab === index} aria-controls={`${id}-panel-${index}`} tabIndex={tab === index ? 0 : -1} onClick={() => setTab(index)}><Icon size={17} aria-hidden="true" /><span>{label}</span></button>)}</div>
    {tabs.map((_, index) => <div key={index} className="transparency-content" id={`${id}-panel-${index}`} role="tabpanel" aria-labelledby={`${id}-tab-${index}`} tabIndex={0} hidden={tab !== index}>
      {tab === index && (index === 0 ? story : index === 1 ? updates : index === 2 ? <DonationHistory key={slug} slug={slug} /> : funds)}
    </div>)}
  </section>
}

const emptyFilters = { search: '', anonymous: '', minAmount: '', maxAmount: '', fromDate: '', toDate: '' }
const pageSize = 12

function DonationHistory({ slug }: { slug: string }) {
  const [page, setPage] = useState(1)
  const [draft, setDraft] = useState(emptyFilters)
  const [filter, setFilter] = useState('')
  const [moreFilters, setMoreFilters] = useState(false)
  const [exporting, setExporting] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const search = useRef<HTMLInputElement>(null)
  const filterId = useId()
  const base = `/api/programmes/${encodeURIComponent(slug)}/donations`
  const result = useResource<PageResult<PublicDonation>>(`${base}?page=${page}&pageSize=${pageSize}${filter ? `&${filter}` : ''}`)
  const advancedCount = [...new URLSearchParams(filter).keys()].filter(key => key !== 'search').length

  function applyFilters(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const query = new URLSearchParams()
    for (const [name, value] of Object.entries(draft)) if (value.trim()) query.set(name, value.trim())
    setFilter(query.toString()); setPage(1); setNotice(''); setError('')
  }
  function resetFilters() {
    setDraft(emptyFilters); setFilter(''); setPage(1); setNotice(''); setError(''); search.current?.focus()
  }
  async function exportReport() {
    setExporting(true); setError(''); setNotice('')
    try {
      const blob = await request<Blob>(`${base}/export?${filter}`, { headers: { Accept: 'text/csv' } }, 'blob')
      const url = URL.createObjectURL(blob)
      const anchor = document.createElement('a')
      anchor.href = url; anchor.download = 'give-aid-public-donations.csv'; document.body.append(anchor); anchor.click(); anchor.remove()
      window.setTimeout(() => URL.revokeObjectURL(url), 1000)
      setNotice('Your report download has started. It includes all matching paid donations, across pages.')
    } catch (failure) { setError((failure as Error).message) } finally { setExporting(false) }
  }
  return <section className="campaign-donations" aria-label="Public donation history">
    <div className="transparency-heading"><div><h2>Donation History</h2><p>Every contribution makes a difference.</p></div>
      <button type="button" className="donation-export" aria-label="Export Public Donation Report" onClick={exportReport} disabled={exporting || result.loading || !result.data?.totalCount}><Download size={16} aria-hidden="true" />{exporting ? 'Preparing…' : 'Export report'}</button>
    </div>
    <form className="donation-filters" onSubmit={applyFilters}>
      <div className="donation-search-row"><div className="donation-search-input"><Search size={18} aria-hidden="true" /><input ref={search} aria-label="Search Public Donor Names" name="search" type="search" placeholder="Search donor names" maxLength={100} value={draft.search} onChange={event => setDraft({ ...draft, search: event.target.value })} /><button type="submit" aria-label="Filter Donations">Search</button></div>
        <button type="button" className="donation-filter-toggle" aria-expanded={moreFilters} aria-controls={filterId} onClick={event => { if (!moreFilters || event.currentTarget.form?.reportValidity()) setMoreFilters(!moreFilters) }}><SlidersHorizontal size={16} aria-hidden="true" />More filters{advancedCount > 0 && <span className="donation-filter-count">{advancedCount}</span>}</button>
      </div>
      <div id={filterId} className="donation-filter-panel" hidden={!moreFilters}>
        <label className="donation-visibility">Donor Visibility<select name="anonymous" value={draft.anonymous} onChange={event => setDraft({ ...draft, anonymous: event.target.value })}><option value="">All Donors</option><option value="true">Anonymous Donors</option><option value="false">Named Donors</option></select></label>
        <label>Minimum Amount (USD)<input name="minAmount" inputMode="decimal" maxLength={19} pattern="[0-9]{1,16}([.][0-9]{1,2})?" placeholder="No minimum" value={draft.minAmount} onChange={event => setDraft({ ...draft, minAmount: event.target.value })} /></label>
        <label>Maximum Amount (USD)<input name="maxAmount" inputMode="decimal" maxLength={19} pattern="[0-9]{1,16}([.][0-9]{1,2})?" placeholder="No maximum" value={draft.maxAmount} onChange={event => setDraft({ ...draft, maxAmount: event.target.value })} /></label>
        <label>From Date (UTC)<input name="fromDate" type="date" value={draft.fromDate} onChange={event => setDraft({ ...draft, fromDate: event.target.value })} /></label>
        <label>To Date (UTC)<input name="toDate" type="date" value={draft.toDate} onChange={event => setDraft({ ...draft, toDate: event.target.value })} /></label>
        <div className="donation-filter-actions"><button type="submit" className="button button-primary">Apply filters</button><button type="button" onClick={resetFilters}>Clear all</button></div>
      </div>
    </form>
    <div className="donation-results-bar"><p>{result.data ? <><strong>{result.data.totalCount.toLocaleString('en-US')}</strong> {filter ? 'matching contributions' : 'paid contributions'}</> : 'Paid contributions'}</p>{filter && <button type="button" onClick={resetFilters}><X size={14} aria-hidden="true" />Clear filters</button>}</div>
    <DataState {...result} english />{result.data && <>
      {!result.data.items.length ? <div className="transparency-empty"><span className="transparency-empty-icon">{filter ? <Search size={26} aria-hidden="true" /> : <Heart size={26} aria-hidden="true" />}</span><h3>{filter ? 'No matching contributions' : 'No contributions yet'}</h3><p>{filter ? 'Try another name or clear the filters.' : 'Paid contributions will appear here.'}</p></div> : <>
        <table className="public-donation-table"><caption className="sr-only">Public paid donations</caption><thead><tr><th scope="col">Donor</th><th scope="col">Amount</th><th scope="col" className="donation-date-column">Date</th></tr></thead><tbody>{result.data.items.map((donation, index) => <tr key={index}><td><div className="public-donor"><span className={`public-donor-avatar${donation.isAnonymous ? ' is-anonymous' : ''}`} aria-hidden="true">{donation.isAnonymous ? <UserRound size={17} /> : donation.donorName.trim().charAt(0).toLocaleUpperCase('en-US')}</span><div><span className="public-donor-name">{donation.isAnonymous ? 'Anonymous Donor' : donation.donorName}</span><span className="donation-mobile-date"><DonationDate value={donation.paidAtUtc} /></span></div></div></td><td className="public-donation-amount">{money(donation.amount, donation.currency)}</td><td className="donation-date-column"><DonationDate value={donation.paidAtUtc} /></td></tr>)}</tbody></table>
        <DonationPagination page={page} totalCount={result.data.totalCount} itemCount={result.data.items.length} onChange={setPage} />
      </>}
    </>}
    {error && <p role="alert" className="form-error">{error}</p>}{notice && <p role="status" className="data-message">{notice}</p>}
  </section>
}

function DonationDate({ value }: { value: string | null }) {
  return value ? <time dateTime={value}>{new Date(value).toLocaleDateString('en-US', { day: '2-digit', month: 'short', year: 'numeric' })}<span>{new Date(value).toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit' })}</span></time> : <span>Not published</span>
}

function DonationPagination({ page, totalCount, itemCount, onChange }: { page: number; totalCount: number; itemCount: number; onChange: (page: number) => void }) {
  const pages = Math.max(1, Math.ceil(totalCount / pageSize))
  const visible = [...new Set([1, page - 1, page, page + 1, pages])].filter(value => value >= 1 && value <= pages).sort((a, b) => a - b)
  return <div className="donation-pagination"><p>Showing {(page - 1) * pageSize + 1}–{Math.min((page - 1) * pageSize + itemCount, totalCount)} of {totalCount.toLocaleString('en-US')}</p>{pages > 1 && <nav aria-label="Donation pages"><button type="button" aria-label="Previous" disabled={page <= 1} onClick={() => onChange(page - 1)}><ChevronLeft size={17} aria-hidden="true" /></button>{visible.map((value, index) => <span key={value}>{index > 0 && value - visible[index - 1] > 1 && <span className="donation-page-gap" aria-hidden="true">…</span>}<button type="button" aria-label={`Page ${value}`} aria-current={page === value ? 'page' : undefined} onClick={() => onChange(value)}>{value}</button></span>)}<button type="button" aria-label="Next" disabled={page >= pages} onClick={() => onChange(page + 1)}><ChevronRight size={17} aria-hidden="true" /></button></nav>}</div>
}
