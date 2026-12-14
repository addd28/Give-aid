import { useUiText } from '../locales/ui'
import { Link, Navigate, NavLink, Outlet, useLocation } from 'react-router-dom'
import { CalendarDays, HeartHandshake, MessageSquare, Send, UserRound } from 'lucide-react'
import { useSession } from './session'

const pages = [
  { to: '/user/applications', label: 'My Applications', icon: CalendarDays },
  { to: '/user/profile', label: "My Profile", icon: UserRound },
  { to: '/user/donations', label: "My Donations", icon: HeartHandshake },
  { to: '/user/registrations', label: "My Activities", icon: CalendarDays },
  { to: '/user/queries', label: "My Questions", icon: MessageSquare },
  { to: '/user/invitations', label: "Invite a Friend", icon: Send },
]

// Member pages remain part of the public website, with direct links to each task.
export function MemberLayout() {
  const t = useUiText()
  const session = useSession()!
  const location = useLocation()
  if (session.user.role === 'Admin') {
    if (/^\/user\/?$|^\/user\/profile\/?$/.test(location.pathname)) return <Navigate to="/admin" replace />
    // An admin can still complete a personal donation opened from the public site.
    return <section lang="en-US" className="page-width member-area"><Link className="text-link" to="/admin">{t("← Back to Administration")}</Link><div className="member-page"><Outlet /></div></section>
  }
  return <section lang="en-US" className="page-width member-area"><header className="member-area-heading"><div><p className="eyebrow">{t("GIVE-AID / ACCOUNT")}</p><h1>{t("Your account")}</h1></div><div className="member-greeting"><span className="member-greeting-avatar" aria-hidden="true">{session.user.fullName.trim().split(/\s+/).slice(-2).map(name => name.charAt(0)).join('')}</span><div><span>Welcome back</span><strong>{session.user.fullName}</strong></div></div></header><nav className="member-page-nav" aria-label={t("My Account")}>{pages.map(page => <NavLink key={page.to} to={page.to}><page.icon size={17} aria-hidden="true" />{t(page.label)}</NavLink>)}</nav><div className="member-page"><Outlet /></div></section>
}
