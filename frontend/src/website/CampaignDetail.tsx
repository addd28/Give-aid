import { CampaignSponsors } from '../completion/Accountability'
import { FundsPanel } from '../completion/FundsPanel'
import { PostsList } from '../completion/Posts'
import type { CheckoutInfo } from '../completion/shared'
import { PageMetadata } from '../seo/PageMetadata'
import { CampaignArticle } from './CampaignArticle'
import { useParams } from 'react-router-dom'
import { AppLink as Link } from '../components/AppLink'
import { ArrowUpRight, Building2, CalendarDays, MapPin, Target } from 'lucide-react'
import { useResource } from '../api/useResource'
import { useCampaignRefresh } from '../api/useCampaignRefresh'
import { DataState } from '../components/DataStates'
import { CampaignProgress } from '../components/CampaignProgress'
import { ProgrammeGallery } from '../community/GalleryPages'
import type { Programme, ProgrammeUpdate } from '../shared/website'
import { campaignFundsPath, campaignMoney, campaignTiming, dateTime, fundraisingOpen, programmeStatus } from '../shared/website'
import type { DirectoryEntry, PageResult } from '../shared/accounts'
import { CampaignTransparency } from './CampaignTransparency'
import { ProgrammeTimeline } from './CampaignTimeline'
import { CampaignLoading } from './CampaignLoading'
import { CampaignShare } from './CampaignShare'
import { publicContactEmail } from '../shared/contact'

export function ProgrammeDetailPage() {
  const { slug = '' } = useParams()
  return <SelectedCampaign key={slug} slug={slug} />
}
function SelectedCampaign({ slug }: { slug: string }) {
  const result = useResource<Programme>(`/api/programmes/${encodeURIComponent(slug)}`, { keepPreviousData: true })
  const row = result.data
  useCampaignRefresh(result.retry, row?.id)
  return <section className="page-width content-page campaign-detail"><PageMetadata title={row?.title || 'Campaign'} description={(row?.summary || row?.description)?.slice(0,160)} image={row?.coverImageUrl} noindex={!!result.error || row?.title.startsWith('[Simulation]')} /><Link className="text-link" to="/programmes">← All Campaigns</Link>
    {result.loading && !row && <CampaignLoading detail />}{result.loading && row && <p role="status" className="data-message">Refreshing campaign figures…</p>}<DataState {...result} loading={false} english />
    {row && <><header className="campaign-detail-heading"><div className="campaign-card-badges"><Link className="campaign-badge" to={`/programmes?causeId=${row.causeId}`}>{row.causeName}</Link><span>{programmeStatus(row.status, true)}</span></div><div className="campaign-title-row"><h1>{row.title}</h1></div><p className="page-description">A campaign by {row.ngoName}</p></header>
      <div className="campaign-detail-grid">
        <div className="campaign-media"><ProgrammeGallery key={row.id} programmeId={row.id} coverImageUrl={row.coverImageUrl} campaignTitle={row.title} campaign={row} featured /></div>
        <aside className="campaign-sidebar" aria-label="Campaign fundraising and recipient">
          <section className="fundraising-panel"><p className="eyebrow">Organized by</p>{row.ngoSlug ? <Link className="campaign-ngo-name" to={`/ngos/${encodeURIComponent(row.ngoSlug)}`}>{row.ngoName}</Link> : <p className="campaign-ngo-name">{row.ngoName}</p>}
            <h2>Fundraising Progress</h2><CampaignProgress row={row} /><p className="campaign-time">{campaignTiming(row)}</p>
            {row.currency !== 'USD' && <p className="field-hint">Historical fundraising figures are shown in {row.currency}.</p>}
            {row.donationOpensAtUtc && <p>Giving window: {dateTime(row.donationOpensAtUtc)} – {dateTime(row.donationClosesAtUtc)}</p>}
            <CampaignCheckout key={row.id} row={row} />
            <Link className="fund-contact-link" to={campaignFundsPath(row.slug)}>See how funds are used <ArrowUpRight size={15} aria-hidden="true" /></Link>
          </section>
          {row.ngoSlug ? <CampaignRecipient key={row.ngoId} slug={row.ngoSlug} expectedId={row.ngoId} /> : <section className="campaign-recipient"><h3>Organizing Organization</h3><p>{row.ngoName}</p><Link className="text-link" to="/ngos">NGO Directory →</Link></section>}
        </aside>
        <div className="campaign-content"><CampaignTransparency key={row.id} slug={row.slug} funds={<FundsPanel id={row.id} />} story={<><CampaignStory row={row} /><CampaignSponsors id={row.id} /><PostsList project={row.id} kind="VolunteerOpening" embedded /></>} updates={<><PostsList project={row.id} kind="CampaignUpdate" embedded /><ProgrammeTimeline key={row.slug} slug={row.slug} /></>} /></div>
      </div>
    </>}
  </section>
}
function CampaignCheckout({ row }: { row: Programme }) {
  const checkout = useResource<CheckoutInfo>(`/api/checkout?programmeId=${row.id}`)
  return <>
    {checkout.data?.canPay && <p>Payment Recipient <strong>{checkout.data.recipientName}</strong>{checkout.data.collectOnBehalf && <small className="table-subtitle">Give-AID collects donations on behalf of {checkout.data.organizationName || row.ngoName}.</small>}</p>}
    <CampaignActions row={row} canPay={checkout.data?.canPay === true} />
    <div className="campaign-checkout">
      <DataState {...checkout} english />
      {checkout.data?.canPay && <p className="field-hint">USD · PayPal Sandbox · Test payments only</p>}
      {checkout.data?.isCampaignSandboxTest && <p className="field-hint">This test uses the configured Sandbox recipient. Campaign fundraising totals are reported separately.</p>}
      {checkout.data && !checkout.data.canPay && <p role="status">{fundraisingOpen(row) ? 'Online donations are currently unavailable for this campaign.' : 'This campaign is not currently accepting donations.'}</p>}
    </div>
  </>
}
function CampaignActions({ row, canPay }: { row: Programme; canPay: boolean }) {
  return <div className="campaign-actions">
    {canPay ? <Link className="button button-primary" aria-label="Donate to This Campaign" to={`/donate/new?programme=${encodeURIComponent(row.slug)}`}>Donate</Link>
      : <button type="button" className="button button-primary" aria-label="Donate to This Campaign" disabled>Donate</button>}
    <CampaignShare slug={row.slug} title={row.title} />
  </div>
}
function CampaignStory({ row }: { row: Programme }) {
  const activityDate = (value: string) => new Date(value).toLocaleDateString('en-US', { day: '2-digit', month: 'short', year: 'numeric' })
  return <section className="campaign-story"><div className="transparency-heading"><div><h2>About This Campaign</h2><p>The story behind your support.</p></div></div>
    <dl className="campaign-story-facts"><div><dt><Target size={19} aria-hidden="true" />Fundraising Goal</dt><dd>{row.targetAmount ? campaignMoney(row, 'targetAmount') : 'Not published'}<small>{row.causeName}</small></dd></div><div><dt><CalendarDays size={19} aria-hidden="true" />Activity Dates</dt><dd>{activityDate(row.startsAtUtc)} – {activityDate(row.endsAtUtc)}</dd></div>{row.location && <div className="campaign-story-location"><dt><MapPin size={19} aria-hidden="true" />Location</dt><dd>{row.location}</dd></div>}</dl>
    {row.summary && <p className="page-description">{row.summary}</p>}<CampaignArticle html={row.bodyHtml} legacy={row.description} /><LatestUpdate slug={row.slug} />
    <div className="campaign-story-actions">{['Upcoming', 'Ongoing'].includes(row.status) && Date.parse(row.endsAtUtc) > Date.now() && <Link className="button" to={`/user/registrations?programme=${encodeURIComponent(row.slug)}`}>Register Your Interest<ArrowUpRight size={16} aria-hidden="true" /></Link>}<Link className="fund-contact-link" to={`/user/invitations?programme=${encodeURIComponent(row.slug)}`}>Invite a Friend<ArrowUpRight size={16} aria-hidden="true" /></Link></div>
  </section>
}
function CampaignRecipient({ slug, expectedId }: { slug: string; expectedId: number }) {
  const result = useResource<DirectoryEntry>(`/api/ngos/${encodeURIComponent(slug)}`)
  const ngo = result.data?.id === expectedId ? result.data : undefined
  const email = publicContactEmail(ngo?.email)
  return <section className="campaign-recipient"><h3><Building2 aria-hidden="true" /> Implementing Organization</h3><DataState {...result} english />{ngo && <>{ngo.logoUrl && <img src={ngo.logoUrl} alt="" loading="lazy" referrerPolicy="no-referrer" />}<p><strong>{ngo.name}</strong></p>{ngo.address && <p>{ngo.address}</p>}{email && <p><a href={`mailto:${email}`}>{email}</a></p>}{ngo.phone && <p><a href={`tel:${ngo.phone.replace(/[^+0-9]/g, '')}`}>{ngo.phone}</a></p>}<Link className="text-link" to={`/ngos/${encodeURIComponent(ngo.slug)}`}>View Organization Details →</Link></>}</section>
}

function LatestUpdate({ slug }: { slug: string }) {
  const result = useResource<PageResult<ProgrammeUpdate>>('/api/programmes/' + encodeURIComponent(slug) + '/updates?pageSize=1')
  const update = result.data?.items[0]
  return update ? <div className="latest-campaign-update"><span className="update-kind">Latest update</span><Link to={'/programmes/' + encodeURIComponent(slug) + '/updates/' + update.id}>{update.title}<ArrowUpRight size={17} aria-hidden="true" /></Link><small>{dateTime(update.publishedAtUtc)}</small></div> : null
}
