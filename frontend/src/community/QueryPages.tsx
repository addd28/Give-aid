import { useMemberAction, useMemberList } from './MemberCommunityHooks'
import { useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { ArrowLeft, ArrowUpRight, Check, ChevronRight, LockKeyhole, MessageSquare, Plus, RefreshCw, Send } from 'lucide-react'
import { useUiText } from '../locales/ui'
import { request } from '../api/request'
import { useResource } from '../api/useResource'
import { DataState, Pagination } from '../components/DataStates'
import type { PageResult } from '../shared/accounts'
import type { QueryReply, SupportQuery } from '../shared/community'
import { queryStatuses } from '../shared/community'
import { MemberDate, MemberDialog, MemberEmpty, MemberListFilter, MemberStatus } from './MemberCommunityUi'

export function QueriesPage() {
  const t = useUiText()
  const list = useMemberList(queryStatuses)
  const result = useResource<PageResult<SupportQuery>>(`/api/queries?${list.query}`)
  const location = useLocation()
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)
  const [draft, setDraft] = useState({ subject: '', content: '' })
  const [validation, setValidation] = useState('')
  const action = useMemberAction()
  return <section className="member-questions">
    <header className="member-section-heading"><div><h2>My Questions</h2><p>Get help and keep your conversations in one place.</p></div><button type="button" className="button button-primary" onClick={() => setOpen(true)}><Plus size={17} aria-hidden="true" />New Question</button></header>
    <div className="member-records"><MemberListFilter {...list} statuses={queryStatuses} onApply={list.apply} onClear={list.clear} placeholder="Search your questions" />
      <div className="member-results-heading"><h3>Your conversations</h3>{result.data && <span>{result.data.totalCount} {list.search || list.status ? 'matching results' : result.data.totalCount === 1 ? 'question' : 'questions'}</span>}</div>
      <DataState {...result} english />{result.data && <>
        {!result.data.items.length ? <MemberEmpty icon={<MessageSquare size={28} />} title={list.search || list.status ? 'No matching questions' : 'How can we help?'}>{list.search || list.status ? 'Try a different search or clear your filters.' : 'Start a question and the Give-AID team will respond here.'}</MemberEmpty> : <div className="member-question-list">{result.data.items.map(row => <Link className="member-question-card" key={row.id} to={`/user/queries/${row.id}${location.search}`}>
          <span className="member-record-icon" aria-hidden="true"><MessageSquare size={20} /></span><div className="member-question-copy"><div className="member-record-title"><h3>{row.subject}</h3><MemberStatus status={row.status} label={t(queryStatuses[row.status])} /></div><p className="member-question-preview">{row.lastReplyPreview || row.content}</p><div className="member-question-meta"><span>{row.lastReplyPreview ? 'Latest reply' : 'Created'} <MemberDate value={row.lastReplyAtUtc || row.createdAtUtc} /></span><span>View conversation<ChevronRight size={14} aria-hidden="true" /></span></div></div>
        </Link>)}</div>}
        {result.data.totalCount > 12 && <Pagination english page={list.page} totalCount={result.data.totalCount} pageSize={12} onChange={list.setPage} />}
      </>}
    </div>
    <p className="member-help-note"><LockKeyhole size={14} aria-hidden="true" />Your questions are shared only with you and the Give-AID team.</p>
    {open && <MemberDialog title="New Question" description="Tell us what you need help with. You can follow the reply here." busy={action.busy} onClose={() => setOpen(false)}>
      <form className="member-compose-form" onSubmit={async event => {
        event.preventDefault(); setValidation('')
        if (!draft.subject.trim() || !draft.content.trim()) { setValidation('Please enter a subject and your question.'); return }
        await action.run(async () => {
          const row = await request<SupportQuery>('/api/queries', { method: 'POST', body: JSON.stringify({ subject: draft.subject.trim(), content: draft.content.trim() }) })
          navigate(`/user/queries/${row.id}`)
        }, () => {}, '')
      }}><div className="member-dialog-body"><fieldset disabled={action.busy}><label>Subject<input data-autofocus name="subject" required maxLength={200} placeholder="What is your question about?" value={draft.subject} onChange={event => setDraft({ ...draft, subject: event.target.value })} /></label><label>Your Question<textarea name="content" required maxLength={4000} rows={5} placeholder="Add a few details so we can help you." value={draft.content} onChange={event => setDraft({ ...draft, content: event.target.value })} /></label></fieldset>{(validation || action.error) && <p role="alert" className="form-error">{validation || action.error}</p>}</div>
        <footer className="member-dialog-actions"><button type="button" className="button" disabled={action.busy} onClick={() => setOpen(false)}>Cancel</button><button className="button button-primary" disabled={action.busy}><Send size={16} aria-hidden="true" />{action.busy ? 'Submitting…' : 'Submit Question'}</button></footer></form>
    </MemberDialog>}
  </section>
}

export function QueryDetailPage() {
  const { queryId = '' } = useParams()
  return <QueryConversation key={queryId} id={queryId} />
}
function QueryConversation({ id }: { id: string }) {
  const t = useUiText()
  const location = useLocation()
  const base = `/api/queries/${encodeURIComponent(id)}`
  const result = useResource<SupportQuery>(base)
  const [page, setPage] = useState(1)
  const [reply, setReply] = useState('')
  const replies = useResource<PageResult<QueryReply>>(`${base}/replies?page=${page}&pageSize=12`)
  const action = useMemberAction()
  function refresh() { result.retry(); replies.retry() }
  return <section className="member-question-thread">
    <Link className="member-back-link" to={`/user/queries${location.search}`}><ArrowLeft size={16} aria-hidden="true" />My Questions</Link>
    <header className="member-section-heading"><div><h2>Support Conversation</h2><p>Read the reply or add more details below.</p></div><button type="button" className="button" aria-label="Refresh conversation" disabled={result.loading || replies.loading || action.busy} onClick={refresh}><RefreshCw size={16} aria-hidden="true" />Refresh</button></header>
    {action.error && <p role="alert" className="form-error">{action.error}</p>}{action.notice && <p role="status" className="member-success"><Check size={16} aria-hidden="true" />{action.notice}</p>}
    <DataState {...result} english />{result.data && <div className="member-thread-panel">
      <header className="member-thread-heading"><h3>{result.data.subject}</h3><MemberStatus status={result.data.status} label={t(queryStatuses[result.data.status])} /></header>
      <div className="member-thread-messages"><article className="member-message member-message--self"><div className="member-message-meta"><strong>You</strong><MemberDate value={result.data.createdAtUtc} /></div><p>{result.data.content}</p></article>
        <div className="member-replies-heading"><h3>Replies</h3><span>Latest replies first</span></div><DataState {...replies} english />
        {replies.data && <>{!replies.data.items.length && <p className="member-awaiting-reply">Your question has been received. Replies will appear here.</p>}<ol className="member-replies">{replies.data.items.map(row => <li key={row.id}><article className={`member-message${row.isAdmin ? ' member-message--team' : ' member-message--self'}`}><div className="member-message-meta"><strong>{row.isAdmin ? row.senderName : 'You'}</strong><span>{row.isAdmin ? 'Give-AID team' : 'Member'}</span><MemberDate value={row.createdAtUtc} /></div><p>{row.content}</p></article></li>)}</ol>{replies.data.totalCount > 12 && <Pagination english page={page} totalCount={replies.data.totalCount} pageSize={12} onChange={setPage} />}</>}
      </div>
      {result.data.status === 'Closed' ? <div className="member-thread-closed"><LockKeyhole size={21} aria-hidden="true" /><div><strong>This conversation is closed</strong><p>You can start a new question if you need more help.</p></div><Link to="/user/queries">My Questions<ArrowUpRight size={15} aria-hidden="true" /></Link></div> : <form className="member-reply-form" onSubmit={async event => {
        event.preventDefault(); if (!reply.trim() || result.loading || replies.loading || result.error || replies.error) return
        if (await action.run(() => request(`${base}/replies`, { method: 'POST', body: JSON.stringify({ content: reply.trim(), rowVersion: result.data!.rowVersion }) }), refresh, 'Your reply has been sent.')) { setReply(''); setPage(1) }
      }}><label htmlFor="member-reply">Your Reply</label><textarea id="member-reply" required maxLength={4000} rows={3} placeholder="Write your reply…" value={reply} disabled={action.busy} onChange={event => setReply(event.target.value)} /><div><span>{reply.length}/4000</span><button className="button button-primary" disabled={action.busy || result.loading || replies.loading || !!result.error || !!replies.error || !reply.trim()}><Send size={16} aria-hidden="true" />{action.busy ? 'Sending…' : 'Send Reply'}</button></div></form>}
    </div>}
  </section>
}
