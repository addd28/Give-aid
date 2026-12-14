import { StatusBadge } from '../components/StatusBadge'
import type { ReactNode } from 'react'
import type { LucideIcon } from 'lucide-react'
import { ArrowUpRight, Building2, HeartHandshake, Layers, MessageSquare, Plus, RefreshCw, Users, Wallet, ClipboardCheck, FileText, CreditCard } from 'lucide-react'
import { Link } from 'react-router-dom'
import { useResource } from '../api/useResource'
import { DataState } from '../components/DataStates'
import { donationStatuses } from '../shared/donations'
import { programmeStatuses } from '../shared/website'
import { queryStatuses } from '../shared/community'
import { money } from '../shared/website'
import type { AdminDashboard, DashboardDay, DashboardDonation, DashboardQuery } from './types'
import { initials, shortDate, shortTime } from './types'

function compactCode(code: string) {
  return code.length > 12 ? `${code.slice(0, 8)}…` : code
}

function Metric({ label, value, note, icon: Icon, to, accent = false }: { label: string; value: string; note: string; icon: LucideIcon; to: string; accent?: boolean }) {
  return (
    <Link className={`dashboard-metric${accent ? ' dashboard-metric--accent' : ''}`} to={to}>
      <div className="dashboard-metric-top">
        <span>{label}</span>
        <span className="dashboard-metric-icon" aria-hidden="true"><Icon size={18} /></span>
      </div>
      <strong>{value}</strong>
      <div className="dashboard-metric-bottom">
        <span>{note}</span>
        <ArrowUpRight size={15} aria-hidden="true" />
      </div>
    </Link>
  )
}

function Panel({ title, note, action, children, className = '' }: { title: string; note?: string; action?: ReactNode; children: ReactNode; className?: string }) {
  return (
    <section className={`dashboard-panel ${className}`}>
      <header className="dashboard-panel-heading">
        <div>
          <h2>{title}</h2>
          {note && <p>{note}</p>}
        </div>
        {action}
      </header>
      {children}
    </section>
  )
}

function Toolbar({ loading, retry, date }: { loading: boolean; retry: () => void; date?: string }) {
  return (
    <div className="dashboard-toolbar">
      <p>
        {date && <time dateTime={date}>Updated {shortTime(date)} · {shortDate(date)} (Vietnam time)</time>}
        <span className="dashboard-demo-note">PayPal Sandbox</span>
      </p>
      <div className="dashboard-toolbar-actions">
        <button type="button" className="button button-outline" onClick={retry} disabled={loading}>
          <RefreshCw size={14} className={loading ? 'animate-spin' : undefined} aria-hidden="true" />
          {loading ? 'Refreshing…' : 'Refresh'}
        </button>
        <Link className="button button-outline" to="/admin/posts/new?kind=VolunteerOpening">
          <Plus size={15} aria-hidden="true" /> New volunteer opening
        </Link>
        <Link className="button button-primary" to="/admin/programmes/new">
          <Plus size={15} aria-hidden="true" /> New campaign
        </Link>
      </div>
    </div>
  )
}

function LoadingMetrics() {
  return (
    <div className="dashboard-metrics" aria-label="Loading statistics">
      {[0, 1, 2, 3].map(i => <div className="dashboard-metric dashboard-loading" key={i}><span /><strong /><span /></div>)}
    </div>
  )
}

function AllLink({ to, children = 'View All' }: { to: string; children?: ReactNode }) {
  return <Link className="dashboard-all-link" to={to}>{children}<ArrowUpRight size={14} aria-hidden="true" /></Link>
}

function DonationTable({ rows }: { rows: DashboardDonation[] }) {
  if (!rows.length) return <p className="dashboard-empty">New donations will appear here.</p>
  return (
    <div className="dashboard-donation-list">
      {rows.map(row => (
        <Link to={`/admin/donations/${row.id}`} key={row.id}>
          <span className="dashboard-donor-avatar" aria-hidden="true">{initials(row.donorName)}</span>
          <div className="dashboard-donation-meta">
            <strong>{row.donorName}</strong>
            <small>
              <span className="dashboard-code-chip" title={row.donationCode}>{compactCode(row.donationCode)}</span>
              <span className="dashboard-donation-target">{row.targetName}</span>
            </small>
          </div>
          <div className="dashboard-donation-amount">
            <strong className="dashboard-table-money">{money(row.amount, row.currency || 'USD')}</strong>
            <StatusBadge status={row.status}>{donationStatuses[row.status as keyof typeof donationStatuses]}</StatusBadge>
          </div>
        </Link>
      ))}
    </div>
  )
}

function QueryList({ rows }: { rows: DashboardQuery[] }) {
  return rows.length ? (
    <div className="dashboard-query-list">
      {rows.map(row => (
        <Link key={row.id} to={`/admin/queries/${row.id}`}>
          <span className="dashboard-query-icon"><MessageSquare size={17} aria-hidden="true" /></span>
          <div>
            <strong>{row.subject}</strong>
            <p>{row.userName} · {shortDate(row.createdAtUtc)}</p>
            <StatusBadge status={row.status}>{queryStatuses[row.status as keyof typeof queryStatuses]}</StatusBadge>
          </div>
          <ArrowUpRight size={15} aria-hidden="true" />
        </Link>
      ))}
    </div>
  ) : <p className="dashboard-empty">No open support requests.</p>
}

function sumAmounts(days: DashboardDay[]) {
  const cents = days.reduce((total, day) => {
    const [whole, fraction = ''] = day.amount.split('.')
    return total + BigInt(whole) * 100n + BigInt(fraction.padEnd(2, '0'))
  }, 0n)
  return `${cents / 100n}.${String(cents % 100n).padStart(2, '0')}`
}

function GivingChart({ days }: { days: DashboardDay[] }) {
  const maximum = Math.max(0.01, ...days.map(day => Number(day.amount)))
  const totalCount = days.reduce((total, day) => total + day.count, 0)
  return (
    <>
      <div className="dashboard-chart-total">
        <strong>{money(sumAmounts(days), 'USD')}</strong>
        <span>{totalCount} confirmed {totalCount === 1 ? 'donation' : 'donations'}</span>
      </div>
      <figure className="dashboard-chart" aria-label="Confirmed Donation Amount by Day">
        <div className="dashboard-chart-bars">
          {days.map(day => {
            const pct = (Number(day.amount) / maximum) * 100
            return (
              <div className="dashboard-chart-column" key={day.date}>
                <div className="dashboard-chart-track">
                  <div
                    className={`dashboard-chart-bar${Number(day.amount) > 0 ? ' is-filled' : ''}`}
                    style={{ height: `${pct}%` }}
                  >
                    <span>{money(day.amount, 'USD')}</span>
                  </div>
                </div>
                <span>{day.date.slice(5, 7)}/{day.date.slice(8)}</span>
                <span className="sr-only">{money(day.amount, 'USD')}, {day.count} donations</span>
              </div>
            )
          })}
        </div>
        <figcaption>
          Dates use Vietnam time.{totalCount === 0 && ' No confirmed payments recorded in the past 7 days.'}
        </figcaption>
      </figure>
      <details className="dashboard-daily">
        <summary>Daily totals</summary>
        <dl>
          {days.map(day => (
            <div key={day.date}>
              <dt><time dateTime={day.date}>{day.date.slice(5, 7)}/{day.date.slice(8)}</time></dt>
              <dd>{money(day.amount, 'USD')} <small>· {day.count} donations</small></dd>
            </div>
          ))}
        </dl>
      </details>
    </>
  )
}

export function AdminDashboardPage() {
  const result = useResource<AdminDashboard>('/api/admin/dashboard', { keepPreviousData: true })
  const row = result.data
  const totalProgrammes = row?.programmes.reduce((total, item) => total + item.count, 0) || 0
  const ongoing = row?.programmes.find(item => item.status === 'Ongoing')?.count || 0
  const tasks = row ? [
    { to: '/admin/registrations?status=Pending', icon: ClipboardCheck, label: 'Pending Registrations', count: row.pendingRegistrationCount },
    { to: '/admin/queries', icon: MessageSquare, label: 'Open support requests', count: row.openQueryCount },
    { to: '/admin/donations?needsReview=true', icon: CreditCard, label: 'Processing payments', count: row.processingPaymentCount },
    { to: '/admin/content', icon: FileText, label: 'Draft pages', count: row.draftPageCount },
  ] : []
  const attentionTotal = tasks.reduce((total, task) => total + task.count, 0)

  const destinationRows = row ? [
    { label: 'Donate to Give-AID', amount: Number(row.donations.giveAidPaidAmount || '0'), display: money(row.donations.giveAidPaidAmount || '0', 'USD') },
    { label: 'Campaigns', amount: Number(row.donations.programmePaidAmount || '0'), display: money(row.donations.programmePaidAmount, 'USD') },
    { label: 'Cause funds', amount: Number(row.donations.generalCausePaidAmount || '0'), display: money(row.donations.generalCausePaidAmount, 'USD') },
  ] : []
  const destinationMax = Math.max(0.01, ...destinationRows.map(item => item.amount))

  return (
    <div className="account-dashboard">
      <Toolbar loading={result.loading} retry={result.retry} date={row?.generatedAtUtc} />
      <DataState {...result} loading={result.loading && !row} />
      {result.loading && !row && <LoadingMetrics />}
      {row && (
        <>
          <div className="dashboard-metrics">
            <Metric accent label="Confirmed Donation Total" value={money(row.donations.paidAmount, 'USD')} note="USD reporting total" icon={Wallet} to="/admin/donations?status=Paid" />
            <Metric label="Confirmed Donations" value={row.donations.paidCount.toLocaleString('en-US')} note={`${row.donations.totalCount} donations created`} icon={HeartHandshake} to="/admin/donations?status=Paid" />
            <Metric label="Active Campaigns" value={String(ongoing)} note={`${totalProgrammes} campaigns across all statuses`} icon={Layers} to="/admin/programmes?status=Ongoing" />
            <Metric label="Accounts" value={String(row.userCount)} note={`${row.activeUserCount} active accounts`} icon={Users} to="/admin/users" />
          </div>

          <div className="dashboard-columns dashboard-priority">
            <Panel
              title="Needs attention"
              note={attentionTotal > 0 ? `${attentionTotal} items waiting for review` : 'All queues are up to date'}
              className="dashboard-task-panel"
            >
              <div className="dashboard-tasks">
                {tasks.map(task => (
                  <Link to={task.to} key={task.to}>
                    <span className="dashboard-task-icon"><task.icon size={17} aria-hidden="true" /></span>
                    <strong>{task.label}</strong>
                    <span className={task.count ? 'task-count task-count--active' : 'task-count'}>{task.count}</span>
                    <ArrowUpRight size={15} aria-hidden="true" />
                  </Link>
                ))}
              </div>
            </Panel>

            <Panel title="Donation activity" note="Confirmed payments in the past 7 days" action={<AllLink to="/admin/donations">View donations</AllLink>}>
              <GivingChart days={row.givingTrend} />
            </Panel>
          </div>

          <div className="dashboard-columns">
            <Panel title="Recent donations" note="Latest recorded contributions" action={<AllLink to="/admin/donations" />}>
              <DonationTable rows={row.recentDonations} />
            </Panel>

            <Panel title="Campaign status" note={`${totalProgrammes} campaigns`} action={<AllLink to="/admin/programmes" />}>
              <div className="dashboard-programme-statuses">
                {row.programmes.map(item => {
                  const label = programmeStatuses[item.status as keyof typeof programmeStatuses] || item.status
                  return (
                    <Link key={item.status} data-status={item.status} to={`/admin/programmes?status=${encodeURIComponent(item.status)}`}>
                      <span>{label}</span>
                      <strong>{item.count}</strong>
                      <progress aria-label={`Campaign count for ${label}`} max={Math.max(1, totalProgrammes)} value={item.count} />
                    </Link>
                  )
                })}
              </div>
              <div className="dashboard-small-stats">
                <Link to="/admin/ngos">
                  <span className="dashboard-small-stat-icon" aria-hidden="true"><Building2 size={16} /></span>
                  <div>
                    <strong>{row.activeNgoCount}</strong>
                    <span>Active nonprofits</span>
                  </div>
                </Link>
                <Link to="/admin/partners">
                  <span className="dashboard-small-stat-icon" aria-hidden="true"><Users size={16} /></span>
                  <div>
                    <strong>{row.activePartnerCount}</strong>
                    <span>Active partners</span>
                  </div>
                </Link>
              </div>
            </Panel>
          </div>

          <div className="dashboard-columns">
            <Panel title="Recent support requests" note="Latest open member threads" action={<AllLink to="/admin/queries" />}>
              <QueryList rows={row.recentQueries} />
            </Panel>

            <Panel title="Donation destinations" note="All-time confirmed donations" action={<AllLink to="/admin/funds">Fund ledger</AllLink>}>
              <div className="dashboard-destination">
                {destinationRows.map(item => (
                  <div key={item.label}>
                    <div className="dashboard-destination-top">
                      <span>{item.label}</span>
                      <strong>{item.display}</strong>
                    </div>
                    <div className="dashboard-destination-track" aria-hidden="true">
                      <span style={{ width: `${Math.min(100, (item.amount / destinationMax) * 100)}%` }} />
                    </div>
                  </div>
                ))}
              </div>
            </Panel>
          </div>
        </>
      )}
    </div>
  )
}
