import { PageMetadata } from '../seo/PageMetadata'
import { PlainContent } from '../components/PlainContent'
import { useUiText } from '../locales/ui'
import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useResource } from '../api/useResource'
import { DataState, Pagination } from '../components/DataStates'
import type { PageResult } from '../shared/accounts'
import type { ContentPage, Partner, Programme, SiteSettings, TeamMember } from '../shared/website'
import { ProgrammeCard } from './CampaignCard'
import { CampaignLoading } from './CampaignLoading'
import { useCampaignRefresh } from '../api/useCampaignRefresh'
import { publicContactEmail } from '../shared/contact'
export { ProgrammeCard } from './CampaignCard'
export { ProgrammeListPage } from './CampaignListing'
export { ProgrammeDetailPage } from './CampaignDetail'

const aboutLinks = [
  ['what-we-do', 'What We Do', 'What we do'], ['our-mission', 'Our Mission', 'Our mission'],
  ['our-team', 'Our Team', 'Our team'], ['career-with-us', 'Get Involved', 'Career with us'],
  ['our-achievements', 'Our Achievements', 'Our achievements'], ['our-supporters', 'Our Supporters', 'Our supporters'],
  ['read-about-us', 'Read About Us', 'Read About us'],
] as const

export function FeaturedProgrammes() {
  const t = useUiText()
  const result = useResource<PageResult<Programme>>('/api/programmes?pageSize=3&acceptsDonations=true&sort=most-funded')
  useCampaignRefresh(result.retry)
  return <section className="page-width featured-programmes" aria-labelledby="featured-campaigns-title">
    <h2 id="featured-campaigns-title">{t("Featured Campaigns")}</h2>
    <div className="section-heading"><h3>{t("Campaigns from Our Organizations")}</h3><Link className="text-link" to="/programmes">{t("View All ")}<span aria-hidden="true">→</span></Link></div>
    {result.loading && <CampaignLoading />}<DataState {...result} loading={false} english />
    {result.data && <>{!result.data.items.length && <p className="data-message">No active campaigns yet</p>}<div className="campaign-grid">{result.data.items.map(row => <ProgrammeCard key={row.id} row={row} />)}</div></>}
  </section>
}

export function PublishedPage({ slug: fixedSlug }: { slug?: string }) {
  const { slug } = useParams()
  const pageSlug = fixedSlug || slug || 'about-us'
  const result = useResource<ContentPage>(`/api/pages/${encodeURIComponent(pageSlug)}`)
  return <section className="page-width content-page"><PageMetadata title={result.data?.title || 'Give-AID'} description={result.data?.body.slice(0,160)} noindex={!!result.error} /><p className="eyebrow">GIVE-AID</p><DataState {...result} english />{result.data && <><h1>{result.data.title}</h1><PlainContent text={result.data.body} /></>}
    {(pageSlug === 'about-us' || aboutLinks.some(link => link[0] === pageSlug)) && <nav className="about-links" aria-label="Discover Give-AID"><Link to="/about">About Give-AID</Link>{aboutLinks.map(([path, label, english]) => <Link key={path} to={`/about/${path}`} title={english}>{label}</Link>)}</nav>}
    {pageSlug === 'our-team' && result.data && <PublicPeople kind="team" />}
    {pageSlug === 'our-supporters' && result.data && <PublicPeople kind="partners" />}
    {pageSlug === 'contact-us' && result.data && <ContactDetails />}
  </section>
}

export function PublicPeople({ kind }: { kind: 'partners' | 'team' }) {
  const [page, setPage] = useState(1)
  const result = useResource<PageResult<Partner | TeamMember>>(`/api/${kind}?page=${page}&pageSize=12`)
  return <section className="people-section"><DataState {...result} english />{result.data && <>{!result.data.items.length && <p className="data-message">No {kind === 'partners' ? 'partners' : 'team members'} have been published yet.</p>}<div className="directory-grid">{result.data.items.map(row => {
    const image = 'name' in row ? row.logoUrl : row.photoUrl
    return <article key={row.id} className="directory-card">{image && <img src={image} alt="" loading="lazy" referrerPolicy="no-referrer" />}<h2>{'name' in row ? row.name : row.fullName}</h2>{'name' in row ? <><p>{row.description}</p>{row.websiteUrl && <a className="text-link" href={row.websiteUrl} target="_blank" rel="noopener noreferrer">Partner Website ↗</a>}</> : <><p>{row.position}</p><p>{row.bio}</p></>}</article>
  })}</div><Pagination english page={page} totalCount={result.data.totalCount} pageSize={12} onChange={setPage} /></>}</section>
}
export function PartnersPage() { return <section className="page-width content-page"><p className="eyebrow">OUR PARTNERS</p><h1>Together with Give-AID</h1><PublicPeople kind="partners" /></section> }

function ContactDetails() {
  const result = useResource<SiteSettings>('/api/settings')
  const email = publicContactEmail(result.data?.contactEmail)
  return <section className="contact-panel"><h2>Contact Details</h2><DataState {...result} english />{result.data && <><p><strong>{result.data.siteName}</strong></p>{email ? <p>Email: <a href={`mailto:${email}`}>{email}</a></p> : <p>Official contact email has not been published yet. For help, sign in and open My Questions.</p>}{result.data.phone && <p>Phone: {result.data.phone}</p>}{result.data.address && <p>Address: {result.data.address}</p>}<p className="detail-description">{result.data.contactContent}</p></>}</section>
}
