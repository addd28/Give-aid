import { Building2, CheckCircle2, HeartHandshake, Layers } from 'lucide-react'
import { useResource } from '../../api/useResource'
import { DataState } from '../DataStates'
import { money } from '../../shared/website'
import { SectionFrame } from './SectionFrame'

interface Statistics {
  totalDonations: string
  activeCampaigns: number
  ngoPartners: number
  completedProjects: number
  currency: string
}

export function StatisticsSection() {
  const result = useResource<Statistics>('/api/statistics')
  const stats = result.data

  const cards = stats
    ? [
        {
          label: 'Total Donations',
          value: money(stats.totalDonations, stats.currency),
          detail: 'Confirmed public campaign contributions',
          icon: HeartHandshake,
          featured: true,
        },
        {
          label: 'Active Campaigns',
          value: stats.activeCampaigns,
          detail: 'Ongoing initiatives accepting support',
          icon: Layers,
          featured: false,
        },
        {
          label: 'NGO Partners',
          value: stats.ngoPartners,
          detail: 'Verified nonprofit organizations',
          icon: Building2,
          featured: false,
        },
        {
          label: 'Completed Projects',
          value: stats.completedProjects,
          detail: 'Finished community milestones',
          icon: CheckCircle2,
          featured: false,
        },
      ]
    : []

  return (
    <SectionFrame id="giving-in-numbers" className="pt-4 md:pt-8 lg:pt-10">
      <div className="theme-inverse relative overflow-hidden rounded-3xl border border-[var(--action-pressed)] bg-[var(--action-primary)] p-7 text-[var(--text-inverse)] shadow-[0_24px_60px_-24px_var(--shadow-panel)] sm:p-10 lg:p-14">
        {/* Subtle decorative depth */}
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-0 bg-[radial-gradient(circle_at_92%_14%,rgba(231,170,141,0.22),transparent_42%),radial-gradient(circle_at_10%_92%,rgba(250,247,240,0.08),transparent_48%)]"
        />
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-0 opacity-20 [background-image:radial-gradient(rgba(250,247,240,0.45)_1px,transparent_1px)] [background-size:22px_22px]"
        />

        <div className="relative z-10">
          <div className="flex flex-wrap items-end justify-between gap-6">
            <div className="max-w-[640px]">
              <span className="inline-flex items-center gap-2 rounded-full border border-white/15 bg-white/10 px-3 py-1 font-mono-ticker text-[10.5px] font-semibold uppercase tracking-[0.12em] text-[var(--text-inverse)]">
                <span className="size-1.5 rounded-full bg-[var(--accent)]" aria-hidden="true" />
                PUBLIC IMPACT OVERVIEW
              </span>
              <h2 className="headline-m mt-4 text-[var(--text-inverse)]">
                Our community, in numbers.
              </h2>
              <p className="body-m mt-3 text-[var(--text-inverse-muted)]">
                Donation totals show recorded USD contributions to public campaigns. Give-AID
                support is reported separately. Campaign updates describe outcomes reported by each
                organizer.
              </p>
            </div>
          </div>

          {result.error || result.loading ? (
            <div className="mt-8 rounded-2xl bg-[var(--surface-card)] p-5 text-[var(--text-primary)]">
              <DataState {...result} english />
            </div>
          ) : null}

          {stats && (
            <dl className="mt-9 grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
              {cards.map(({ label, value, detail, icon: Icon, featured }) => (
                <div
                  key={label}
                  className={`flex min-w-0 flex-col justify-between rounded-2xl border p-6 backdrop-blur-xs transition-colors duration-200 ${
                    featured
                      ? 'border-[var(--accent)]/45 bg-white/[0.12] hover:bg-white/[0.15]'
                      : 'border-white/15 bg-white/[0.07] hover:bg-white/[0.11]'
                  }`}
                >
                  <div className="flex items-center justify-between gap-3">
                    <dt className="font-mono-ticker text-[11px] font-semibold uppercase tracking-[0.09em] text-[var(--text-inverse-muted)]">
                      {label}
                    </dt>
                    <span
                      aria-hidden="true"
                      className={`flex size-9 shrink-0 items-center justify-center rounded-xl ${
                        featured
                          ? 'bg-[var(--accent)] text-[var(--on-accent)]'
                          : 'bg-white/12 text-[var(--accent)]'
                      }`}
                    >
                      <Icon className="size-4" />
                    </span>
                  </div>

                  <dd className="mt-5 break-words text-[30px] font-semibold leading-none tracking-tight text-white tabular-nums lg:text-[34px]">
                    {value}
                  </dd>

                  <p className="mt-3 text-[12.5px] leading-snug text-[var(--text-inverse-muted)]/90">
                    {detail}
                  </p>
                </div>
              ))}
            </dl>
          )}
        </div>
      </div>
    </SectionFrame>
  )
}
