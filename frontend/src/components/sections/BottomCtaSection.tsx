import { AppLink as Link } from '../AppLink'
export function BottomCtaSection() {
  return <section className="py-16 md:py-24 lg:py-32"><div className="mx-auto flex max-w-screen-2xl flex-col items-center px-4 text-center md:px-8 lg:px-12 xl:px-16"><h2 className="headline-xl max-w-[900px] text-balance">A better tomorrow starts with a little care.</h2><p className="body-l mt-4 max-w-[540px] text-[var(--text-muted)]">Find a cause that speaks to you. Meet the people behind it. Take the next step together.</p><div className="mt-8 flex flex-wrap justify-center gap-3"><Link className="button" to="/programmes">Explore Campaigns</Link><Link className="button button-primary" to="/donate/new">Donate Now</Link></div></div></section>
}
