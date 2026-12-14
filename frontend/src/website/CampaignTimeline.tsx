import { Link } from 'react-router-dom'
import { useState } from 'react'
import { ArrowUpRight, MessageSquareText } from 'lucide-react'
import { useResource } from '../api/useResource'
import { DataState, Pagination } from '../components/DataStates'
import type { ProgrammeUpdate } from '../shared/website'
import { dateTime } from '../shared/website'
import type { PageResult } from '../shared/accounts'

export function ProgrammeTimeline({ slug }: { slug: string }) {
  const [page, setPage] = useState(1)
  const result = useResource<PageResult<ProgrammeUpdate>>(`/api/programmes/${encodeURIComponent(slug)}/updates?page=${page}&pageSize=12`)
  return <section className="campaign-timeline"><div className="transparency-heading"><div><h2>Campaign Updates and Results</h2><p>Follow the campaign, one update at a time.</p></div>{result.data && result.data.totalCount > 0 && <span className="update-count">{result.data.totalCount} {result.data.totalCount === 1 ? 'update' : 'updates'}</span>}</div><DataState {...result} english />{result.data && <>{!result.data.items.length ? <div className="transparency-empty"><span className="transparency-empty-icon"><MessageSquareText size={28} aria-hidden="true" /></span><h3>Stay close to the story</h3><p>No updates have been published yet.</p></div> : <ol className="campaign-update-list">{result.data.items.map(row => <li key={row.id}><article className="campaign-update-card"><div className="campaign-update-meta"><span className={`update-kind${row.updateType === 'Result' ? ' is-result' : ''}`}>{row.updateType === 'Result' ? 'Result' : 'Progress'}</span><time dateTime={row.publishedAtUtc || undefined}>{row.publishedAtUtc ? new Date(row.publishedAtUtc).toLocaleDateString('en-US', { day: '2-digit', month: 'short', year: 'numeric' }) : dateTime(null)}</time></div><h3>{row.title}</h3><p className="campaign-update-excerpt">{row.content}</p><Link className="fund-contact-link" to={`/programmes/${encodeURIComponent(slug)}/updates/${row.id}`}>Read update<ArrowUpRight size={15} aria-hidden="true" /></Link></article></li>)}</ol>}{result.data.totalCount > 12 && <Pagination english page={page} totalCount={result.data.totalCount} pageSize={12} onChange={setPage} />}</>}</section>
}
