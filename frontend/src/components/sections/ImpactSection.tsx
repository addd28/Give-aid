import { publicImageUrl } from '../../api/client'
import { Link } from 'react-router-dom'
import { useResource } from '../../api/useResource'
import { DataState } from '../DataStates'
import type { Programme, ProgrammeUpdate } from '../../shared/website'
import { dateTime } from '../../shared/website'
import type { PageResult } from '../../shared/accounts'
import { SectionFrame } from './SectionFrame'
function ImpactStory({ row }: { row: Programme }) {
  const updates = useResource<PageResult<ProgrammeUpdate>>('/api/programmes/' + encodeURIComponent(row.slug) + '/updates?pageSize=3')
  return <article className="grid items-stretch gap-8 lg:grid-cols-12 lg:gap-10"><div className="lg:col-span-5"><p className="eyebrow">{row.ngoName}</p><h3 className="headline-s mt-3">{row.title}</h3><p className="body-m mt-4 text-[var(--text-muted)]">{row.description}</p><Link className="text-link mt-6 inline-block" to={'/programmes/' + row.slug}>Read Campaign Updates &rarr;</Link></div><div className="relative min-h-[300px] overflow-hidden rounded-2xl border border-[var(--border-subtle)] theme-inverse bg-[var(--action-primary)] p-6 text-[var(--text-inverse)] sm:p-10 lg:col-span-7">{row.coverImageUrl && <img src={publicImageUrl(row.coverImageUrl)} alt="" className="mb-6 h-44 w-full rounded-lg object-cover" loading="lazy" referrerPolicy="no-referrer" />}<p className="font-mono-ticker text-xs uppercase text-[var(--text-inverse)]">Published campaign updates</p><DataState {...updates} english />{updates.data && <>{!updates.data.items.length && <p className="mt-6 text-[var(--text-inverse-muted)]">The organization has not published an update yet.</p>}{updates.data.items.map(update => <div key={update.id} className="mt-6 border-t border-[var(--text-inverse-muted)] pt-4"><p className="text-xs text-[var(--text-inverse-muted)]">{update.updateType === 'Result' ? 'Result' : 'Progress'} / {dateTime(update.publishedAtUtc)}</p><h4 className="mt-2 text-lg font-medium">{update.title}</h4><p className="mt-3 line-clamp-4 whitespace-pre-wrap text-sm text-[var(--text-inverse-muted)]">{update.content}</p></div>)}</>}</div></article>
}
export function ImpactSection() {
  const result = useResource<PageResult<Programme>>('/api/programmes?status=Completed&pageSize=2')
  return <SectionFrame id="community-impact"><div className="mx-auto max-w-[1060px] text-center"><h2 className="headline-l">Shared efforts. Published results.</h2><p className="body-m mx-auto mt-4 max-w-[560px] text-[var(--text-muted)]">Explore completed campaigns and the progress their organizations have shared.</p></div><div className="mt-12 space-y-20"><DataState {...result} english />{result.data && <>{!result.data.items.length && <p className="data-message">No completed campaigns have been published yet. Follow current campaigns for their next update.</p>}{result.data.items.map(row => <ImpactStory key={row.id} row={row} />)}</>}</div></SectionFrame>
}
