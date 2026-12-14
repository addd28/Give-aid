import { Link, useParams } from 'react-router-dom'
import { useResource } from '../api/useResource'
import { DataState } from '../components/DataStates'
import { PlainContent } from '../components/PlainContent'
import { PageMetadata } from '../seo/PageMetadata'
import type { ProgrammeUpdate } from '../shared/website'
import { dateTime } from '../shared/website'
import { CampaignCheckoutLink } from '../completion/Posts'

export function CampaignUpdatePage() {
  const { slug = '', updateId = '' } = useParams()
  const result = useResource<ProgrammeUpdate>(`/api/programmes/${encodeURIComponent(slug)}/updates/${encodeURIComponent(updateId)}`)
  return <section className="page-width content-page"><PageMetadata title={result.data?.title || 'Campaign Update'} description={result.data?.content.slice(0, 160)} noindex={!!result.error || result.data?.title.startsWith('[Simulation]')} /><Link className="text-link" to={`/programmes/${encodeURIComponent(slug)}`}>← View Campaign</Link><DataState {...result} />{result.data && <><p className="eyebrow">{dateTime(result.data.publishedAtUtc)}</p><h1>{result.data.title}</h1><PlainContent text={result.data.content} /><CampaignCheckoutLink id={result.data.programmeId} slug={slug} /></>}</section>
}
