import { AppLink as Link } from '../AppLink'
import type { SiteSettings } from '../../shared/website'
import { useSession } from '../../auth/session'
import { publicContactEmail } from '../../shared/contact'
const FOOTER_COLUMNS = [
  { heading: 'Give-AID', links: [['Home','/'],['About Us','/about'],['Our Mission','/about/our-mission'],['Our Team','/about/our-team']] },
  { heading: 'Give', links: [['Charity Campaigns','/programmes'],['Donate Now','/donate/new'],['Explore Causes','/causes'],['NGO Directory','/ngos']] },
  { heading: 'Community', links: [['Events','/events'],['Activity Gallery','/gallery'],['Our Partners','/partners'],['Our Supporters','/about/our-supporters']] },
  { heading: 'Your Journey', links: [['My Profile','/user/profile'],['My Donation History','/user/donations'],['My Activities','/user/registrations'],['Invite a Friend','/user/invitations']] },
  { heading: 'Support', links: [['Help Center','/help'],['Contact Us','/contact'],['Ask a Question','/user/queries'],['Get Involved','/about/career-with-us']] },
  { heading: 'Account & Information', links: [['Login','/login'],['Register','/register'],['Privacy Policy','/privacy'],['Terms and Conditions','/terms']] },
]
export function Footer({ site }: { site?: SiteSettings }) {
  const email = publicContactEmail(site?.contactEmail)
  const session = useSession()
  const columns = session?.user.role === 'Admin' ? FOOTER_COLUMNS.map(column => column.heading === 'Your Journey' ? {
    heading: 'Administration', links: [['Dashboard', '/admin'], ['Programmes', '/admin/programmes'], ['Donations', '/admin/donations'], ['Members', '/admin/users']],
  } : column) : FOOTER_COLUMNS
  const brandName = site?.siteName || 'Give-AID'
  return <footer id="footer" className="theme-footer border-t border-[var(--border-subtle)] theme-inverse bg-[var(--action-primary)] text-[var(--text-inverse)]"><div className="mx-auto max-w-screen-2xl px-4 py-16 md:px-8 lg:px-10 xl:px-16"><div className="flex flex-col justify-between gap-6 border-b border-[var(--text-inverse-muted)] pb-12 sm:flex-row"><div><Link to="/" aria-label={brandName + ' — Home'} className="inline-flex items-center gap-2">{site?.logoUrl && <img className="size-7 object-contain" src={site.logoUrl} alt="" referrerPolicy="no-referrer" />}<span className="text-2xl font-semibold tracking-tight">{brandName === 'GIVE-AID' ? 'Give-AID' : brandName}</span><span aria-hidden="true" className="text-[var(--text-inverse)]">↗</span></Link><p className="mt-3 max-w-sm text-sm text-[var(--text-inverse-muted)]">Connecting generosity with community action.</p></div><address className="space-y-2 text-sm text-[var(--text-inverse-muted)] not-italic">{email && <p><a className="hover:text-[var(--text-inverse)]" href={'mailto:' + email}>{email}</a></p>}{site?.phone && <p><a className="hover:text-[var(--text-inverse)]" href={'tel:' + site.phone.replace(/[^+0-9]/g,'')}>{site.phone}</a></p>}{site?.address && <p>{site.address}</p>}<Link className="inline-block underline underline-offset-4 hover:text-[var(--text-inverse)]" to="/contact">Contact Us</Link></address></div><div className="mt-12 grid grid-cols-2 gap-8 sm:grid-cols-3 lg:grid-cols-6">{columns.map(col => <div key={col.heading}><h3 className="font-mono-ticker text-xs font-semibold uppercase tracking-wide text-[var(--text-inverse-muted)]">{col.heading}</h3><ul className="mt-4 space-y-3">{col.links.map(([label,to]) => <li key={to}><Link to={to} className="text-sm text-[var(--text-inverse-muted)] transition-colors hover:text-[var(--text-inverse)]">{label}</Link></li>)}</ul></div>)}</div><div className="mt-16 space-y-3 border-t border-[var(--text-inverse-muted)] pt-8 text-xs leading-relaxed text-[var(--text-inverse-muted)]"><p>© {new Date().getFullYear()} {brandName}. Every act of kindness matters.</p><p>This version uses simulated payments. No real money is charged.</p></div></div></footer>
}
