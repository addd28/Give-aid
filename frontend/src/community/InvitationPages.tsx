import { useUiText } from '../locales/ui'
import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { request } from '../api/request'
import { useResource } from '../api/useResource'
import { DataState, Pagination } from '../components/DataStates'
import type { PageResult } from '../shared/accounts'
import type { Invitation, InvitationSettings } from '../shared/community'
import { invitationStatuses } from '../shared/community'
import type { Programme } from '../shared/website'
import { dateTime, fundraisingOpen } from '../shared/website'
import { CommunityFilter } from './CommunityShared'
import { useCommunityAction } from './useCommunityAction'
import { CampaignShare } from '../website/CampaignShare'
import { useCampaignRefresh } from '../api/useCampaignRefresh'

export function InvitationsPage({ admin = false }: { admin?: boolean }) {
  return admin ? <AdminInvitationHistory /> : <MemberSharing />
}

function MemberSharing() {
  const t = useUiText()
  const [params] = useSearchParams()
  const slug = params.get('programme')
  return <div className="member-sharing"><h2>{t("Invite a Friend")}</h2>
    <p>{t("Choose a recipient and select Send in Gmail, or copy the link to share it.")}</p>
    <section className="community-compose" aria-labelledby="share-giveaid-heading"><h3 id="share-giveaid-heading">{t("Share Give-AID")}</h3>
      <p>{t("Invite friends to discover Give-AID and community activities.")}</p><CampaignShare title="Give-AID" />
    </section>
    <section className="community-compose" aria-labelledby="share-programme-heading"><h3 id="share-programme-heading">{t("Choose a Campaign to Share")}</h3>
      {slug ? <PresetCampaignSharing key={slug} slug={slug} /> : <CampaignPickerSharing />}
    </section>
  </div>
}
function PresetCampaignSharing({ slug }: { slug: string }) {
  const t = useUiText()
  const result = useResource<Programme>(`/api/programmes/${encodeURIComponent(slug)}`)
  return <><DataState {...result} />{result.data && (canInvite(result.data) ? <CampaignPickerSharing key={result.data.slug} initial={result.data} /> : <><p className="data-message" role="status">This campaign is not currently open for donation invitations.</p><Link className="button" to="/user/invitations">{t("Choose Another Campaign")}</Link></>)}
    {result.error && <Link className="button" to="/user/invitations">{t("Choose Another Campaign")}</Link>}</>
}
// Invitation eligibility is narrower than sharing published campaign stories.
// Keep donation/payment rules unchanged, including independent fundraising dates.
function canInvite(row: Programme) {
  return ['Upcoming', 'Ongoing'].includes(row.status) && Date.parse(row.endsAtUtc) > Date.now() && fundraisingOpen(row)
}
function CampaignPickerSharing({ initial }: { initial?: Programme }) {
  const [selected, setSelected] = useState<Programme | null>(initial || null)
  return <><InviteCampaignPicker selected={selected} onChange={setSelected} />
    {selected && <SelectedCampaignSharing key={selected.slug} slug={selected.slug} />}
  </>
}
function InviteCampaignPicker({ selected, onChange }: { selected: Programme | null; onChange: (row: Programme) => void }) {
  const t = useUiText()
  const [search, setSearch] = useState('')
  return <section className="community-picker invite-campaign-picker"><label>{t("Find a Campaign")}<input type="search" maxLength={100} placeholder="Search campaigns accepting donations" value={search} onChange={event => setSearch(event.target.value)} /></label><p className="field-hint">Only upcoming or ongoing campaigns that have not ended and are accepting donations now.</p><InviteCampaignChoices key={search} search={search} selected={selected} onChange={onChange} /></section>
}
function InviteCampaignChoices({ search, selected, onChange }: { search: string; selected: Programme | null; onChange: (row: Programme) => void }) {
  const [page, setPage] = useState(1)
  const [previous, setPrevious] = useState<Programme[]>([])
  const upcoming = useResource<PageResult<Programme>>(`/api/programmes?page=${page}&pageSize=6&status=Upcoming&acceptsDonations=true&search=${encodeURIComponent(search)}`)
  const ongoing = useResource<PageResult<Programme>>(`/api/programmes?page=${page}&pageSize=6&status=Ongoing&acceptsDonations=true&search=${encodeURIComponent(search)}`)
  const choices = [...new Map([...previous, ...(upcoming.data?.items || []), ...(ongoing.data?.items || [])].filter(canInvite).map(row => [row.id, row])).values()]
  const loading = upcoming.loading || ongoing.loading
  const error = upcoming.error || ongoing.error
  const more = (upcoming.data?.totalCount || 0) > page * 6 || (ongoing.data?.totalCount || 0) > page * 6
  return <><DataState loading={loading} error={error} retry={() => { upcoming.retry(); ongoing.retry() }} english /><div className="target-grid">{choices.map(row => <button key={row.id} className="target-choice" type="button" aria-pressed={selected?.id === row.id} onClick={() => onChange(row)}>{row.title}</button>)}</div>
    {!loading && !error && !choices.length && <p className="data-message">No campaigns are accepting donation invitations here. Try another search{more ? ' or load more campaigns.' : '.'}</p>}
    {more && <button type="button" className="button invite-load-more" disabled={loading || !!error} onClick={() => { setPrevious(choices); setPage(value => value + 1) }}>Load more campaigns</button>}
  </>
}
function SelectedCampaignSharing({ slug }: { slug: string }) {
  const t = useUiText()
  const result = useResource<Programme>(`/api/programmes/${encodeURIComponent(slug)}`)
  const retry = result.retry
  useCampaignRefresh(retry, result.data?.id)
  useEffect(() => {
    if (!result.data || !canInvite(result.data)) return
    const deadline = Math.min(Date.parse(result.data.donationClosesAtUtc!), Date.parse(result.data.endsAtUtc))
    const timer = window.setTimeout(retry, Math.min(2147483647, Math.max(1, deadline - Date.now())))
    return () => window.clearTimeout(timer)
  }, [result.data, retry])
  return <><DataState {...result} english />{result.data && (canInvite(result.data) ? <div className="selected-share-campaign"><Link className="text-link" to={`/programmes/${encodeURIComponent(result.data.slug)}`}>{t("View Campaign: ")}{result.data.title}</Link><CampaignShare key={result.data.slug} title={result.data.title} slug={result.data.slug} /></div> : <p className="data-message" role="status">This campaign is no longer open for donation invitations. Please choose another campaign.</p>)}</>
}

// Existing administrator history remains separate from the member Gmail flow.
function AdminInvitationHistory() {
  const admin = true
  const [page, setPage] = useState(1)
  const [filter, setFilter] = useState('')
  const result = useResource<PageResult<Invitation>>(`/api/${admin ? 'admin/' : ''}invitations?page=${page}&pageSize=12&${filter}`, { keepPreviousData: true })
  const settings = useResource<InvitationSettings>('/api/invitations/settings')
  const action = useCommunityAction()
  const refresh = result.retry
  const processing = settings.data?.deliveryAvailable && result.data?.items.some(row => ['Pending', 'Sending'].includes(row.sendStatus) || row.sendStatus === 'Failed' && row.nextAttemptAtUtc)
  useEffect(() => {
    if (!processing) return
    const timer = setInterval(() => { if (document.visibilityState === 'visible') refresh() }, 5000)
    return () => clearInterval(timer)
  }, [processing, refresh])
  return <><h2>Track Invitations</h2>
    <DataState {...settings} />{settings.data && <p className="data-message">{settings.data.deliveryNotice}</p>}
    {action.notice && <p role="status" className="data-message">{action.notice}</p>}<button className="button" onClick={result.retry}>Refresh Delivery History</button>
    <CommunityFilter statuses={invitationStatuses} onChange={value => { setFilter(value); setPage(1) }} /><DataState {...result} loading={result.loading && !result.data} />{result.data && <>{!result.data.items.length && <p className="data-message">No matching invitations.</p>}<div className="community-list">{result.data.items.map(row => <article key={row.id} className="community-card"><h3>{row.recipientEmail}</h3><p>{invitationStatuses[row.sendStatus]} · {row.attemptCount}{settings.data && `/${settings.data.maxAttempts}`} attempts · {dateTime(row.createdAtUtc)}</p>{admin && <p>Invited by: {row.senderName}</p>}<p>{row.programmeTitle || "Join Give-AID"}</p>{row.message && <p className="detail-description">{row.message}</p>}{row.lastError && <p className="form-error">{row.lastError}</p>}{row.sentAtUtc && <p>Sent at {dateTime(row.sentAtUtc)} — accepted by the email provider.</p>}{row.sendStatus === 'Failed' && row.nextAttemptAtUtc && <p>Next attempt: {dateTime(row.nextAttemptAtUtc)}</p>}{row.canRetry && <button className="button" disabled={action.busy} onClick={() => action.run(() => request(`/api/${admin ? 'admin/' : ''}invitations/${row.id}/retry`, { method: 'POST', body: '{}' }), result.retry)}>Retry</button>}</article>)}</div><Pagination page={page} totalCount={result.data.totalCount} pageSize={12} onChange={setPage} /></>}</>
}
