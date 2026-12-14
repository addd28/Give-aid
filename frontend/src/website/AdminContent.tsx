import { useUnsavedForm } from '../components/useUnsavedForm'
import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { request } from '../api/request'
import { useResource } from '../api/useResource'
import { DataState, Pagination } from '../components/DataStates'
import { PublicContentNotice } from '../components/PublicContentNotice'
import { PlainContent } from '../components/PlainContent'
import type { PageResult } from '../shared/accounts'

type CmsKind = 'pages' | 'partners' | 'team' | 'settings'
interface CmsRow { [field: string]: unknown; id?: number; title?: string; name?: string; fullName?: string; isActive?: boolean; isPublished?: boolean; rowVersion?: string }
interface Field { name: string; label: string; type?: 'text' | 'textarea' | 'url' | 'email' | 'number'; max?: number; required?: boolean; pattern?: string }
const definitions: Record<CmsKind, { title: string; fields: Field[]; flag?: string }> = {
  pages: { title: "Website Content", flag: 'isPublished', fields: [
    { name: 'slug', label: "Slug (lowercase letters, numbers and hyphens)", max: 160, required: true, pattern: '[a-z0-9]+(-[a-z0-9]+)*' },
    { name: 'title', label: "Title", max: 200, required: true }, { name: 'body', label: "Body", type: 'textarea', max: 50000, required: true },
  ] },
  partners: { title: "Partners", flag: 'isActive', fields: [
    { name: 'name', label: "Partner name", max: 150, required: true }, { name: 'logoUrl', label: "Logo URL", type: 'url', max: 500 },
    { name: 'websiteUrl', label: 'Website', type: 'url', max: 500 }, { name: 'description', label: "Description", type: 'textarea', max: 1000 },
    { name: 'contactEmail', label: 'Public contact email', type: 'email', max: 254 },
    { name: 'displayOrder', label: "Display order", type: 'number' },
  ] },
  team: { title: "Team", flag: 'isActive', fields: [
    { name: 'fullName', label: "Full Name", max: 150, required: true }, { name: 'position', label: "Position", max: 100, required: true },
    { name: 'bio', label: "Bio", type: 'textarea', max: 2000 }, { name: 'photoUrl', label: "Image URL", type: 'url', max: 500 },
    { name: 'displayOrder', label: "Display order", type: 'number' },
  ] },
  settings: { title: "Website Settings", fields: [
    { name: 'siteName', label: "Website Name", max: 150, required: true }, { name: 'logoUrl', label: "Logo URL", type: 'url', max: 500 },
    { name: 'contactEmail', label: "Contact Email", type: 'email', max: 254, required: true }, { name: 'phone', label: "Phone", max: 25, pattern: '[0-9+(). \\-]*' },
    { name: 'address', label: "Address", max: 300 }, { name: 'contactContent', label: "Contact content", type: 'textarea', max: 2000 },
  ] },
}
function uiPath(kind: CmsKind) { return `/admin/${kind === 'pages' ? 'content' : kind}` }

export function AdminContentList({ kind }: { kind: Exclude<CmsKind, 'settings'> }) {
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const result = useResource<PageResult<CmsRow>>(`/api/admin/${kind}?page=${page}&pageSize=12&search=${encodeURIComponent(search)}`)
  async function hide(row: CmsRow) {
    if (!window.confirm(`Hide “${String(row.title || row.name || row.fullName)}” from the public site? Your changes remain saved.`)) return
    setBusy(true); setError(''); setNotice('')
    try {
      await request(`/api/admin/${kind}/${row.id}`, { method: 'DELETE', ...(kind === 'pages' ? { body: JSON.stringify({ rowVersion: row.rowVersion }) } : {}) })
      setNotice(kind === 'pages' ? "Page hidden." : "Item hidden."); result.retry()
    } catch (failure) { setError((failure as Error).message) } finally { setBusy(false) }
  }
  return <><div className="directory-heading"><h2>{definitions[kind].title}</h2><Link className="button button-primary" to={`${uiPath(kind)}/new`}>Create New</Link></div><form className="search-form" onSubmit={event => { event.preventDefault(); setSearch(String(new FormData(event.currentTarget).get('search') || '')); setPage(1) }}><label>Search by Name<input name="search" type="search" maxLength={100} /></label><button className="button">Search</button></form>
    {error && <p role="alert" className="form-error">{error} <button onClick={result.retry}>Reload List</button></p>}{notice && <p role="status">{notice}</p>}<DataState {...result} />{result.data && <>{!result.data.items.length && <p className="data-message">No matching content.</p>}<div className="table-scroll"><table className="data-table"><thead><tr><th>Name / Title</th><th>Status</th><th>Actions</th></tr></thead><tbody>{result.data.items.map(row => <tr key={row.id}><td>{String(row.title || row.name || row.fullName)}</td><td>{(kind === 'pages' ? row.isPublished : row.isActive) ? "Public" : "Draft / Hidden"}</td><td className="row-actions"><Link to={`${uiPath(kind)}/${row.id}/edit`}>View / Edit</Link>{(row.isPublished || row.isActive) && <button disabled={busy} onClick={() => hide(row)}>{kind === 'pages' ? "Hide Page" : "Hide"}</button>}</td></tr>)}</tbody></table></div><Pagination page={page} totalCount={result.data.totalCount} pageSize={12} onChange={setPage} /></>}</>
}

export function AdminContentEditor({ kind }: { kind: CmsKind }) {
  const { id } = useParams()
  return id || kind === 'settings' ? <ExistingContent kind={kind} id={id} /> : <ContentForm kind={kind} />
}
function ExistingContent({ kind, id }: { kind: CmsKind; id?: string }) {
  const result = useResource<CmsRow>(`/api/admin/${kind}${kind === 'settings' ? '' : `/${encodeURIComponent(id || '')}`}`)
  return <><DataState {...result} />{result.data && <ContentForm key={`${kind}-${id}`} kind={kind} row={result.data} reload={result.retry} />}</>
}
function ContentForm({ kind, row, reload }: { kind: CmsKind; row?: CmsRow; reload?: () => void }) {
  const unsaved = useUnsavedForm()
  const [preview, setPreview] = useState<{ title: string; body: string } | null>(null)
  const [version, setVersion] = useState(row?.rowVersion)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [saved, setSaved] = useState(false)
  const navigate = useNavigate()
  const config = definitions[kind]
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); setError(''); setSaved(false)
    const form = new FormData(event.currentTarget)
    const payload: Record<string, unknown> = Object.fromEntries(form.entries())
    if (config.fields.some(field => field.required && !String(payload[field.name] || '').trim())) { setError("Complete the required fields."); return }
    if (config.flag) payload[config.flag] = form.has(config.flag)
    if ('displayOrder' in payload) payload.displayOrder = Number(payload.displayOrder)
    if (version) payload.rowVersion = version
    if (kind === 'settings') payload.defaultCurrency = 'USD'
    setBusy(true)
    try {
      const response = await request<CmsRow>(`/api/admin/${kind}${kind === 'settings' || !row ? '' : `/${row.id}`}`, { method: row || kind === 'settings' ? 'PUT' : 'POST', body: JSON.stringify(payload) })
      unsaved.markSaved(); setVersion(response.rowVersion)
      if (kind === 'settings') { setSaved(true); window.dispatchEvent(new Event('giveaid-settings-saved')) } else navigate(uiPath(kind))
    } catch (failure) { setError((failure as Error).message) } finally { setBusy(false) }
  }
  return <><h2>{row ? "Edit" : "Create New"} · {config.title}</h2><PublicContentNotice /><form ref={unsaved.ref} onChange={unsaved.onChange} className="editor-form" onSubmit={submit}>
    {config.fields.map(field => <label key={field.name}>{field.label}{['title', 'body', 'name', 'fullName', 'position', 'bio', 'description', 'siteName', 'address', 'contactContent'].includes(field.name) && <small> · Public</small>}{field.required && ' *'}{field.type === 'textarea' ? <textarea name={field.name} rows={8} required={field.required} maxLength={field.max} defaultValue={String(row?.[field.name] || '')} /> : <input name={field.name} type={field.type || 'text'} required={field.required} maxLength={field.max} min={field.type === 'number' ? 0 : undefined} max={field.type === 'number' ? 2147483647 : undefined} step={field.type === 'number' ? 1 : undefined} pattern={field.type === 'url' ? 'https?://.*' : field.pattern} defaultValue={String(row?.[field.name] ?? (field.type === 'number' ? 0 : ''))} />}</label>)}
    {config.flag && <label className="checkbox-label"><input type="checkbox" name={config.flag} defaultChecked={row ? Boolean(row[config.flag]) : kind !== 'pages'} />{kind === 'pages' ? "Publish Page" : "Publicly Visible"}</label>}
    {error && <div role="alert" className="form-error">{error}{reload && <button type="button" onClick={reload}>Reload Data</button>}</div>}{saved && <p role="status">Settings saved.</p>}
    <div className="form-actions"><button className="button button-primary" disabled={busy}>{busy ? "Saving…" : "Save Changes"}</button>{kind === 'pages' && <button type="button" className="button button-outline" onClick={() => { const fields = new FormData(unsaved.ref.current!); setPreview({ title: String(fields.get('title') || ''), body: String(fields.get('body') || '') }) }}>Preview Changes</button>}{kind !== 'settings' && <Link className="button button-quiet" to={uiPath(kind)}>Go Back</Link>}</div>
  </form>{preview && <section className="cms-preview" aria-label="Content Preview"><p className="field-hint">This preview contains unsaved changes. Review the content before publishing.</p><h2 lang="en-US">{preview.title}</h2><div lang="en-US"><PlainContent text={preview.body} /></div><button type="button" className="button" onClick={() => setPreview(null)}>Close Preview</button></section>}</>
}
