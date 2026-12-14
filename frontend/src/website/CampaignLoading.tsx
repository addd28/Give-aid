export function CampaignLoading({ detail = false, count = 3 }: { detail?: boolean; count?: number }) {
  return <div role="status" aria-label={detail ? 'Loading campaign' : 'Loading campaigns'} className={detail ? 'campaign-detail-grid campaign-loading' : 'campaign-grid campaign-loading'}>
    {Array.from({ length: detail ? 2 : count }, (_, index) => <div key={index} className="campaign-skeleton" aria-hidden="true"><div className="skeleton-image" /><div className="skeleton-line" /><div className="skeleton-line short" /><div className="skeleton-line" /></div>)}
    <span className="sr-only">Loading campaign information…</span>
  </div>
}
