import { useId } from 'react'
import { ArrowUpRight, CircleDollarSign, ClipboardCheck, ReceiptText, Wallet } from 'lucide-react'
import { Link } from 'react-router-dom'
import { apiBaseUrl, publicImageUrl } from '../api/client'
import { useResource } from '../api/useResource'
import { DataState } from '../components/DataStates'
import { money } from '../shared/website'
import { BudgetPlanTimeline } from './BudgetPlanTimeline'
import type { FundAllocationPlan } from './budgetPlan'
import './funds-panel.css'

interface FundActivity {
  id: number
  kind: 'Expense' | 'CampaignUpdate' | 'Transfer'
  occurredAtUtc: string
  title: string
  description: string
  outcome?: string | null
  amount: string
  currency: string
  reportedBy: string
  hasDocument: boolean
  photos?: { imageUrl: string; caption: string | null }[] | null
  detailsUrl?: string | null
}

interface FundReport {
  currency: string
  received: string
  fees: string | null
  spent: string
  remaining: string
  asOfUtc: string
  source: string
  feesIncomplete?: boolean
  containsSandboxPayments?: boolean
  refunds?: string
  transfers?: string
  updatedAtUtc?: string | null
  timeline: FundActivity[]
  budgetPlan?: FundAllocationPlan | null
}

const dateFormat = new Intl.DateTimeFormat('en-US', {
  day: 'numeric', month: 'short', year: 'numeric', timeZone: 'Asia/Ho_Chi_Minh',
})

function fundAmount(amount: string, currency: string) {
  return amount.startsWith('-') ? '−' + money(amount.slice(1), currency) : money(amount, currency)
}

export function FundsPanel({ id }: { id?: number }) {
  const result = useResource<FundReport>('/api/accountability/funds' + (id ? '?programmeId=' + id : ''))
  const heading = useId()
  const Heading = id ? 'h2' : 'h1'
  return <section className="funds-panel" aria-labelledby={heading} lang="en-US">
    <header className="funds-header">
      <Heading id={heading}>{id ? 'Use of Funds' : 'Give-AID Use of Funds'}</Heading>
      <p>{result.data?.budgetPlan?.items?.length ? 'Estimated allocation plan showing how campaign funds are intended to be used.' : 'Follow the spending and the difference it makes.'}</p>
    </header>
    <DataState {...result} english />
    {result.data && <FundReportContent report={result.data} />}
  </section>
}

export function GiveAidFundsPage() {
  return <div className="page-width content-page giveaid-funds-page"><FundsPanel /></div>
}

function FundReportContent({ report }: { report: FundReport }) {
  if (report.budgetPlan && report.budgetPlan.items.length > 0) {
    return <BudgetPlanTimeline plan={report.budgetPlan} />
  }
  const visible = report.timeline.filter(entry => entry.kind === 'Expense' || entry.kind === 'CampaignUpdate')
    .sort((a, b) => Date.parse(b.occurredAtUtc) - Date.parse(a.occurredAtUtc) || b.id - a.id)
  const figures = [
    { label: 'Amount Raised', value: report.received, icon: CircleDollarSign },
    { label: 'Published Expenses', value: report.spent, icon: ReceiptText },
    { label: 'Reported Balance', value: report.remaining, icon: Wallet },
  ]

  return <>
    <dl className="funds-figures" aria-label={`Financial summary (${report.currency})`}>
      {figures.map(({ label, value, icon: Icon }) => <div key={label}>
        <dt><Icon size={17} aria-hidden="true" />{label}</dt>
        <dd>{fundAmount(value, report.currency)}</dd>
      </div>)}
    </dl>
    <div className="funds-summary-meta"><span>{report.currency}</span>
      {report.updatedAtUtc && <span>Updated <time dateTime={report.updatedAtUtc}>{dateFormat.format(new Date(report.updatedAtUtc))}</time></span>}
    </div>
    {report.containsSandboxPayments && <p className="funds-note">This report includes PayPal Sandbox test payments.</p>}
    {report.feesIncomplete && <p className="funds-note">The recorded balance may be higher until all payment fees are available.</p>}
    <details className="funds-method">
      <summary>Financial details</summary>
      <dl>
        <div><dt>Refunds</dt><dd>{fundAmount(report.refunds || '0.00', report.currency)}</dd></div>
        <div><dt>Recorded Fees</dt><dd>{report.fees === null ? 'Pending confirmation' : fundAmount(report.fees, report.currency)}</dd></div>
        {report.transfers && report.transfers !== '0.00' && <div><dt>Transfers to Organizations</dt><dd>{fundAmount(report.transfers, report.currency)}</dd></div>}
      </dl>
      <p>{report.source}</p>
      <p>Report as of <time dateTime={report.asOfUtc}>{dateFormat.format(new Date(report.asOfUtc))}</time> (UTC+07:00)</p>
    </details>

    <div className="funds-timeline-heading">
      <h3>Expenses &amp; outcomes</h3><span>Newest first</span>
    </div>
    {visible.length ? <ol className="funds-timeline" aria-label="Published fund activity">
      {visible.map(entry => <FundTimelineItem key={entry.id} entry={entry} />)}
    </ol> : <div className="funds-empty" role="status">
      <ReceiptText size={26} aria-hidden="true" />
      <div><h3>No published activity yet</h3><p>Published expenses and outcomes will appear here.</p></div>
    </div>}
  </>
}

export function FundTimelineItem({ entry }: { entry: FundActivity }) {
  const expense = entry.kind === 'Expense'
  const hasAmount = entry.kind !== 'CampaignUpdate'
  const Icon = expense ? ReceiptText : ClipboardCheck
  return <li className="funds-event" data-kind={entry.kind}>
    <span className="funds-event-marker" aria-hidden="true"><Icon size={17} /></span>
    <article className="funds-event-card">
      <header className="funds-event-meta">
        <time dateTime={entry.occurredAtUtc}>{dateFormat.format(new Date(entry.occurredAtUtc))}</time>
        <span>{expense ? 'Expense' : entry.kind === 'Transfer' ? 'Transfer to Organization' : 'Outcome'}</span>
      </header>
      <div className="funds-event-title">
        <h3>{entry.title}</h3>
        {hasAmount && <strong>{fundAmount(entry.amount, entry.currency)}</strong>}
      </div>
      <p className="funds-event-description">{entry.description}</p>
      {entry.outcome && <p className="funds-event-result">{entry.outcome}</p>}
      {!hasAmount && !!entry.photos?.length && <div className="funds-event-photos">
        {entry.photos.map(photo => <figure key={photo.imageUrl}>
          <a href={publicImageUrl(photo.imageUrl)} target="_blank" rel="noopener noreferrer" aria-label={photo.caption ? `View photo: ${photo.caption}` : `View photo for ${entry.title}`}>
            <img src={publicImageUrl(photo.imageUrl)} alt={photo.caption || entry.title} loading="lazy" referrerPolicy="no-referrer" />
          </a>
          {photo.caption && <figcaption>{photo.caption}</figcaption>}
        </figure>)}
      </div>}
      <footer className="funds-event-footer">
        <span>Reported by <strong>{entry.reportedBy}</strong></span>
        {expense && entry.hasDocument && entry.id > 0 && <a href={`${apiBaseUrl}/api/accountability/documents/${entry.id}`} target="_blank" rel="noopener noreferrer">View receipt<ArrowUpRight size={15} aria-hidden="true" /></a>}
        {!hasAmount && entry.detailsUrl && <Link to={entry.detailsUrl}>Read details<ArrowUpRight size={15} aria-hidden="true" /></Link>}
      </footer>
    </article>
  </li>
}
