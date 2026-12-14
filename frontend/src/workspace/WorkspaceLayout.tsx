import { Suspense, useContext, useEffect, useRef, useState } from 'react'
import { Link, Outlet, useLocation, useNavigate } from 'react-router-dom'
import {
  ArrowUpRight, Building2, CalendarDays, ClipboardList, FileText, Handshake,
  HeartHandshake, Image, Layers, LayoutDashboard, LogOut, Menu, MessageSquare,
  ReceiptText, Search, Send, Settings, UserRound, Users, X,
} from 'lucide-react'
import { useSession, setSession } from '../auth/session'
import { SiteSettingsContext } from '../components/layout/SiteSettingsContext'
import { DataState } from '../components/DataStates'
import { initials } from './types'
import './admin-records.css'

const overview = { path: '/admin', title: 'Overview', icon: LayoutDashboard }
const adminGroups = [
  { title: 'Campaigns & content', items: [
    { path: '/admin/programmes', title: 'Campaigns', icon: Layers },
    { path: '/admin/posts', title: 'Posts', icon: FileText },
    { path: '/admin/ngos', title: 'Nonprofits', icon: Building2 },
    { path: '/admin/causes', title: 'Causes', icon: HeartHandshake },
    { path: '/admin/partners', title: 'Partners', icon: Handshake },
    { path: '/admin/content', title: 'Website pages', icon: FileText },
    { path: '/admin/gallery', title: 'Gallery', icon: Image },
  ] },
  { title: 'People & support', items: [
    { path: '/admin/volunteers', title: 'Volunteer openings', icon: Users },
    { path: '/admin/applications', title: 'Applications', icon: ClipboardList },
    { path: '/admin/registrations', title: 'Campaign registrations', icon: CalendarDays },
    { path: '/admin/queries', title: 'Member support', icon: MessageSquare },
    { path: '/admin/users', title: 'Members', icon: UserRound },
  ] },
  { title: 'Donations & finance', items: [
    { path: '/admin/donations', title: 'Donations', icon: HeartHandshake },
    { path: '/admin/recipients', title: 'PayPal account', icon: Building2 },
    { path: '/admin/funds', title: 'Fund ledger', icon: ReceiptText },
  ] },
  { title: 'Settings', items: [
    { path: '/admin/team', title: 'Team', icon: Users },
    { path: '/admin/settings', title: 'Website settings', icon: Settings },
    { path: '/admin/settings/gmail', title: 'Gmail', icon: Send },
  ] },
]

const destinations = adminGroups.flatMap(group => group.items).sort((a, b) => b.path.length - a.path.length)

function NavigationItems({ current, search = '', onNavigate }: { current: string; search?: string; onNavigate?: () => void }) {
  const words = search.trim().toLowerCase().split(/\s+/).filter(Boolean)
  const groups = adminGroups.map(group => ({
    title: group.title,
    items: group.items.filter(item => words.every(word => `${group.title} ${item.title} ${item.path}`.toLowerCase().includes(word))),
  }))
  const showOverview = words.every(word => overview.title.toLowerCase().includes(word))
  return <>
    {showOverview && <div className="account-nav-group account-nav-overview">
      <Link to={overview.path} aria-current={current === overview.path ? 'page' : undefined} onClick={onNavigate}>
        <overview.icon size={18} aria-hidden="true" /> {overview.title}
      </Link>
    </div>}
    {groups.filter(group => group.items.length > 0).map(group => <div className="account-nav-group" key={group.title}>
      <p>{group.title}</p>
      {group.items.map(item => <Link key={item.path} to={item.path} aria-current={current === item.path ? 'page' : undefined} onClick={onNavigate}>
        <item.icon size={18} aria-hidden="true" /><span>{item.title}</span>
      </Link>)}
    </div>)}
    {!showOverview && groups.every(group => group.items.length === 0) && <p className="account-nav-empty" role="status">No pages match your search.</p>}
  </>
}

function NavigationDialog({ current, mode, close }: { current: string; mode: 'menu' | 'search'; close: () => void }) {
  const element = useRef<HTMLDialogElement>(null)
  const searchInput = useRef<HTMLInputElement>(null)
  const closeButton = useRef<HTMLButtonElement>(null)
  const [search, setSearch] = useState('')

  useEffect(() => {
    const dialog = element.current!
    const focused = document.activeElement instanceof HTMLElement ? document.activeElement : null
    const overflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    if (typeof dialog.showModal === 'function') dialog.showModal()
    else dialog.setAttribute('open', '')
    if (mode === 'search') searchInput.current?.focus()
    else closeButton.current?.focus()
    return () => {
      document.body.style.overflow = overflow
      if (typeof dialog.close === 'function') dialog.close()
      else dialog.removeAttribute('open')
      if (focused?.isConnected) focused.focus({ preventScroll: true })
    }
  }, [mode])

  return <dialog ref={element} className="account-nav-dialog" data-drawer={mode === 'menu'} aria-modal="true"
    aria-labelledby="admin-navigation-title"
    onCancel={event => { event.preventDefault(); close() }}
    onKeyDown={event => { if (event.key === 'Escape') { event.preventDefault(); close() } }}
    onClick={event => { if (event.target === event.currentTarget) close() }}>
    <div className="account-nav-dialog-inner">
      <header>
        <h2 id="admin-navigation-title">Go to a page</h2>
        <button ref={closeButton} type="button" className="account-icon-button" onClick={close} aria-label="Close navigation"><X size={20} aria-hidden="true" /></button>
      </header>
      <label className="account-nav-search">
        <Search size={18} aria-hidden="true" /><span className="sr-only">Find a page</span>
        <input ref={searchInput} type="search" value={search} onChange={event => setSearch(event.target.value)} placeholder="Search admin pages…" />
      </label>
      <nav className="account-nav-results" aria-label="Navigation results">
        <NavigationItems current={current} search={search} onNavigate={close} />
        {!search.trim() && <Link className="account-nav-website" to="/" onClick={close}>View website <ArrowUpRight size={16} aria-hidden="true" /></Link>}
      </nav>
    </div>
  </dialog>
}

export function WorkspaceLayout() {
  const session = useSession()
  const site = useContext(SiteSettingsContext)
  const brand = site?.siteName || 'GIVE-AID'
  const location = useLocation()
  const navigate = useNavigate()
  const [navigation, setNavigation] = useState<'menu' | 'search' | null>(null)
  const current = destinations.find(item => location.pathname === item.path || location.pathname.startsWith(item.path + '/'))
  const currentPath = current?.path || overview.path
  const support = currentPath === '/admin/queries'

  useEffect(() => {
    function onKeyDown(event: KeyboardEvent) {
      if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault()
        setNavigation(currentMode => (currentMode === 'search' ? null : 'search'))
      }
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [])

  return <div lang="en-US" className={`account-shell account-shell--admin${support ? ' account-shell--support' : ''}`}>
    <aside className="account-sidebar">
      <Link to="/" className="account-brand" aria-label={brand + ' — Home'}>
        <span className="account-brand-icon"><HeartHandshake size={21} aria-hidden="true" /></span>
        <span className="account-brand-name"><strong>{brand}</strong><small>Administration</small></span>
      </Link>
      <nav className="account-navigation" aria-label="Admin navigation">
        <NavigationItems current={currentPath} />
      </nav>
      <div className="account-sidebar-bottom"><Link to="/"><ArrowUpRight size={16} aria-hidden="true" /> View website</Link></div>
    </aside>
    <div className="account-main">
      <header className="account-header">
        <div className="account-header-leading">
          <button type="button" className="account-icon-button account-menu-toggle" aria-label="Open account menu" aria-haspopup="dialog"
            aria-expanded={navigation === 'menu'} onClick={() => setNavigation('menu')}><Menu size={21} aria-hidden="true" /></button>
          <div>
            <p className="account-breadcrumb">Administration{current && <><span aria-hidden="true">/</span><Link to="/admin">Overview</Link></>}</p>
            <h1>{current?.title || 'Admin Overview'}</h1>
          </div>
        </div>
        <div className="account-header-actions">
          <button type="button" className="account-search-trigger" aria-haspopup="dialog" aria-expanded={navigation === 'search'}
            onClick={() => setNavigation('search')}>
            <Search size={15} aria-hidden="true" />
            <span>Find a page</span>
            <kbd className="account-kbd" aria-hidden="true">Ctrl K</kbd>
          </button>
          <div className="account-identity">
            <span className="account-avatar" aria-hidden="true">{initials(session?.user.fullName || '')}</span>
            <div><strong>{session?.user.fullName}</strong><span>Administrator</span></div>
          </div>
          <button className="account-icon-button account-signout" type="button" aria-label="Sign Out" title="Sign Out"
            onClick={() => { setSession(null); navigate('/login', { replace: true }) }}><LogOut size={19} aria-hidden="true" /></button>
        </div>
      </header>
      <section className={`account-content workspace-content${support ? ' account-content--support' : ''}`}>
        <Suspense fallback={<DataState loading retry={() => {}} />}><Outlet /></Suspense>
      </section>
    </div>
    {navigation && <NavigationDialog current={currentPath} mode={navigation} close={() => setNavigation(null)} />}
  </div>
}
