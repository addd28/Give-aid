import { PageMetadata } from '../seo/PageMetadata'
import { Link } from 'react-router-dom'
import { useResource } from '../api/useResource'
import { DataState } from '../components/DataStates'
import type { ContentPage } from '../shared/website'

export function PolicyPage({ terms = false }: { terms?: boolean }) {
  const result = useResource<ContentPage>(`/api/pages/${terms ? 'terms-and-conditions' : 'privacy-policy'}`)
  return <section className="page-width content-page"><PageMetadata title={terms ? 'Terms and Conditions' : 'Privacy Policy'} description={result.data?.body.slice(0,160)} noindex={!!result.error} /><p className="eyebrow">GIVE-AID / INFORMATION</p><h1>{terms ? 'Terms and Conditions' : 'Privacy Policy'}</h1>
    <DataState {...result} english />{result.data ? <p className="detail-description">{result.data.body}</p> : !result.loading && <p className="page-description">This document is currently unavailable. Please contact Give-AID for its current approved {terms ? 'terms and conditions' : 'privacy policy'}.</p>}
    <Link className="text-link" to="/contact">Contact Give-AID →</Link>
  </section>
}
