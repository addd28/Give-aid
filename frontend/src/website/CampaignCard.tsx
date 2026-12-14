import { AppLink as Link } from '../components/AppLink'
import { HeartHandshake } from 'lucide-react'
import { publicImageUrl } from '../api/client'
import { CampaignProgress } from '../components/CampaignProgress'
import type { Programme } from '../shared/website'
import { campaignMoney, campaignTiming, programmeStatus } from '../shared/website'

export function ProgrammeCard({ row }: { row: Programme }) {
  const detail = `/programmes/${encodeURIComponent(row.slug)}`
  return <article className="programme-card">
    <div className="campaign-card-media">
      <Link to={detail} aria-label={`View campaign: ${row.title}`} className="campaign-card-image">
        {row.coverImageUrl ? <img src={publicImageUrl(row.coverImageUrl)} alt={row.title} loading="lazy" referrerPolicy="no-referrer" /> : <span className="campaign-image-empty"><HeartHandshake aria-hidden="true" /><span>Campaign image not published</span></span>}
      </Link>
      <span className="campaign-card-category">{row.causeName}</span>
      <CampaignProgress row={row} compact />
    </div>
    <div className="campaign-card-info">
      <h3><Link to={detail}>{row.title}</Link></h3>
      <p className="campaign-organiser" title={row.ngoName}>{row.ngoName}</p>
      <p className="campaign-card-goal">{row.targetAmount ? `Fundraising Goal: ${campaignMoney(row, 'targetAmount')}` : 'Fundraising goal not published'} · {row.successfulDonationCount ?? 0} successful donations</p>
      <div className="campaign-card-meta"><span>{programmeStatus(row.status, true)}</span><span className="campaign-time">{campaignTiming(row)}</span></div>
      <div className="campaign-card-actions"><Link className="text-link" to={detail}>View Campaign <span aria-hidden="true">→</span></Link></div>
    </div>
  </article>
}
