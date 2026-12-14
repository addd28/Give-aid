import { useMemberAction, useMemberList } from './MemberCommunityHooks'
import { useUiText } from '../locales/ui'
import { lazy, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { ArrowUpRight, CalendarDays, Check, Plus } from 'lucide-react'
import { request } from '../api/request'
import { useResource } from '../api/useResource'
import { DataState, Pagination } from '../components/DataStates'
import type { PageResult } from '../shared/accounts'
import type { ProgrammeChoice, Registration } from '../shared/community'
import { registrationStatuses } from '../shared/community'
import { MemberDate, MemberDialog, MemberEmpty, MemberListFilter, MemberStatus } from './MemberCommunityUi'
const AdminRegistrationsPage = lazy(() => import('./AdminRegistrationsPage').then(module => ({ default: module.AdminRegistrationsPage })))

export function RegistrationsPage({ admin = false }: { admin?: boolean }) {
  return admin ? <AdminRegistrationsPage /> : <MemberRegistrationRoute />
}
function MemberRegistrationRoute() {
  const [params] = useSearchParams()
  const slug = params.get('programme') || ''
  return <MemberRegistrationsPage key={slug} slug={slug} />
}
type InterestDraft = { selected: ProgrammeChoice | null; message: string }
function eligible(row: ProgrammeChoice) { return ['Upcoming', 'Ongoing'].includes(row.status) && Date.parse(row.endsAtUtc) > Date.now() }

function MemberRegistrationsPage({ slug }: { slug: string }) {
  const t = useUiText()
  const list = useMemberList(registrationStatuses)
  const result = useResource<PageResult<Registration>>(`/api/registrations?${list.query}`)
  const [open, setOpen] = useState(!!slug)
  const [draft, setDraft] = useState<InterestDraft>({ selected: null, message: '' })
  const [created, setCreated] = useState(false)
  const action = useMemberAction()
  function submitted() {
    setOpen(false); setDraft({ selected: null, message: '' }); setCreated(true)
    list.update({ search: '', status: '', page: '' }); result.retry()
  }
  return <section className="member-activities">
    <header className="member-section-heading"><div><h2>My Activities</h2><p>Follow your registrations and find your next way to help.</p></div><button type="button" className="button button-primary" onClick={() => setOpen(true)}><Plus size={17} aria-hidden="true" />Register Your Interest</button></header>
    {created && <p role="status" className="member-success"><Check size={17} aria-hidden="true" />Your registration has been submitted. The review status is shown below.</p>}
    {action.notice && <p role="status" className="member-success">{action.notice}</p>}{action.error && <p role="alert" className="form-error">{action.error}</p>}
    <div className="member-records"><MemberListFilter {...list} statuses={registrationStatuses} onApply={list.apply} onClear={list.clear} placeholder="Search your activities" />
      <div className="member-results-heading"><h3>Your registrations</h3>{result.data && <span>{result.data.totalCount} {list.search || list.status ? 'matching results' : result.data.totalCount === 1 ? 'activity' : 'activities'}</span>}</div>
      <DataState {...result} english />{result.data && <>
        {!result.data.items.length ? <MemberEmpty icon={<CalendarDays size={28} />} title={list.search || list.status ? 'No matching activities' : 'Your next activity starts here'}>{list.search || list.status ? 'Try a different search or clear your filters.' : 'Choose an activity and send a short message to the organizer.'}</MemberEmpty> : <div className="member-activity-list">{result.data.items.map(row => <article className="member-activity-card" key={row.id}>
          <span className="member-record-icon" aria-hidden="true"><CalendarDays size={21} /></span><div className="member-activity-content"><div className="member-record-title"><h3><Link to={`/programmes/${row.programmeSlug}`}>{row.programmeTitle}</Link></h3><MemberStatus status={row.status} label={t(registrationStatuses[row.status])} /></div>
            <p className="member-record-date">Registered <MemberDate value={row.registeredAtUtc} />{row.reviewedAtUtc && <> · Reviewed <MemberDate value={row.reviewedAtUtc} /></>}</p>
            {row.message && <details className="member-registration-message"><summary>Your registration message</summary><p>{row.message}</p></details>}
            <div className="member-record-actions"><Link to={`/programmes/${row.programmeSlug}`}>View campaign<ArrowUpRight size={14} aria-hidden="true" /></Link>
              {row.canReapply && <button type="button" disabled={action.busy} onClick={() => action.run(() => request('/api/registrations', { method: 'POST', body: JSON.stringify({ programmeId: row.programmeId, message: row.message, rowVersion: row.rowVersion }) }), result.retry, 'Your registration has been submitted again.')}>Register Again</button>}
              {row.canCancel && <button type="button" className="member-cancel-action" disabled={action.busy} onClick={() => action.run(() => request(`/api/registrations/${row.id}/cancel`, { method: 'POST', body: JSON.stringify({ rowVersion: row.rowVersion }) }), result.retry, 'Your registration has been canceled.')}>Cancel Registration</button>}
            </div>
          </div>
        </article>)}</div>}
        {result.data.totalCount > 12 && <Pagination english page={list.page} totalCount={result.data.totalCount} pageSize={12} onChange={list.setPage} />}
      </>}
    </div>
    {open && <InterestComposer slug={slug} draft={draft} onChange={setDraft} onClose={() => setOpen(false)} onSubmitted={submitted} />}
  </section>
}

function InterestComposer({ slug, draft, onChange, onClose, onSubmitted }: { slug: string; draft: InterestDraft; onChange: (draft: InterestDraft) => void; onClose: () => void; onSubmitted: () => void }) {
  return slug ? <PresetComposer slug={slug} draft={draft} onChange={onChange} onClose={onClose} onSubmitted={onSubmitted} /> : <InterestForm draft={draft} onChange={onChange} onClose={onClose} onSubmitted={onSubmitted} />
}
function PresetComposer({ slug, ...props }: { slug: string; draft: InterestDraft; onChange: (draft: InterestDraft) => void; onClose: () => void; onSubmitted: () => void }) {
  const result = useResource<ProgrammeChoice>(`/api/programmes/${encodeURIComponent(slug)}`)
  return result.data ? <InterestForm {...props} preset={result.data} /> : <MemberDialog title="Register Your Interest" description="Choose an activity and tell us how you would like to help." busy={false} onClose={props.onClose}><div className="member-dialog-body"><DataState {...result} english /><button type="button" className="button" onClick={props.onClose}>Back to activities</button></div></MemberDialog>
}
function InterestForm({ preset, draft, onChange, onClose, onSubmitted }: { preset?: ProgrammeChoice; draft: InterestDraft; onChange: (draft: InterestDraft) => void; onClose: () => void; onSubmitted: () => void }) {
  const selected = draft.selected || preset || null
  const action = useMemberAction()
  return <MemberDialog title="Register Your Interest" description="Choose an activity and tell us how you would like to help." busy={action.busy} onClose={onClose}>
    <form className="member-compose-form" onSubmit={async event => {
      event.preventDefault(); if (!selected || !eligible(selected)) return
      if (await action.run(() => request('/api/registrations', { method: 'POST', body: JSON.stringify({ programmeId: selected.id, message: draft.message.trim() }) }), () => {}, '')) onSubmitted()
    }}><div className="member-dialog-body"><fieldset disabled={action.busy}>
      <ActivityPicker selected={selected} onChange={selected => onChange({ ...draft, selected })} />
      {selected && !eligible(selected) && <p className="form-error">This campaign is no longer accepting registrations. Please choose another campaign.</p>}
      <label>Interests / Message <span className="member-field-optional" aria-hidden="true">Optional</span><textarea aria-label="Interests / Message" name="message" maxLength={500} rows={3} placeholder="How would you like to help?" value={draft.message} onChange={event => onChange({ ...draft, message: event.target.value })} /></label>
      <p className="member-compose-hint">The organizer may use your profile contact details to follow up. <Link to="/user/profile">Update My Profile</Link></p>
    </fieldset>{action.error && <p role="alert" className="form-error">{action.error}</p>}</div><footer className="member-dialog-actions"><button type="button" className="button" disabled={action.busy} onClick={onClose}>Cancel</button><button className="button button-primary" disabled={action.busy || !selected || !eligible(selected)}>{action.busy ? 'Submitting…' : 'Submit Registration'}</button></footer></form>
  </MemberDialog>
}

function ActivityPicker({ selected, onChange }: { selected: ProgrammeChoice | null; onChange: (row: ProgrammeChoice) => void }) {
  const [search, setSearch] = useState('')
  return <div className="member-activity-picker"><label>Find a Campaign<input data-autofocus type="search" maxLength={100} placeholder="Search activity names" value={search} onChange={event => setSearch(event.target.value)} /></label><ActivityChoices key={search} search={search} selected={selected} onChange={onChange} /></div>
}
function ActivityChoices({ search, selected, onChange }: { search: string; selected: ProgrammeChoice | null; onChange: (row: ProgrammeChoice) => void }) {
  const [page, setPage] = useState(1)
  const [previous, setPrevious] = useState<ProgrammeChoice[]>([])
  const upcoming = useResource<PageResult<ProgrammeChoice>>(`/api/programmes?page=${page}&pageSize=12&status=Upcoming&search=${encodeURIComponent(search)}`)
  const ongoing = useResource<PageResult<ProgrammeChoice>>(`/api/programmes?page=${page}&pageSize=12&status=Ongoing&search=${encodeURIComponent(search)}`)
  const choices = [...new Map([...previous, ...(upcoming.data?.items || []), ...(ongoing.data?.items || [])].filter(eligible).map(row => [row.id, row])).values()]
  const loading = upcoming.loading || ongoing.loading
  const hasMore = (upcoming.data?.totalCount || 0) > page * 12 || (ongoing.data?.totalCount || 0) > page * 12
  return <><label>Choose an activity<select value={selected?.id || ''} onChange={event => { const row = choices.find(row => row.id === Number(event.target.value)); if (row) onChange(row) }}><option value="" disabled>{loading ? 'Loading activities…' : 'Select an activity'}</option>{selected && !choices.some(row => row.id === selected.id) && <option value={selected.id}>{selected.title}</option>}{choices.map(row => <option value={row.id} key={row.id}>{row.title}</option>)}</select></label>
    <DataState loading={loading} error={upcoming.error || ongoing.error} retry={() => { upcoming.retry(); ongoing.retry() }} english />
    {!loading && !upcoming.error && !ongoing.error && !choices.length && <p className="member-compose-hint">No open activities match this search.</p>}
    {hasMore && <button type="button" className="member-load-activities" disabled={loading || !!upcoming.error || !!ongoing.error} onClick={() => { setPrevious(choices); setPage(value => value + 1) }}>Show more activities</button>}
  </>
}
