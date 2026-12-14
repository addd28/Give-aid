import { useUiLanguage } from '../locales/ui'
import { Link } from 'react-router-dom'

export function DataState({ loading, error, retry, english: explicit }: { loading: boolean; error?: string; retry: () => void; english?: boolean }) {
  const language = useUiLanguage()
  const english = explicit ?? language === 'en'
  if (loading) return <p role="status" className="data-message">{english ? 'Loading information…' : "Loading information…"}</p>
  if (error) return <div className="form-error" role="alert"><p>{error}</p><button type="button" className="button" onClick={retry}>{english ? 'Try Again' : "Try Again"}</button></div>
  return null
}

export function Pagination({ page, totalCount, pageSize, onChange, english: explicit, pageHref }: {
  page: number; totalCount: number; pageSize: number; onChange: (page: number) => void; english?: boolean; pageHref?: (page: number) => string;
}) {
  const language = useUiLanguage()
  const english = explicit ?? language === 'en'
  const pages = Math.max(1, Math.ceil(totalCount / pageSize))
  if (pageHref) return <nav className="pagination" aria-label={english ? 'Pagination' : "Pagination"}>
    {page > 1 ? <Link rel="prev" to={pageHref(page - 1)}>{english ? 'Previous' : "Previous"}</Link> : <span aria-disabled="true">{english ? 'Previous' : "Previous"}</span>}
    <span aria-current="page">{english ? `Page ${page} / ${pages} · ${totalCount} results` : `Trang ${page} / ${pages} · ${totalCount} results`}</span>
    {page < pages ? <Link rel="next" to={pageHref(page + 1)}>{english ? 'Next' : 'Sau'}</Link> : <span aria-disabled="true">{english ? 'Next' : 'Sau'}</span>}
  </nav>
  return <nav className="pagination" aria-label={english ? 'Pagination' : "Pagination"}><button type="button" disabled={page <= 1} onClick={() => onChange(page - 1)}>{english ? 'Previous' : "Previous"}</button><span>{english ? `Page ${page} / ${pages} · ${totalCount} results` : `Trang ${page} / ${pages} · ${totalCount} results`}</span><button type="button" disabled={page >= pages} onClick={() => onChange(page + 1)}>{english ? 'Next' : 'Sau'}</button></nav>
}
