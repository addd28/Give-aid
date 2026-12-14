import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react'
import { Link, NavLink, Outlet, useLocation, useOutletContext, useParams, useSearchParams } from 'react-router-dom'
import { ArrowDown, ArrowLeft, Check, ChevronLeft, ChevronRight, Inbox, LoaderCircle, LockKeyhole, MessageSquare, RefreshCw, Search, Send } from 'lucide-react'
import { request } from '../api/request'
import { useResource } from '../api/useResource'
import { DataState } from '../components/DataStates'
import type { PageResult } from '../shared/accounts'
import type { QueryReply, SupportQuery } from '../shared/community'
import { queryStatuses } from '../shared/community'
import { StatusBadge } from '../components/StatusBadge'
import { initials, shortDate, shortTime } from '../workspace/types'

type InboxContext = {
  refreshList: () => void; drafts: Record<string, string>;
  writeDraft: (id: string, text: string) => void; clearDraft: (id: string, submitted: string) => void;
}
function useInbox() { return useOutletContext<InboxContext>() }
function mergeReplies(previous: QueryReply[], incoming: QueryReply[]) {
  const byId = new Map(previous.map(row => [row.id, row]))
  incoming.forEach(row => byId.set(row.id, row))
  return [...byId.values()].sort((a, b) => Date.parse(a.createdAtUtc) - Date.parse(b.createdAtUtc) || a.id - b.id)
}

export function AdminSupportInbox() {
  const location = useLocation()
  const queryId = /^\/admin\/queries\/([^/]+)\/?$/.exec(location.pathname)?.[1]
  const [params, setParams] = useSearchParams()
  const status = params.get('status') || ''
  const search = params.get('search') || ''
  const candidate = Number(params.get('page') || 1)
  const page = Number.isInteger(candidate) && candidate > 0 && candidate <= 1000000 ? candidate : 1
  const list = useResource<PageResult<SupportQuery>>(`/api/admin/queries?page=${page}&pageSize=12&search=${encodeURIComponent(search)}&status=${encodeURIComponent(status)}`, { keepPreviousData: true })
  const retryList = list.retry
  const [drafts, setDrafts] = useState<Record<string, string>>({})
  const writeDraft = useCallback((id: string, text: string) => setDrafts(previous => ({ ...previous, [id]: text })), [])
  const clearDraft = useCallback((id: string, submitted: string) => setDrafts(previous => previous[id] === submitted ? { ...previous, [id]: '' } : previous), [])
  useEffect(() => {
    const timer = window.setInterval(() => { if (document.visibilityState === 'visible') retryList() }, 15000)
    return () => window.clearInterval(timer)
  }, [retryList])
  function filter(next: { search?: string; status?: string; page?: number }) {
    const values = new URLSearchParams(params)
    Object.entries({ ...next, page: next.page || 1 }).forEach(([key, value]) => value ? values.set(key, String(value)) : values.delete(key))
    setParams(values, { replace: true })
  }
  const pages = Math.max(1, Math.ceil((list.data?.totalCount || 0) / 12))
  return <div className="support-inbox" data-selected={!!queryId}><aside className="support-list-pane" aria-label="Conversations"><header className="support-list-heading"><div><p className="eyebrow">SUPPORT INBOX</p><h2>Conversations <span>{list.data?.totalCount ?? '—'}</span></h2></div><button className="support-icon-button" aria-label="Refresh Conversations" onClick={list.retry} disabled={list.loading}><RefreshCw size={17} aria-hidden="true" /></button></header>
    <form className="support-search" role="search" aria-label="Find a Conversation" onSubmit={event => { event.preventDefault(); filter({ search: String(new FormData(event.currentTarget).get('search') || '').trim() }) }}><Search size={17} aria-hidden="true" /><label className="sr-only" htmlFor="support-search">Search by name or subject</label><input key={search} id="support-search" name="search" type="search" maxLength={100} defaultValue={search} placeholder="Search member or subject…" /><button type="submit" aria-label="Search Conversations"><ChevronRight size={18} aria-hidden="true" /></button></form>
    <div className="support-list-filters"><label className="sr-only" htmlFor="support-filter">Filter by Conversation Status</label><select id="support-filter" value={status} onChange={event => filter({ status: event.target.value })}><option value="">All Conversations</option>{Object.entries(queryStatuses).map(([value, label]) => <option key={value} value={value}>{label}</option>)}</select><p>Last Activity</p></div>
    <div className="support-conversation-list"><DataState {...list} loading={list.loading && !list.data} />{list.data?.items.map(row => <NavLink key={row.id} to={{ pathname: `/admin/queries/${row.id}`, search: location.search }} className="support-conversation"><span className={`support-avatar${row.status === 'Open' ? ' support-avatar--waiting' : ''}`} aria-hidden="true">{initials(row.userName)}</span><div className="support-conversation-copy"><div><strong>{row.userName}</strong><time dateTime={row.updatedAtUtc || row.createdAtUtc}>{shortDate(row.updatedAtUtc || row.createdAtUtc).slice(0, 5)}</time></div><h3>{row.subject}</h3><p className={drafts[row.id] ? 'support-draft-preview' : ''}>{drafts[row.id] ? `Draft: ${drafts[row.id]}` : `${row.lastReplyIsAdmin ? "Admin: " : ''}${row.lastReplyPreview || row.content}`}</p><StatusBadge status={row.status}>{queryStatuses[row.status]}</StatusBadge></div></NavLink>)}{list.data && !list.data.items.length && <div className="support-empty-list"><Inbox size={28} aria-hidden="true" /><p>No matching conversations.</p><span>Try a different search or status.</span></div>}</div>
    <footer className="support-list-footer">{pages > 1 && <nav aria-label="Conversation Pages"><button className="support-icon-button" aria-label="Previous Conversation Page" disabled={page <= 1 || list.loading} onClick={() => filter({ page: page - 1 })}><ChevronLeft size={17} /></button><span>{page} / {pages}</span><button className="support-icon-button" aria-label="Next Conversation Page" disabled={page >= pages || list.loading} onClick={() => filter({ page: page + 1 })}><ChevronRight size={17} /></button></nav>}<p><LockKeyhole size={12} aria-hidden="true" />Private Support</p></footer></aside>
    <div className="support-thread-pane"><Outlet context={{ refreshList: list.retry, drafts, writeDraft, clearDraft } satisfies InboxContext} /></div>
  </div>
}

export function SupportInboxEmpty() {
  return <div className="support-no-selection"><span><MessageSquare size={36} strokeWidth={1.5} aria-hidden="true" /></span><h2>Help Members</h2><p>Choose a conversation to read messages, reply, or update its status.</p><small><LockKeyhole size={13} aria-hidden="true" /> Members and administrators can view their own conversations.</small></div>
}

export function AdminSupportThread() {
  const { queryId = '' } = useParams()
  return <SupportThread key={queryId} id={queryId} />
}

function SupportThread({ id }: { id: string }) {
  const { drafts, writeDraft, clearDraft, refreshList } = useInbox()
  const location = useLocation()
  const base = `/api/admin/queries/${encodeURIComponent(id)}`
  const result = useResource<SupportQuery>(base, { keepPreviousData: true })
  const latest = useResource<PageResult<QueryReply>>(`${base}/replies?page=1&pageSize=30`, { keepPreviousData: true })
  const retryThread = result.retry, retryReplies = latest.retry
  const [history, setHistory] = useState<QueryReply[]>([])
  const [olderPage, setOlderPage] = useState(1)
  const [olderBusy, setOlderBusy] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [atBottom, setAtBottom] = useState(true)
  const log = useRef<HTMLDivElement>(null)
  const followLatest = useRef(true)
  const prepend = useRef<{ height: number; top: number } | null>(null)
  const olderController = useRef<AbortController | null>(null)
  const previousTotal = useRef<number | null>(null)
  const row = result.data
  const draft = drafts[id] || ''
  const replies = useMemo(() => mergeReplies(history, latest.data?.items || []), [history, latest.data])
  const total = latest.data?.totalCount ?? 0
  const allLoaded = !!latest.data && replies.length >= total
  const messages = useMemo(() => row ? [...(allLoaded ? [{ id: -1, queryId: row.id, senderUserId: row.userId, senderName: row.userName, isAdmin: false, content: row.content, createdAtUtc: row.createdAtUtc }] : []), ...replies] : [], [row, replies, allLoaded])

  useEffect(() => {
    if (!latest.data) return
    setHistory(previous => mergeReplies(previous, latest.data!.items))
    // New replies shift offset pages. Restart older-page traversal while keeping cached messages.
    if (previousTotal.current !== null && previousTotal.current !== latest.data.totalCount) setOlderPage(1)
    previousTotal.current = latest.data.totalCount
  }, [latest.data])
  useEffect(() => {
    const timer = window.setInterval(() => { if (document.visibilityState === 'visible') { retryThread(); retryReplies() } }, 15000)
    return () => { window.clearInterval(timer); olderController.current?.abort() }
  }, [retryThread, retryReplies])
  useLayoutEffect(() => {
    const viewport = log.current
    if (!viewport) return
    if (prepend.current) { viewport.scrollTop = prepend.current.top + viewport.scrollHeight - prepend.current.height; prepend.current = null }
    else if (followLatest.current) viewport.scrollTop = viewport.scrollHeight
  }, [messages])

  function refresh() { result.retry(); latest.retry(); refreshList() }
  async function loadOlder() {
    if (olderBusy) return
    setOlderBusy(true); setError('')
    const controller = new AbortController(); olderController.current = controller
    try {
      const next = await request<PageResult<QueryReply>>(`${base}/replies?page=${olderPage + 1}&pageSize=30`, { signal: controller.signal })
      if (controller.signal.aborted) return
      if (log.current) prepend.current = { height: log.current.scrollHeight, top: log.current.scrollTop }
      setHistory(previous => mergeReplies(previous, next.items)); setOlderPage(value => value + 1)
    } catch (failure) { if (!controller.signal.aborted) setError((failure as Error).message) } finally { if (!controller.signal.aborted) setOlderBusy(false) }
  }
  async function sendReply() {
    if (!row || busy || result.loading || latest.loading || result.error || latest.error || !draft.trim() || row.status === 'Closed') return
    const submitted = draft
    setBusy(true); setError(''); setNotice('')
    try {
      await request(base + '/replies', { method: 'POST', body: JSON.stringify({ content: submitted.trim(), rowVersion: row.rowVersion }) })
      clearDraft(id, submitted); followLatest.current = true; setAtBottom(true); setNotice("Reply sent."); refresh()
    } catch (failure) { setError((failure as Error).message); refresh() } finally { setBusy(false) }
  }
  async function changeStatus(status: string) {
    if (!row || busy || result.loading || result.error) return
    setBusy(true); setError(''); setNotice('')
    try { await request(base + '/status', { method: 'PUT', body: JSON.stringify({ status, rowVersion: row.rowVersion }) }); setNotice("Status updated."); refresh() }
    catch (failure) { setError((failure as Error).message); refresh() } finally { setBusy(false) }
  }

  return <section className="support-thread" aria-label="Support Conversation"><Link className="support-back" to={{ pathname: '/admin/queries', search: location.search }}><ArrowLeft size={18} aria-hidden="true" /> Conversations</Link><DataState {...result} loading={result.loading && !row} />{row && <>
    <header className="support-thread-heading"><span className="support-avatar" aria-hidden="true">{initials(row.userName)}</span><div className="support-peer"><h2>{row.userName}</h2><p title={row.subject}>{row.subject}</p><span>Conversation #{row.id} · {total} replies</span></div><button className="support-icon-button" aria-label="Refresh Conversation" onClick={refresh} disabled={busy || result.loading || !!result.error}><RefreshCw size={18} aria-hidden="true" /></button></header>
    <div className="support-thread-tools"><StatusBadge status={row.status}>{queryStatuses[row.status]}</StatusBadge><form key={row.rowVersion} className="support-status-form" onSubmit={event => { event.preventDefault(); void changeStatus(String(new FormData(event.currentTarget).get('status'))) }}><label className="sr-only" htmlFor="support-status">Review Status</label><select id="support-status" name="status" defaultValue={row.status} disabled={busy || result.loading || !!result.error}>{Object.entries(queryStatuses).map(([value, label]) => <option value={value} key={value}>{label}</option>)}</select><button type="submit" disabled={busy || result.loading || !!result.error}><Check size={15} aria-hidden="true" /> Save Status</button></form></div>
    <details className="support-original"><summary>Original Request · {shortDate(row.createdAtUtc)}</summary><p>{row.content}</p></details>
    {error && <div className="support-action-error" role="alert">{error}<span>Your draft is still available. Review the latest messages before sending.</span></div>}{notice && <p className="support-notice" role="status">{notice}</p>}
    <div className="support-message-area"><div ref={log} className="support-messages" role="log" aria-label={`Messages with ${row.userName}`} aria-live="polite" aria-relevant="additions" onScroll={event => { const element = event.currentTarget; followLatest.current = element.scrollHeight - element.scrollTop - element.clientHeight < 70; setAtBottom(followLatest.current) }}><DataState {...latest} loading={latest.loading && !latest.data} />{latest.data && !allLoaded && <button className="support-load-older" onClick={loadOlder} disabled={olderBusy}>{olderBusy ? <LoaderCircle size={14} aria-hidden="true" /> : null}{olderBusy ? "Loading messages…" : "Load Older Messages"}</button>}{messages.map((message, index) => <div key={message.id}>{(index === 0 || shortDate(messages[index - 1].createdAtUtc) !== shortDate(message.createdAtUtc)) && <p className="support-day-divider"><span>{shortDate(message.createdAtUtc)}</span></p>}<article className="support-message" data-admin={message.isAdmin}><span className="support-message-avatar" aria-hidden="true">{initials(message.senderName)}</span><div><div className="support-message-meta"><strong>{message.senderName}</strong><span>{message.isAdmin ? "Administrator" : "Member"}</span></div><div className="support-message-bubble">{message.id === -1 && <span className="support-original-tag">Original Request</span>}<p>{message.content}</p></div><time dateTime={message.createdAtUtc} title={`${shortDate(message.createdAtUtc)} ${shortTime(message.createdAtUtc)}`}>{shortTime(message.createdAtUtc)}</time></div></article></div>)}</div>{!atBottom && <button className="support-jump-latest" onClick={() => { if (log.current) log.current.scrollTop = log.current.scrollHeight; followLatest.current = true; setAtBottom(true) }}><ArrowDown size={15} aria-hidden="true" /> Latest Message</button>}</div>
    {row.status === 'Closed' ? <div className="support-closed"><LockKeyhole size={19} aria-hidden="true" /><p>This conversation is closed. Reopen it to reply.</p><button onClick={() => void changeStatus('Open')} disabled={busy || result.loading || !!result.error}>Reopen Conversation</button></div> : <form className="support-composer" onSubmit={event => { event.preventDefault(); void sendReply() }}><label className="sr-only" htmlFor="support-reply">Your Reply</label><textarea id="support-reply" value={draft} maxLength={4000} rows={2} placeholder={`Reply ${row.userName}…`} onChange={event => writeDraft(id, event.target.value)} onKeyDown={event => { if (event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing) { event.preventDefault(); event.currentTarget.form?.requestSubmit() } }} /><div><p>Press Enter to send and Shift + Enter for a new line.<span>{draft.length}/4000</span></p><button type="submit" disabled={busy || result.loading || latest.loading || !!result.error || !!latest.error || !draft.trim()}>{busy ? <LoaderCircle size={17} aria-hidden="true" /> : <Send size={17} aria-hidden="true" />} {busy ? "Submitting…" : "Send Reply"}</button></div></form>}
  </>}</section>
}
