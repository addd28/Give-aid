import { useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { Calendar, Check, Copy, ExternalLink, Mail, Phone, RotateCcw, Search, X } from 'lucide-react'
import { request } from '../api/request'
import { useResource } from '../api/useResource'
import { DataState, Pagination } from '../components/DataStates'
import { StatusBadge } from '../components/StatusBadge'
import type { PageResult } from '../shared/accounts'
import type { ProgrammeChoice, Registration } from '../shared/community'
import { registrationStatuses } from '../shared/community'
import { dateTime } from '../shared/website'
import { initials } from '../workspace/types'
import { GalleryProgrammeSelect } from './GalleryUi'
import { useCommunityAction } from './useCommunityAction'
import './registrations-admin.css'

interface RegistrationPage extends PageResult<Registration> {
  summary: { total: number; pending: number; approved: number; rejected: number; cancelled: number }
}

function CampaignFilter({ id, onChange }: { id: string | null; onChange: (row: ProgrammeChoice | null) => void }) {
  return id ? <SelectedCampaignFilter key={id} id={id} onChange={onChange} />
    : <GalleryProgrammeSelect label="Filter by Campaign" selected={null} onChange={onChange} allowClear />
}

function SelectedCampaignFilter({ id, onChange }: { id: string; onChange: (row: ProgrammeChoice | null) => void }) {
  const campaign = useResource<ProgrammeChoice>(`/api/admin/programmes/${encodeURIComponent(id)}`)
  return <><DataState {...campaign} />{campaign.data
    ? <GalleryProgrammeSelect label="Filter by Campaign" selected={campaign.data} onChange={onChange} allowClear />
    : <button className="button button-outline" type="button" onClick={() => onChange(null)}>Clear Campaign Filter</button>}</>
}

function contactLinks(row: Registration) {
  const subject = `Your registration for ${row.programmeTitle}`
  const body = `Hello ${row.userName},\n\nI am contacting you about your registration for ${row.programmeTitle}.\n\nBest regards,\nGive-AID team`
  const query = new URLSearchParams({ subject, body })
  const gmail = new URL('https://mail.google.com/mail/')
  gmail.search = new URLSearchParams({ view: 'cm', fs: '1', to: row.userEmail, su: subject, body }).toString()
  const phone = row.userPhone?.trim()
  // Keep a displayed phone as entered; only dial conventional phone characters.
  const dial = phone && /^\+?[\d\s().-]+$/.test(phone) ? phone.replace(/[^+\d]/g, '') : null
  return { email: `mailto:${encodeURIComponent(row.userEmail)}?${query}`, gmail: gmail.href, phone, dial }
}

export function AdminRegistrationsPage() {
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const programmeId = params.get('programmeId')
  const search = params.get('search') || ''
  const status = params.get('status') || ''
  const query = new URLSearchParams({ page: String(page), pageSize: '12', search, status })
  if (programmeId) query.set('programmeId', programmeId)
  const result = useResource<RegistrationPage>(`/api/admin/registrations?${query}`)
  const action = useCommunityAction()
  const [copyNotice, setCopyNotice] = useState('')
  const [copiedId, setCopiedId] = useState<number | null>(null)
  const hasFilters = Boolean(programmeId || search || status)

  function change(values: Record<string, string>) {
    const next = new URLSearchParams(params)
    next.delete('page')
    for (const [key, value] of Object.entries(values)) {
      if (value) next.set(key, value)
      else next.delete(key)
    }
    setCopyNotice(''); setCopiedId(null); setParams(next)
  }

  function resetFilters() {
    setCopyNotice(''); setCopiedId(null); setParams(new URLSearchParams())
  }

  async function copyEmail(id: number, email: string) {
    try {
      await navigator.clipboard.writeText(email)
      setCopiedId(id)
      setCopyNotice('Email copied.')
    } catch {
      setCopyNotice('Select and copy the displayed email address.')
    }
  }

  const summaryItems = result.data?.summary ? ([
    { key: '', label: 'Total Registrations', count: result.data.summary.total, tone: 'all' },
    { key: 'Pending', label: 'Pending Review', count: result.data.summary.pending, tone: 'pending' },
    { key: 'Approved', label: 'Approved', count: result.data.summary.approved, tone: 'approved' },
    { key: 'Rejected', label: 'Rejected', count: result.data.summary.rejected, tone: 'rejected' },
    { key: 'Cancelled', label: 'Canceled', count: result.data.summary.cancelled, tone: 'cancelled' },
  ] as const) : null

  return (
    <section className="admin-registrations">
      {/* Clickable KPI status bar */}
      {summaryItems && (
        <div className="reg-summary" role="group" aria-label="Registration Summary">
          {summaryItems.map(item => {
            const active = status === item.key
            return (
              <button
                key={item.label}
                type="button"
                className={`reg-stat-card reg-stat-card--${item.tone}${active ? ' is-active' : ''}`}
                aria-pressed={active}
                onClick={() => change({ status: item.key })}
              >
                <span className="reg-stat-top">
                  <span className="reg-stat-dot" aria-hidden="true" />
                  <span>{item.label}</span>
                </span>
                <strong>{item.count}</strong>
              </button>
            )
          })}
        </div>
      )}

      {/* Unified filter toolbar */}
      <div className="reg-filter-card">
        <div className="reg-campaign-picker">
          <CampaignFilter id={programmeId} onChange={row => change({ programmeId: row ? String(row.id) : '' })} />
        </div>

        <form
          className="reg-search-row"
          key={`${search}:${status}`}
          onSubmit={event => {
            event.preventDefault()
            const fields = new FormData(event.currentTarget)
            change({ search: String(fields.get('search') || '').trim(), status: String(fields.get('status') || '') })
          }}
        >
          <label className="reg-search-field">
            <span>Search name, email, phone, or campaign</span>
            <span className="reg-search-input-wrap">
              <Search size={15} aria-hidden="true" />
              <input
                type="search"
                name="search"
                maxLength={100}
                placeholder="Type member name, email, or campaign…"
                defaultValue={search}
              />
            </span>
          </label>

          <label className="reg-status-field">
            <span>Status</span>
            <select
              name="status"
              defaultValue={status}
              onChange={event => change({ status: event.target.value })}
            >
              <option value="">All</option>
              {Object.entries(registrationStatuses).map(([value, label]) => (
                <option key={value} value={value}>{label}</option>
              ))}
            </select>
          </label>

          <div className="reg-filter-actions">
            <button className="button button-primary" type="submit">Filter Results</button>
            {hasFilters && (
              <button className="button button-outline" type="button" onClick={resetFilters}>
                <RotateCcw size={14} aria-hidden="true" /> Reset
              </button>
            )}
          </div>
        </form>
      </div>

      {action.notice && <p role="status" className="data-message reg-banner">{action.notice}</p>}
      {copyNotice && <p role="status" className="data-message reg-banner">{copyNotice}</p>}

      <DataState {...result} />

      {result.data && (
        <>
          <div className="reg-results-bar">
            <p role="status">
              {result.data.totalCount} matching {result.data.totalCount === 1 ? 'registration' : 'registrations'}
              {result.data.items.length > 0 && ` · Showing ${(page - 1) * 12 + 1}–${(page - 1) * 12 + result.data.items.length}.`}
            </p>
            <span className="reg-results-hint">Approval records eligibility · Contact details reflect current member profile</span>
          </div>

          {!result.data.items.length ? (
            <div className="reg-empty-state">
              <p className="data-message">No matching registrations yet.</p>
              {hasFilters && (
                <button className="button button-outline" type="button" onClick={resetFilters}>
                  <RotateCcw size={14} aria-hidden="true" /> Clear all filters
                </button>
              )}
            </div>
          ) : (
            <div className="reg-list">
              {result.data.items.map(row => {
                const contact = contactLinks(row)
                return (
                  <article
                    className={`community-card registration-person reg-card reg-card--${row.status.toLowerCase()}`}
                    key={row.id}
                  >
                    <header className="reg-card-header">
                      <div className="reg-person-id">
                        <span className="reg-avatar" aria-hidden="true">{initials(row.userName)}</span>
                        <div className="reg-person-titles">
                          <h3>{row.userName}</h3>
                          <p className="reg-campaign-line">
                            Campaign:{' '}
                            <Link to={`/admin/programmes/${row.programmeId}/edit`}>
                              {row.programmeTitle}
                            </Link>
                          </p>
                        </div>
                      </div>
                      <div className="reg-card-status">
                        <StatusBadge status={row.status}>{registrationStatuses[row.status]}</StatusBadge>
                      </div>
                    </header>

                    <dl className="reg-meta-grid">
                      <div>
                        <dt><Mail size={13} aria-hidden="true" /> Email</dt>
                        <dd><a href={contact.email}>{row.userEmail}</a></dd>
                      </div>
                      <div>
                        <dt><Phone size={13} aria-hidden="true" /> Phone</dt>
                        <dd>{contact.dial ? <a href={`tel:${contact.dial}`}>{contact.phone}</a> : contact.phone || 'Not provided'}</dd>
                      </div>
                      <div>
                        <dt><Calendar size={13} aria-hidden="true" /> Registration Date</dt>
                        <dd>{dateTime(row.registeredAtUtc)}</dd>
                      </div>
                    </dl>

                    {row.message && (
                      <p className="reg-note">
                        <strong>Preferences:</strong> {row.message}
                      </p>
                    )}

                    {row.reviewedAtUtc && (
                      <p className="reg-reviewed-meta">
                        Reviewed by <strong>{row.reviewerName}</strong> at {dateTime(row.reviewedAtUtc)}
                      </p>
                    )}

                    <footer className="reg-card-footer">
                      <div className="reg-contact-actions">
                        <a className="reg-util-btn" href={contact.email}>
                          <Mail size={13} aria-hidden="true" /> Send Email
                        </a>
                        <a className="reg-util-btn" href={contact.gmail} target="_blank" rel="noopener noreferrer">
                          <ExternalLink size={13} aria-hidden="true" /> Open Gmail
                        </a>
                        <button
                          className={`reg-util-btn${copiedId === row.id ? ' is-copied' : ''}`}
                          type="button"
                          onClick={() => copyEmail(row.id, row.userEmail)}
                        >
                          {copiedId === row.id ? <Check size={13} aria-hidden="true" /> : <Copy size={13} aria-hidden="true" />}
                          Copy Email
                        </button>
                        {contact.dial && (
                          <a className="reg-util-btn" href={`tel:${contact.dial}`}>
                            <Phone size={13} aria-hidden="true" /> Call
                          </a>
                        )}
                      </div>

                      {row.status !== 'Cancelled' && (
                        <div className="reg-decision-actions">
                          <button
                            className="button reg-btn-approve"
                            type="button"
                            disabled={action.busy || row.status === 'Approved'}
                            onClick={() => action.run(
                              () => request(`/api/admin/registrations/${row.id}`, { method: 'PUT', body: JSON.stringify({ status: 'Approved', rowVersion: row.rowVersion }) }),
                              result.retry,
                            )}
                          >
                            <Check size={14} aria-hidden="true" /> Approve
                          </button>
                          <button
                            className="button reg-btn-reject"
                            type="button"
                            disabled={action.busy || row.status === 'Rejected'}
                            onClick={() => action.run(
                              () => request(`/api/admin/registrations/${row.id}`, { method: 'PUT', body: JSON.stringify({ status: 'Rejected', rowVersion: row.rowVersion }) }),
                              result.retry,
                            )}
                          >
                            <X size={14} aria-hidden="true" /> Reject
                          </button>
                        </div>
                      )}
                    </footer>
                  </article>
                )
              })}
            </div>
          )}

          <Pagination page={page} totalCount={result.data.totalCount} pageSize={12} onChange={value => change({ page: String(value) })} />
        </>
      )}
    </section>
  )
}
