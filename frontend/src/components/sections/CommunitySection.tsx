import { Link } from 'react-router-dom'
import { COMMUNITY_LINKS } from '../../data/landingData'
import { SectionFrame } from './SectionFrame'
export function CommunitySection() {
  return <SectionFrame id="get-involved"><div className="mx-auto max-w-[960px] text-center"><h2 className="headline-l">There is more than one way to care.</h2><p className="body-m mx-auto mt-3 max-w-[540px] text-[var(--text-muted)]">Give your time, share a cause, or follow the journey.</p></div><div className="mt-10 grid gap-6 md:grid-cols-2">{COMMUNITY_LINKS.map(item => <article key={item.href} className="flex min-h-[300px] flex-col justify-between rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-6 sm:p-8 lg:p-10"><div><p className="eyebrow">GIVE-AID COMMUNITY</p><h3 className="headline-s mt-4">{item.title}</h3><p className="body-m mt-4 text-[var(--text-muted)]">{item.description}</p></div><Link className="text-link mt-8" to={item.href}>{item.label} &rarr;</Link></article>)}</div></SectionFrame>
}
