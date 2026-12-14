import { Link } from 'react-router-dom'
import { ArrowRight, ArrowUpRight, Building2 } from 'lucide-react'
import { useResource } from '../../api/useResource'
import { DataState } from '../DataStates'
import type { DirectoryEntry, PageResult } from '../../shared/accounts'
import { SectionFrame } from './SectionFrame'

function monogram(name: string) {
  const cleaned = name.replace(/^\[[^\]]+\]\s*/, '').trim()
  const words = cleaned.split(/\s+/).filter(Boolean)
  if (words.length >= 2) return (words[0][0] + words[1][0]).toUpperCase()
  return cleaned.slice(0, 2).toUpperCase() || 'NG'
}

export function NgoSection() {
  const result = useResource<PageResult<DirectoryEntry>>('/api/ngos?pageSize=4')

  return (
    <SectionFrame id="ngo-community">
      <div className="flex flex-wrap items-end justify-between gap-6">
        <div className="max-w-[660px]">
          <p className="font-mono-ticker text-[11px] font-semibold uppercase tracking-[0.12em] text-[var(--text-muted)]">
            PARTNER ORGANIZATIONS
          </p>
          <h2 className="headline-m mt-2 text-balance">
            Meet the organizations turning care into action.
          </h2>
          <p className="body-m mt-2.5 text-[var(--text-muted)]">
            Explore the nonprofit teams designing programs, publishing progress updates, and supporting local communities.
          </p>
        </div>

        <Link
          to="/ngos"
          className="group inline-flex items-center gap-2 rounded-full border border-[var(--border-subtle)] bg-[var(--surface-card)] px-4 py-2.5 text-[13.5px] font-semibold text-[var(--action-primary)] shadow-[0_2px_10px_var(--shadow-soft)] transition-all duration-200 hover:border-[var(--border-control)] hover:bg-[var(--surface-soft)] hover:no-underline"
        >
          <span>NGO Directory</span>
          <ArrowRight className="size-4 transition-transform duration-200 group-hover:translate-x-0.5" aria-hidden="true" />
        </Link>
      </div>

      <DataState {...result} english />

      {result.data && (
        <>
          {!result.data.items.length && (
            <p className="data-message">No organizations have been published yet.</p>
          )}

          <div className="mt-8 grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-4">
            {result.data.items.map(ngo => (
              <article
                key={ngo.id}
                className="group relative flex min-w-0 flex-col rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-6 shadow-[0_4px_18px_var(--shadow-soft)] transition-all duration-200 hover:-translate-y-1 hover:border-[var(--border-control)] hover:shadow-[0_16px_36px_var(--shadow-panel)]"
              >
                <div className="flex items-start justify-between gap-3">
                  {ngo.logoUrl ? (
                    <div className="flex h-11 max-w-[140px] items-center rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-canvas)] px-3 py-1.5">
                      <img
                        className="h-full w-auto object-contain"
                        src={ngo.logoUrl}
                        alt=""
                        loading="lazy"
                        referrerPolicy="no-referrer"
                      />
                    </div>
                  ) : (
                    <div
                      aria-hidden="true"
                      className="flex size-11 shrink-0 items-center justify-center rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-soft)] font-mono-ticker text-[13px] font-semibold tracking-wider text-[var(--action-primary)] transition-colors duration-200 group-hover:bg-[var(--action-primary)] group-hover:text-[var(--on-primary)]"
                    >
                      {monogram(ngo.name)}
                    </div>
                  )}

                  <Link
                    to={'/ngos/' + ngo.slug}
                    tabIndex={-1}
                    aria-hidden="true"
                    className="flex size-8 shrink-0 items-center justify-center rounded-full border border-[var(--border-subtle)] bg-[var(--surface-canvas)] text-[var(--text-muted)] transition-all duration-200 group-hover:border-[var(--action-primary)] group-hover:bg-[var(--action-primary)] group-hover:text-[var(--on-primary)]"
                  >
                    <ArrowUpRight className="size-4" />
                  </Link>
                </div>

                <div className="mt-4 inline-flex items-center gap-1.5 text-[11px] font-medium text-[var(--text-muted)]">
                  <Building2 className="size-3.5 text-[var(--action-primary)]" aria-hidden="true" />
                  <span>Partner Nonprofit</span>
                </div>

                <h3 className="mt-2 text-[17px] font-semibold leading-snug tracking-[-0.015em] text-[var(--heading)]">
                  <Link to={'/ngos/' + ngo.slug} className="hover:underline">
                    {ngo.name}
                  </Link>
                </h3>

                {ngo.description && (
                  <p className="mt-2.5 line-clamp-3 text-[13.5px] leading-relaxed text-[var(--text-muted)]">
                    {ngo.description}
                  </p>
                )}

                <div className="mt-auto pt-5">
                  <Link
                    to={'/ngos/' + ngo.slug}
                    className="inline-flex w-full items-center justify-between border-t border-[var(--border-subtle)] pt-3.5 text-[13px] font-semibold text-[var(--action-primary)] transition-colors hover:text-[var(--action-hover)] hover:no-underline"
                  >
                    <span>View Details &amp; Campaigns</span>
                    <ArrowRight
                      className="size-4 transition-transform duration-200 group-hover:translate-x-1"
                      aria-hidden="true"
                    />
                  </Link>
                </div>
              </article>
            ))}
          </div>
        </>
      )}
    </SectionFrame>
  )
}
