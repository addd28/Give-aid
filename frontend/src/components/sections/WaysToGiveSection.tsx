import { AppLink as Link } from '../AppLink'
import { motion } from 'framer-motion'
import { Heart, Building2, HandHeart, CalendarDays, BookOpen, ArrowRight } from 'lucide-react'
import { SectionFrame } from './SectionFrame'
const ways = [
  { title: 'Support a campaign that matters to you', text: 'Meet the NGO, review the goal and see how much has been raised.', href: '/programmes', icon: Heart, label: 'Explore Campaigns' },
  { title: 'Get to know the organizations behind the work', text: "Discover each NGO's mission, contact information and published campaigns.", href: '/ngos', icon: Building2, label: 'Meet the NGOs' },
  { title: 'Give to a cause', text: 'Support a general cause when you do not have a specific campaign in mind.', href: '/causes', icon: HandHeart, label: 'Browse Causes' },
  { title: 'Be part of an activity', text: 'Find upcoming campaign activities and register your interest.', href: '/events', icon: CalendarDays, label: 'Explore Events' },
  { title: 'Follow your giving', text: 'Sign in to view your account donation history. Guest donations have their own private access link.', href: '/user/donations', icon: BookOpen, label: 'My Donation History' },
]
export function WaysToGiveSection() {
  return <SectionFrame id="ways-to-give"><h2 className="headline-m max-w-[760px] text-balance">Many ways to help. One community that cares.</h2><div className="mt-6 flex flex-wrap gap-3"><Link className="button button-primary" to="/donate/new">Donate Now</Link><Link className="button" to="/help">How Giving Works</Link></div><div className="mt-8 grid gap-6 md:mt-12 md:grid-cols-2 lg:grid-cols-6">{ways.map((item, index) => <motion.article key={item.href} whileHover={{ y: -3 }} transition={{ duration: 0.25 }} className={'flex flex-col justify-between rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-6 lg:p-8 ' + (index < 2 ? 'min-h-[330px] lg:col-span-3' : 'min-h-[280px] lg:col-span-2')}><div><item.icon aria-hidden="true" className="mb-8 size-10 rounded-lg text-[var(--on-accent)] bg-[var(--accent)] p-2" /><h3 className="headline-xs max-w-[360px]">{item.title}</h3><p className="body-m mt-4 max-w-[400px] text-[var(--text-muted)]">{item.text}</p></div><Link className="text-link mt-8 inline-flex items-center gap-2" to={item.href}>{item.label}<ArrowRight className="size-4" /></Link></motion.article>)}</div></SectionFrame>
}
