import { useState } from 'react'
import { HeartHandshake } from 'lucide-react'
import type { Programme } from '../shared/website'
import { campaignMoney } from '../shared/website'

function ProgressIcon() {
  const [fallback, setFallback] = useState<'none' | 'static' | 'inline'>('none')
  if (fallback === 'inline') return <HeartHandshake aria-hidden="true" />
  const image = <img src={fallback === 'static' ? '/images/icons/hand-heart-giveaid-v2.png' : '/images/icons/hand-heart-giveaid-v2-80.gif'} width={40} height={40} alt="" decoding="async" onError={() => setFallback(fallback === 'none' ? 'static' : 'inline')} />
  // Remove picture sources after an error so the browser cannot keep selecting a failed source.
  return fallback === 'static' ? image : <picture><source media="(prefers-reduced-motion: reduce)" srcSet="/images/icons/hand-heart-giveaid-v2.png" />{image}</picture>
}

export function CampaignProgress({ row, compact = false }: { row: Programme; compact?: boolean }) {
  const percent = row.targetAmount && Number(row.targetAmount) > 0 ? Number(row.raisedAmount) / Number(row.targetAmount) * 100 : null
  const progressIcon = <span className="fundraising-progress-icon" aria-hidden="true"><ProgressIcon /></span>
  if (compact) return <div className="campaign-funding-overlay">
    <div className="campaign-funding-summary">
      <div className="campaign-funding-numbers"><strong><span className="sr-only">Amount Raised: </span>{campaignMoney(row, 'raisedAmount')}</strong>{percent !== null && <span>{percent.toFixed(0)}%</span>}</div>
      {percent !== null && <progress aria-label={`Fundraising progress: ${row.title}`} max={100} value={Math.max(0, Math.min(100, percent))} />}
    </div>
    {progressIcon}
  </div>
  return <div className="fundraising"><p className="fundraising-label">Amount Raised</p><strong>{campaignMoney(row, 'raisedAmount')}</strong>{row.targetAmount && <span> / {campaignMoney(row, 'targetAmount')} Fundraising Goal</span>}
    <p>{row.successfulDonationCount ?? 0} successful donations{percent !== null ? ` · ${percent.toFixed(1)}% of goal` : ''}</p>
    {percent !== null && <div className="fundraising-progress-row"><progress aria-label={`Fundraising progress: ${row.title}`} max={100} value={Math.max(0, Math.min(100, percent))} />{progressIcon}</div>}
  </div>
}
