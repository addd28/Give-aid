import { motion } from 'framer-motion'
import { AppLink as Link } from '../AppLink'
import { ArrowUpRight } from 'lucide-react'

export function HeroSection() {
  return <section className="relative overflow-hidden pb-6">
    <div className="relative pt-8 md:pt-14 lg:pt-16">
      <div aria-hidden="true" className="hero-dot-grid pointer-events-none absolute inset-y-0 left-0 hidden w-[14%] opacity-70 lg:block xl:w-[18%]" />
      <div aria-hidden="true" className="hero-dot-grid pointer-events-none absolute inset-y-0 right-0 hidden w-[14%] opacity-70 lg:block xl:w-[18%]" />
      <div className="relative mx-auto max-w-screen-2xl px-4 md:px-8 lg:px-10 xl:px-16">
        <motion.div initial={{ opacity: 0, y: 12 }} animate={{ opacity: 1, y: 0 }} transition={{ duration: 0.45 }} className="home-hero theme-inverse">
          <div className="home-hero-copy min-w-0">
            <p className="eyebrow">GIVE-AID / TOGETHER FOR OUR COMMUNITIES</p>
            <h1 className="headline-l mt-4 text-balance">Make a difference with every donation.</h1>
            <p className="body-l mt-4 max-w-[620px] text-[var(--text-inverse-muted)]">Connect with NGOs, support the causes you care about, and follow each campaign's journey.</p>
            <div className="mt-7 flex flex-wrap gap-3"><Link className="button button-primary" to="/programmes">Explore Campaigns <ArrowUpRight className="size-4" /></Link><Link className="button button-quiet button-inverse-quiet" to="/about">Learn More</Link></div>
          </div>
          <img
            className="home-children-banner"
            src="/images/home/vietnamese-children.webp"
            width={1020}
            height={680}
            alt="Vietnamese children in red shirts, smiling and waving"
            fetchPriority="high"
            loading="eager"
            decoding="async"
          />
        </motion.div>
      </div>
    </div>
  </section>
}
