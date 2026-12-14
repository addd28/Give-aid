import { SupportGiveAidPage } from './donations/SandboxDonation'
import { AdminRecipients } from './completion/Accountability'
import { AdminFundLedger } from './completion/AdminFundLedger'
import { AdminPostEditor, PostsPage, PostPage, PostsList } from './completion/Posts'
import { GmailSettings, ProjectWorkspace } from './completion/ProjectWorkspace'
import { ProjectAccessPage } from './completion/ProjectAccess'
import { GiveAidFundsPage } from './completion/FundsPanel'
import { OpportunitiesPage, OpportunityDetail, AdminOpportunityEditor, ApplicationsPage, ApplicationDetail } from './completion/Volunteers'
import { SeoProvider } from './seo/SeoProvider'
import { PageMetadata } from './seo/PageMetadata'
import { CampaignUpdatePage } from './website/CampaignUpdate'
import { lazy, Suspense, useEffect } from 'react'
import { DataState } from './components/DataStates'
import { Link, Navigate, Outlet, Route, Routes, useLocation } from 'react-router-dom'
import type { Location } from 'react-router-dom'
import { useUiLanguage } from './locales/ui'
import { WorkspaceLayout } from './workspace/WorkspaceLayout'
const AdminDashboardPage = lazy(() => import('./workspace/Dashboards').then(module => ({ default: module.AdminDashboardPage })))
import { MemberLayout } from './auth/MemberLayout'
import { AuthPage, ProfilePage, RequireAuth, SessionExpiry } from './auth/AccountPages'
import { setSession, useSession } from './auth/session'
import { AdminUsersPage, DirectoryDetail, DirectoryEditor, DirectoryPage } from './directory/DirectoryPages'
import { FeaturedProgrammes, PartnersPage, ProgrammeDetailPage, ProgrammeListPage, PublishedPage } from './website/PublicWebsite'
import { useResource } from './api/useResource'
import type { SiteSettings } from './shared/website'
import { DonationModal } from './donations/DonationModal'
import { DonationDetailPage, DonationListPage } from './donations/DonationPages'
import { RegistrationsPage } from './community/RegistrationPages'
import { QueriesPage, QueryDetailPage } from './community/QueryPages'
import { InvitationsPage } from './community/InvitationPages'
import { GalleryPage, AdminGalleryPage } from './community/GalleryPages'

import { Navbar } from './components/layout/Navbar'
import { Footer } from './components/layout/Footer'
import { SiteSettingsContext } from './components/layout/SiteSettingsContext'
import { PolicyPage } from './website/PolicyPage'
import { HeroSection } from './components/sections/HeroSection'
import { NgoSection } from './components/sections/NgoSection'
import { CauseExplorerSection } from './components/sections/CauseExplorerSection'
import { GivingJourneySection } from './components/sections/GivingJourneySection'
import { StatisticsSection } from './components/sections/StatisticsSection'
import { ActivityGallerySection } from './components/sections/ActivityGallerySection'

const AdminContentEditor = lazy(() => import('./website/AdminContent').then(module => ({ default: module.AdminContentEditor })))
const AdminContentList = lazy(() => import('./website/AdminContent').then(module => ({ default: module.AdminContentList })))
const AdminProgrammeEditor = lazy(() => import('./website/AdminProgrammes').then(module => ({ default: module.AdminProgrammeEditor })))
const AdminProgrammeList = lazy(() => import('./website/AdminProgrammes').then(module => ({ default: module.AdminProgrammeList })))
const AdminUpdateEditor = lazy(() => import('./website/AdminProgrammes').then(module => ({ default: module.AdminUpdateEditor })))
const AdminUpdatesList = lazy(() => import('./website/AdminProgrammes').then(module => ({ default: module.AdminUpdatesList })))
const AdminSupportInbox = lazy(() => import('./community/AdminSupportInbox').then(module => ({ default: module.AdminSupportInbox })))
const AdminSupportThread = lazy(() => import('./community/AdminSupportInbox').then(module => ({ default: module.AdminSupportThread })))
const SupportInboxEmpty = lazy(() => import('./community/AdminSupportInbox').then(module => ({ default: module.SupportInboxEmpty })))

function PublicLayout() {
  const language = useUiLanguage()
  const session = useSession()
  const location = useLocation()
  const workspace = !!session && /^\/admin(\/|$)/.test(location.pathname)
  const site = useResource<SiteSettings>('/api/settings')

  useEffect(() => {
    window.addEventListener('giveaid-settings-saved', site.retry)
    return () => window.removeEventListener('giveaid-settings-saved', site.retry)
  }, [site.retry])

  return (
    <SiteSettingsContext.Provider value={site.data}><div className="flex min-h-screen min-h-dvh flex-col bg-[var(--surface-canvas)] text-[var(--text-primary)]">
      <a className="skip-link" href="#main-content">{language === 'vi' ? "Skip to main content" : 'Skip to Main Content'}</a>
      {!workspace && <Navbar
        site={site.data}
        session={session}
        onSignOut={() => setSession(null)}
      />}
      <main id="main-content" className="flex-1">
        <Outlet />
      </main>
      {!workspace && <Footer site={site.data} />}
    </div></SiteSettingsContext.Provider>
  )
}

function HomePage() {
  return <>
    <HeroSection /><FeaturedProgrammes /><CauseExplorerSection /><GivingJourneySection /><ActivityGallerySection />
    <div className="home-trust"><NgoSection /><StatisticsSection /></div>
  </>
}

function NotFoundPage() {
  const language = useUiLanguage()
  if (language === 'vi') return <section className="page-width content-page"><h1>Page Not Found</h1><Link to="/admin">Return to Admin</Link></section>
  return <section className="page-width content-page"><p className="eyebrow">404 / PAGE NOT FOUND</p><PageMetadata title="Page not found" noindex /><h1>The page you are looking for is not here.</h1><p className="page-description">The link may have changed. You can start again from the home page.</p><Link className="button button-primary" to="/">Back to Home <span aria-hidden="true">↗</span></Link></section>
}

export function AppRoutes() { return <SeoProvider><Suspense fallback={<section className="page-width content-page"><DataState loading retry={() => {}} /></section>}><ApplicationRoutes /></Suspense></SeoProvider> }

function ApplicationRoutes() {
  const location = useLocation()
  const donationOpen = ['/donate/new', '/user/donations/new'].includes(location.pathname)
  const background = donationOpen ? location.state?.donationBackground as Location | undefined : undefined
  const pageLocation = donationOpen ? background || { ...location, pathname: '/donate', search: '', hash: '' } : location
  useEffect(() => {
    if (pageLocation.hash) return
    if (typeof window !== 'undefined' && typeof window.scrollTo === 'function') {
      try { window.scrollTo({ top: 0, left: 0, behavior: 'instant' }) }
      catch { window.scrollTo(0, 0) }
    }
  }, [pageLocation.pathname, pageLocation.hash])
  return <><SessionExpiry /><div inert={donationOpen} aria-hidden={donationOpen || undefined}><Routes location={pageLocation}><Route element={<PublicLayout />}>
    <Route index element={<HomePage />} />
    <Route path="support-giveaid" element={<SupportGiveAidPage />} /><Route path="giveaid/use-of-funds" element={<GiveAidFundsPage />} />
    <Route path="volunteers" element={<OpportunitiesPage />} /><Route path="volunteers/:id" element={<OpportunityDetail />} />
    <Route path="posts" element={<PostsPage />} /><Route path="posts/:id" element={<PostPage />} />
    <Route path="gallery" element={<GalleryPage />} />
    <Route path="privacy" element={<PolicyPage />} /><Route path="terms" element={<PolicyPage terms />} />
    <Route path="donations/:donationId" element={<section lang="en-US" className="page-width content-page"><DonationDetailPage guest /></section>} />
    <Route path="events" element={<ProgrammeListPage events />} />
    <Route path="donate" element={<ProgrammeListPage donate />} /><Route path="programmes" element={<ProgrammeListPage />} /><Route path="programmes/:slug" element={<ProgrammeDetailPage />} /><Route path="programmes/:slug/updates/:updateId" element={<CampaignUpdatePage />} />
    <Route path="about" element={<PublishedPage slug="about-us" />} /><Route path="about/:slug" element={<PublishedPage />} />
    <Route path="help" element={<PublishedPage slug="help-centre" />} /><Route path="contact" element={<PublishedPage slug="contact-us" />} />
    <Route path="pages/:slug" element={<PublishedPage />} /><Route path="partners" element={<PartnersPage />} />
    <Route path="register" element={<AuthPage register />} /><Route path="login" element={<AuthPage />} />
    <Route path="ngos" element={<DirectoryPage kind="ngos" />} /><Route path="ngos/:slug" element={<DirectoryDetail kind="ngos" />} />
    <Route path="causes" element={<DirectoryPage kind="causes" />} /><Route path="causes/:slug" element={<DirectoryDetail kind="causes" />} />
    <Route element={<RequireAuth />}><Route path="user" element={<MemberLayout />}>
      <Route index element={<Navigate to="profile" replace />} />
      <Route path="profile" element={<ProfilePage />} /><Route path="applications" element={<ApplicationsPage />} /><Route path="applications/:id" element={<ApplicationDetail />} />
      <Route path="donations"><Route index element={<DonationListPage />} /><Route path=":donationId" element={<DonationDetailPage />} /></Route>
      <Route path="registrations" element={<RegistrationsPage />} />
      <Route path="queries"><Route index element={<QueriesPage />} /><Route path=":queryId" element={<QueryDetailPage />} /></Route>
      <Route path="invitations" element={<InvitationsPage />} />
    </Route></Route>
    <Route element={<RequireAuth admin />}><Route path="admin" element={<WorkspaceLayout />}>
      <Route index element={<AdminDashboardPage />} />
      {(['ngos', 'causes'] as const).map(kind => <Route key={kind} path={kind}><Route index element={<DirectoryPage kind={kind} admin />} /><Route path="new" element={<DirectoryEditor kind={kind} />} /><Route path=":id/edit" element={<DirectoryEditor kind={kind} />} /></Route>)}
      <Route path="users" element={<AdminUsersPage />} /><Route path="recipients" element={<AdminRecipients />} /><Route path="funds" element={<AdminFundLedger />} /><Route path="volunteers" element={<OpportunitiesPage admin />} /><Route path="volunteers/new" element={<AdminOpportunityEditor />} /><Route path="volunteers/:id/edit" element={<AdminOpportunityEditor />} /><Route path="applications" element={<ApplicationsPage admin />} /><Route path="applications/:id" element={<ApplicationDetail admin />} />
      <Route path="posts" element={<PostsList admin />} /><Route path="posts/new" element={<AdminPostEditor />} /><Route path="posts/:id/edit" element={<AdminPostEditor />} />
      <Route path="settings/gmail" element={<GmailSettings />} />
      <Route path="users/:userId/project-access" element={<ProjectAccessPage />} />
      <Route path="registrations" element={<RegistrationsPage admin />} />
      <Route path="queries" element={<AdminSupportInbox />}><Route index element={<SupportInboxEmpty />} /><Route path=":queryId" element={<AdminSupportThread />} /></Route>
      <Route path="invitations" element={<InvitationsPage admin />} />
      <Route path="gallery" element={<AdminGalleryPage />} />
      <Route path="donations"><Route index element={<DonationListPage admin />} /><Route path=":donationId" element={<DonationDetailPage admin />} /></Route>
      <Route path="programmes"><Route index element={<AdminProgrammeList />} /><Route path="new" element={<AdminProgrammeEditor />} /><Route path=":programmeId" element={<ProjectWorkspace />} /><Route path=":programmeId/edit" element={<AdminProgrammeEditor />} /><Route path=":programmeId/updates" element={<AdminUpdatesList />} /><Route path=":programmeId/updates/new" element={<AdminUpdateEditor />} /><Route path=":programmeId/updates/:updateId/edit" element={<AdminUpdateEditor />} /></Route>
      {(['pages', 'partners', 'team'] as const).map(kind => <Route key={kind} path={kind === 'pages' ? 'content' : kind}><Route index element={<AdminContentList kind={kind} />} /><Route path="new" element={<AdminContentEditor kind={kind} />} /><Route path=":id/edit" element={<AdminContentEditor kind={kind} />} /></Route>)}
      <Route path="settings" element={<AdminContentEditor kind="settings" />} />
    </Route></Route>
    <Route path="*" element={<NotFoundPage />} />
  </Route></Routes></div>{donationOpen && <Routes><Route path="donate/new" element={<DonationModal />} /><Route path="user/donations/new" element={<DonationModal />} /></Routes>}</>
}
