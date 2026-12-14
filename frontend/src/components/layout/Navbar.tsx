import { useUiText } from '../../locales/ui'
import React, { useState, useRef, useEffect, useCallback } from 'react';
import { AppLink as Link } from '../AppLink';
import { AnimatePresence, motion } from 'framer-motion';
import { ArrowRight, ChevronDown, ChevronLeft, UserRound } from 'lucide-react';
import {
  NAV_ORDER,
  PRODUCTS_MENU,
  SOLUTIONS_MENU,
  PARTNERS_MENU,
  RESOURCES_MENU,
  type NavMenuKey,
  type NavRichItem,
  type FeaturedMenuCard,
} from '../../data/navigationData';
import { NavBadgeIcon } from './NavBadgeIcon';
import type { SiteSettings } from '../../shared/website';
import type { AuthSession } from '../../shared/accounts';

interface NavbarProps {
  site?: SiteSettings;
  session?: AuthSession | null;
  onSignOut?: () => void;
}

const contentVariants = {
  enter: (direction: number) => ({
    opacity: 0,
    x: direction === 0 ? 0 : direction > 0 ? 52 : -52,
    y: direction === 0 ? 8 : 0,
  }),
  center: {
    opacity: 1,
    x: 0,
    y: 0,
    transition: {
      opacity: { duration: 0.24, ease: [0.4, 0, 0.2, 1] as const },
      x: { duration: 0.42, ease: [0.4, 0, 0.2, 1] as const },
      y: { duration: 0.35, ease: [0.4, 0, 0.2, 1] as const },
    },
  },
  exit: (direction: number) => ({
    opacity: 0,
    x: direction === 0 ? 0 : direction > 0 ? -52 : 52,
    y: direction === 0 ? 4 : 0,
    transition: {
      opacity: { duration: 0.2, ease: [0.4, 0, 0.2, 1] as const },
      x: { duration: 0.38, ease: [0.4, 0, 0.2, 1] as const },
    },
  }),
};

const SmartLink: React.FC<{
  href: string;
  onClick?: () => void;
  className?: string;
  children: React.ReactNode;
}> = ({ href, onClick, className, children }) => {
  if (href.startsWith('/')) {
    return (
      <Link to={href} onClick={onClick} className={className}>
        {children}
      </Link>
    );
  }
  return (
    <a href={href} onClick={onClick} className={className}>
      {children}
    </a>
  );
};

export const Navbar: React.FC<NavbarProps> = ({
  site,
  session,
  onSignOut,
}) => {
  const t = useUiText()
  const [activeMenu, setActiveMenu] = useState<NavMenuKey | null>(null);
  const [direction, setDirection] = useState<number>(0);
  const [viewportHeight, setViewportHeight] = useState<number>(240);

  // Mobile menu state
  const [mobileOpen, setMobileOpen] = useState(false);
  const [mobileSubmenu, setMobileSubmenu] = useState<NavMenuKey | null>(null);

  const closeTimerRef = useRef<number | null>(null);
  const activePanelRef = useRef<HTMLDivElement | null>(null);
  const mobilePanelRef = useRef<HTMLDivElement | null>(null);
  const mobileHeaderRef = useRef<HTMLDivElement | null>(null);
  const mobileTriggerRef = useRef<HTMLButtonElement | null>(null);

  useEffect(() => () => {
    if (closeTimerRef.current !== null) window.clearTimeout(closeTimerRef.current);
  }, []);

  useEffect(() => {
    if (!mobileOpen) return;
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    const trapFocus = (event: KeyboardEvent) => {
      if (event.key !== 'Tab') return;
      const elements = [...Array.from(mobileHeaderRef.current?.querySelectorAll<HTMLElement>('a[href], button:not(:disabled)') || []), ...Array.from(mobilePanelRef.current?.querySelectorAll<HTMLElement>('a[href], button:not(:disabled)') || [])];
      const first = elements[0], last = elements.at(-1);
      if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last?.focus(); }
      else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first?.focus(); }
    };
    const closeAtDesktop = () => { if (window.innerWidth >= 1280) setMobileOpen(false); };
    document.addEventListener('keydown', trapFocus);
    window.addEventListener('resize', closeAtDesktop);
    return () => { document.body.style.overflow = previousOverflow; document.removeEventListener('keydown', trapFocus); window.removeEventListener('resize', closeAtDesktop); };
  }, [mobileOpen, mobileSubmenu]);

  const clearCloseTimer = () => {
    if (closeTimerRef.current !== null) {
      window.clearTimeout(closeTimerRef.current);
      closeTimerRef.current = null;
    }
  };

  const scheduleClose = () => {
    clearCloseTimer();
    closeTimerRef.current = window.setTimeout(() => {
      setActiveMenu(null);
      setDirection(0);
    }, 130);
  };

  const handleTriggerEnter = (menu: NavMenuKey) => {
    clearCloseTimer();
    if (activeMenu === menu) return;

    if (activeMenu === null) {
      setDirection(0);
    } else {
      const prevIdx = NAV_ORDER.indexOf(activeMenu);
      const nextIdx = NAV_ORDER.indexOf(menu);
      setDirection(nextIdx > prevIdx ? 1 : -1);
    }
    setActiveMenu(menu);
  };

  const handleCloseImmediately = useCallback(() => {
    clearCloseTimer();
    setActiveMenu(null);
    setDirection(0);
  }, []);

  // Measure active panel height dynamically for smooth viewport height morphing
  useEffect(() => {
    if (!activeMenu || !activePanelRef.current) return;
    const el = activePanelRef.current;
    const updateHeight = () => {
      if (el && el.offsetHeight > 0) {
        setViewportHeight(el.offsetHeight);
      }
    };
    updateHeight();
    if (typeof ResizeObserver !== 'undefined') {
      const observer = new ResizeObserver(updateHeight);
      observer.observe(el);
      return () => observer.disconnect();
    }
  }, [activeMenu]);

  // Close on Escape
  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        handleCloseImmediately();
        setMobileOpen(false);
        if (mobileOpen) mobileTriggerRef.current?.focus();
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [handleCloseImmediately, mobileOpen]);

  const navTriggers: { key: NavMenuKey; label: string }[] = [
    { key: 'products', label: 'Donate' },
    { key: 'solutions', label: 'About Us' },
    { key: 'partners', label: 'Our Partners' },
    { key: 'resources', label: 'Help Center' },
  ];

  const brandName = site?.siteName || 'GIVE-AID';

  return (
    <>
      <header onBlur={event => { if (!event.currentTarget.contains(event.relatedTarget as Node | null)) handleCloseImmediately() }} className="sticky top-0 z-50 w-full">
        {/* Main Navbar Bar */}
        <div
          onMouseLeave={scheduleClose}
          className="relative border-b border-[var(--border-subtle)] bg-[var(--surface-card)] backdrop-blur-xl transition-colors"
        >
          <div className="mx-auto flex h-[62px] max-w-screen-2xl items-center justify-between px-4 md:px-8 lg:px-10 xl:px-16">
            {/* Desktop Left: Brand + Mega-Menu Triggers */}
            <div className="flex items-center gap-3 xl:gap-6">
              <Link
                to="/"
                onClick={handleCloseImmediately}
                className="group relative z-20 flex shrink-0 items-center gap-1.5 py-1 text-[var(--text-primary)] focus:outline-none"
                aria-label={`${brandName} — Home`}
              >
                {site?.logoUrl ? (
                  <img
                    className="size-7 object-contain"
                    src={site.logoUrl}
                    alt=""
                    referrerPolicy="no-referrer"
                  />
                ) : null}
                <span className="text-[22px] font-semibold tracking-[-0.04em]">
                  {site?.siteName && site.siteName !== 'GIVE-AID' ? site.siteName : 'Give-AID'}
                </span>
                <svg
                  className="size-5 text-[var(--text-primary)] transition-transform duration-300 group-hover:translate-x-0.5 group-hover:-translate-y-0.5"
                  viewBox="0 0 24 24"
                  fill="currentColor"
                  aria-hidden="true"
                >
                  <path d="M5 18.5L16.5 7H9.5V4.5H20.5V15.5H18V8.5L6.5 20L5 18.5Z" />
                </svg>
              </Link>

              {/* Desktop Navigation Triggers */}
              <nav aria-label={t("Main Navigation")} className="hidden xl:flex">
                <ul
                  data-has-open={activeMenu !== null ? 'true' : 'false'}
                  className="nav-trigger-list flex items-center gap-0.5"
                >
                  <li className="list-none">
                    <Link to="/"
                      data-navbar-trigger
                      onMouseEnter={handleCloseImmediately}
                      className="inline-flex h-10 items-center rounded-md px-3 text-[14px] font-medium transition-colors duration-200 focus:outline-none"
                    >Home</Link>
                  </li>
                  <li className="list-none"><Link to="/posts" onMouseEnter={handleCloseImmediately} className="inline-flex h-10 items-center rounded-md px-3 text-[14px] font-medium">Posts</Link></li>
                  {navTriggers.map(({ key, label }) => {
                    const isOpen = activeMenu === key;
                    return (
                      <li key={key} className="list-none">
                        {key === 'products' && <Link to="/support-giveaid" onClick={handleCloseImmediately} className="inline-flex h-10 items-center rounded-md px-3 text-[14px] font-medium">Donate</Link>}
                        <button
                          type="button"
                          aria-label={key === 'products' ? 'Open Donate menu' : undefined}
                          data-navbar-trigger
                          data-state={isOpen ? 'open' : 'closed'}
                          aria-expanded={isOpen}
                          onMouseEnter={() => handleTriggerEnter(key)}
                          onClick={() => {
                            if (activeMenu === key) {
                              handleCloseImmediately();
                            } else {
                              handleTriggerEnter(key);
                            }
                          }}
                          className="group inline-flex h-10 cursor-pointer items-center gap-1.5 rounded-md px-3 text-[14px] font-medium transition-colors duration-200 focus:outline-none"
                        >
                          {key !== 'products' && <span>{label}</span>}
                          <ChevronDown
                            className={`size-3.5 transition-transform duration-250 ease-[cubic-bezier(0.6,0,0.2,0.5)] ${
                              isOpen ? 'rotate-180' : 'rotate-0'
                            }`}
                          />
                        </button>
                      </li>
                    );
                  })}

                  
                </ul>
              </nav>
            </div>

            {/* Desktop Right CTAs */}
            <div className="hidden items-center gap-2 xl:flex xl:gap-3">
              {session ? (
                <>
                  <Link
                    to={session.user.role === 'Admin' ? '/admin' : '/user/profile'}
                    className="rounded-md px-3.5 py-2.5 text-[14px] font-medium text-[var(--text-primary)] transition-colors duration-200 hover:bg-[var(--surface-card)]"
                  >
                    {session.user.role === 'Admin' ? t("Administration") : t("My Profile")}
                  </Link>
                  <button
                    type="button"
                    onClick={() => onSignOut?.()}
                    className="cursor-pointer rounded-md px-3.5 py-2.5 text-[14px] font-medium text-[var(--text-primary)] transition-colors duration-200 hover:bg-[var(--surface-card)]"
                  >{t("\n                    Sign Out\n                  ")}</button>
                </>
              ) : (
                <Link
                  to="/login"
                  className="rounded-md px-3.5 py-2.5 text-[14px] font-medium text-[var(--text-primary)] transition-colors duration-200 hover:bg-[var(--surface-card)]"
                >
                  Login
                </Link>
              )}

              <Link to="/support-giveaid" onClick={() => setMobileOpen(false)} className="theme-primary-action cursor-pointer rounded-md px-4 py-2.5 text-[14px] font-medium transition-colors duration-200">Donate to Give-AID</Link>
              {!session && <Link
                to="/register"
                className="theme-secondary-action rounded-md px-4 py-2.5 text-[14px] font-medium transition-colors duration-200"
              >
                Register
              </Link>}
            </div>

            {/* Mobile Navbar Header (<1280px) */}
            <div ref={mobileHeaderRef} data-mobile-header className="flex w-full items-center justify-end gap-2 xl:hidden">
              {mobileOpen && mobileSubmenu && (
                <button
                  type="button"
                  onClick={() => setMobileSubmenu(null)}
                  className="mr-auto inline-flex items-center gap-1 rounded-full bg-[var(--surface-card)] px-3 py-1.5 text-[13px] font-medium text-[var(--text-primary)]"
                >
                  <ChevronLeft className="size-3.5" />
                  <span>Back</span>
                </button>
              )}

              {session && <Link to={session.user.role === 'Admin' ? '/admin' : '/user/profile'} onClick={() => setMobileOpen(false)} aria-label={session.user.role === 'Admin' ? t("Open Administration") : t("Open My Account")} className="inline-flex size-9 items-center justify-center rounded-full border border-[var(--border-subtle)] bg-[var(--surface-card)]"><UserRound size={18} aria-hidden="true" /></Link>}
              <Link to="/support-giveaid" onClick={() => setMobileOpen(false)} className="theme-primary-action rounded-md px-3 py-2 text-[13px] font-medium">Donate to Give-AID</Link>

              {/* Three-Line Morphing Hamburger Button */}
              <button
                ref={mobileTriggerRef}
                type="button"
                aria-label={mobileOpen ? 'Close navigation menu' : 'Open navigation menu'}
                aria-expanded={mobileOpen}
                aria-controls="mobile-navigation"
                onClick={() => {
                  setMobileOpen((prev) => !prev);
                  setMobileSubmenu(null);
                }}
                className="relative flex size-10 items-center justify-center rounded-md border border-[var(--border-subtle)] bg-[var(--surface-card)] text-[var(--text-primary)]"
              >
                <span
                  className={`absolute h-[1.5px] w-[18px] rounded-full bg-current transition-all duration-250 ${
                    mobileOpen ? 'opacity-0' : '-translate-y-[5px] opacity-100'
                  }`}
                />
                <span
                  className={`absolute h-[1.5px] w-[18px] rounded-full bg-current transition-transform duration-250 ${
                    mobileOpen ? 'rotate-45' : 'rotate-0'
                  }`}
                />
                <span
                  className={`absolute h-[1.5px] w-[18px] rounded-full bg-current transition-all duration-250 ${
                    mobileOpen ? '-rotate-45 opacity-100' : 'translate-y-[5px] opacity-100'
                  }`}
                />
              </button>
            </div>
          </div>

          {/* Desktop Mega-Menu Morphing Viewport (Animated navigation) */}
          <AnimatePresence>
            {activeMenu !== null && (
              <div
                onMouseEnter={clearCloseTimer}
                onMouseLeave={scheduleClose}
                className="absolute inset-x-0 top-full z-50 hidden xl:block"
              >
                <div className="mx-auto max-w-[1040px] px-4 md:px-6">
                  <motion.div
                    initial={{ opacity: 0, height: viewportHeight, y: -4 }}
                    animate={{ opacity: 1, height: viewportHeight, y: 0 }}
                    exit={{ opacity: 0, height: 0, y: -4 }}
                    transition={{
                      height: { duration: 0.3, ease: [0.45, 0.05, 0.55, 0.95] },
                      opacity: { duration: 0.22, ease: [0.45, 0.05, 0.55, 0.95] },
                      y: { duration: 0.24, ease: [0.45, 0.05, 0.55, 0.95] },
                    }}
                    className="relative grid overflow-hidden rounded-b-2xl border-x border-b border-[var(--border-subtle)] bg-[var(--surface-card)] shadow-[0_24px_48px_-14px_var(--shadow-panel)]"
                  >
                    <AnimatePresence initial={false} custom={direction} mode="popLayout">
                      <motion.div
                        key={activeMenu}
                        custom={direction}
                        variants={contentVariants}
                        initial="enter"
                        animate="center"
                        exit="exit"
                        className="col-start-1 row-start-1 w-full self-start"
                      >
                        <div ref={activePanelRef} className="w-full p-5 xl:p-6">
                          {activeMenu === 'products' && (
                            <ProductsMegaPanel onSelect={handleCloseImmediately} />
                          )}
                          {activeMenu === 'solutions' && (
                            <SolutionsMegaPanel onSelect={handleCloseImmediately} />
                          )}
                          {activeMenu === 'partners' && (
                            <PartnersMegaPanel onSelect={handleCloseImmediately} />
                          )}
                          {activeMenu === 'resources' && (
                            <ResourcesMegaPanel onSelect={handleCloseImmediately} />
                          )}
                        </div>
                      </motion.div>
                    </AnimatePresence>
                  </motion.div>
                </div>
              </div>
            )}
          </AnimatePresence>

          {/* Mobile Slide-Down Drawer (<1280px) */}
          <AnimatePresence>
            {mobileOpen && (
              <motion.div
                id="mobile-navigation"
                ref={mobilePanelRef}
                initial={{ opacity: 0, height: 0 }}
                animate={{ opacity: 1, height: 'calc(100dvh - 63px)' }}
                exit={{ opacity: 0, height: 0 }}
                transition={{ duration: 0.26, ease: [0.45, 0.05, 0.55, 0.95] }}
                className="overflow-y-auto border-t border-[var(--border-subtle)] bg-[var(--surface-card)] px-4 py-6 xl:hidden"
              >
                {mobileSubmenu === null ? (
                  <div className="flex h-full flex-col justify-between">
                    <div className="divide-y divide-[var(--border-subtle)]">
                      <Link to="/support-giveaid" onClick={() => setMobileOpen(false)} className="flex items-center justify-between py-4 text-[18px] font-medium">
                        Donate <ArrowRight className="size-4 text-[var(--text-muted)]" />
                      </Link>
                      {navTriggers.map(({ key, label }) => (
                        <button
                          key={key}
                          type="button"
                          onClick={() => setMobileSubmenu(key)}
                          className="flex w-full items-center justify-between py-4 text-left text-[18px] font-medium text-[var(--text-primary)]"
                        >
                          <span>{key === 'products' ? 'Ways to Give' : label}</span>
                          <ArrowRight className="size-4 text-[var(--text-muted)]" />
                        </button>
                      ))}
                      <Link
                        to="/"
                        onClick={() => setMobileOpen(false)}
                        className="flex w-full items-center justify-between py-4 text-left text-[18px] font-medium text-[var(--text-primary)]"
                      >
                        <span>Home</span>
                        <ArrowRight className="size-4 text-[var(--text-muted)]" />
                      </Link>
                      <Link
                        to="/programmes"
                        onClick={() => setMobileOpen(false)}
                        className="flex w-full items-center justify-between py-4 text-left text-[18px] font-medium text-[var(--text-primary)]"
                      >
                        <span>Campaigns</span>
                        <ArrowRight className="size-4 text-[var(--text-muted)]" />
                      </Link>
                      {[['/posts', 'Posts'], ['/volunteers', 'Volunteer Opportunities']].map(([path, label]) => <Link key={path} to={path} onClick={() => setMobileOpen(false)} className="flex items-center justify-between py-4 text-[18px] font-medium">{label}<ArrowRight className="size-4 text-[var(--text-muted)]" /></Link>)}
                    </div>

                    <div className="mt-8 flex flex-col gap-3 border-t border-[var(--border-subtle)] pt-6">
                      {session ? (
                        <>
                          <Link
                            to={session.user.role === 'Admin' ? '/admin' : '/user/profile'}
                            onClick={() => setMobileOpen(false)}
                            className="theme-secondary-action w-full rounded-lg py-3.5 text-center text-[15px] font-medium"
                          >
                            {session.user.role === 'Admin' ? t("Administration") : t("My Profile")}
                          </Link>
                          <button
                            type="button"
                            onClick={() => {
                              setMobileOpen(false);
                              onSignOut?.();
                            }}
                            className="w-full rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-card)] py-3.5 text-[15px] font-medium text-[var(--text-primary)]"
                          >{t("\n                            Sign Out\n                          ")}</button>
                        </>
                      ) : (
                        <>
                          <Link
                            to="/register"
                            onClick={() => setMobileOpen(false)}
                            className="theme-secondary-action w-full rounded-lg py-3.5 text-center text-[15px] font-medium"
                          >
                            Register
                          </Link>
                          <Link
                            to="/login"
                            onClick={() => setMobileOpen(false)}
                            className="w-full rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-card)] py-3.5 text-center text-[15px] font-medium text-[var(--text-primary)]"
                          >
                            Login
                          </Link>
                        </>
                      )}
                    </div>
                  </div>
                ) : (
                  <div className="space-y-6 pb-8">
                    {mobileSubmenu === 'products' && (
                      <ProductsMegaPanel
                        onSelect={() => {
                          setMobileOpen(false);
                          setMobileSubmenu(null);
                        }}
                      />
                    )}
                    {mobileSubmenu === 'solutions' && (
                      <SolutionsMegaPanel
                        onSelect={() => {
                          setMobileOpen(false);
                          setMobileSubmenu(null);
                        }}
                      />
                    )}
                    {mobileSubmenu === 'partners' && (
                      <PartnersMegaPanel
                        onSelect={() => {
                          setMobileOpen(false);
                          setMobileSubmenu(null);
                        }}
                      />
                    )}
                    {mobileSubmenu === 'resources' && (
                      <ResourcesMegaPanel
                        onSelect={() => {
                          setMobileOpen(false);
                          setMobileSubmenu(null);
                        }}
                      />
                    )}
                  </div>
                )}
              </motion.div>
            )}
          </AnimatePresence>
        </div>
      </header>

      {/* Desktop Page Backdrop Overlay when Mega-Menu is Open */}
      <AnimatePresence>
        {activeMenu !== null && (
          <motion.div
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            transition={{ duration: 0.28, ease: [0.45, 0.05, 0.55, 0.95] }}
            onClick={handleCloseImmediately}
            className="fixed inset-0 z-40 hidden bg-[var(--overlay)] backdrop-blur-[1.5px] xl:block"
          />
        )}
      </AnimatePresence>
    </>
  );
};

/* ============================================================================
 * SUB-COMPONENTS FOR THE 4 MEGA-MENU PANELS (MATCHING VIDEO 00:00 - 00:04)
 * ============================================================================ */

const RichMenuItemRow: React.FC<{ item: NavRichItem; onSelect: () => void }> = ({
  item,
  onSelect,
}) => (
  <SmartLink
    href={item.href}
    onClick={onSelect}
    className="group/item -mx-1.5 flex items-start gap-3.5 rounded-lg p-1.5 transition-colors duration-150 hover:bg-[var(--surface-card)]"
  >
    <NavBadgeIcon type={item.badgeType} />
    <div className="min-w-0 flex-1">
      <div className="flex items-center gap-1">
        <span className="text-[14px] font-medium leading-snug text-[var(--text-primary)]">
          {item.title}
        </span>
        <ArrowRight className="size-3.5 -translate-x-1 text-[var(--text-primary)] opacity-0 transition-all duration-200 group-hover/item:translate-x-0.5 group-hover/item:opacity-100" />
      </div>
      <p className="mt-0.5 text-[12.5px] leading-snug text-[var(--text-muted)]">{item.subtitle}</p>
    </div>
  </SmartLink>
);

const FeaturedColumnCard: React.FC<{ card: FeaturedMenuCard; onSelect: () => void }> = ({
  card,
  onSelect,
}) => (
  <div className="flex flex-col justify-between border-t border-[var(--border-subtle)] pt-4 lg:border-t-0 lg:border-l lg:pl-6 lg:pt-0">
    <div>
      <p className="font-mono-ticker text-[10px] font-medium uppercase tracking-[0.08em] text-[var(--text-muted)]">
        FEATURED
      </p>
      <SmartLink
        href={card.href}
        onClick={onSelect}
        className="group/feat mt-2.5 block focus:outline-none"
      >
        <div
          className={`relative flex w-full flex-col items-center justify-center overflow-hidden rounded-xl border border-[var(--border-subtle)] bg-gradient-to-br ${card.accentGradient} px-4 py-4 text-center transition-all duration-300 group-hover/feat:border-[var(--border-subtle)] group-hover/feat:shadow-sm`}
        >
          <div className="pointer-events-none absolute inset-0 bg-[linear-gradient(to_right,var(--grid-color)_1px,transparent_1px),linear-gradient(to_bottom,var(--grid-color)_1px,transparent_1px)] bg-[size:20px_20px]" />
          <div className="pointer-events-none absolute -right-6 -bottom-6 size-20 rounded-full bg-[var(--accent)] blur-2xl transition-transform duration-500 group-hover/feat:scale-125" />

          <span className="relative text-[10px] font-medium tracking-wide text-[var(--text-muted)]">
            {card.eyebrow}
          </span>
          <span className="relative mt-0.5 text-[24px] font-semibold tracking-[-0.04em] text-[var(--text-primary)] transition-transform duration-300 group-hover/feat:scale-[1.03]">
            {card.brandTitle}
          </span>
          <span className="relative mt-0.5 text-[10px] text-[var(--text-muted)]">{card.brandSub}</span>
        </div>

        <div className="mt-2.5 flex items-center gap-1">
          <h4 className="text-[13.5px] font-medium text-[var(--text-primary)]">{card.title}</h4>
          <ArrowRight className="size-3.5 -translate-x-1 text-[var(--text-primary)] opacity-0 transition-all duration-200 group-hover/feat:translate-x-0.5 group-hover/feat:opacity-100" />
        </div>
        <p className="mt-0.5 text-[12px] leading-snug text-[var(--text-muted)]">{card.description}</p>
      </SmartLink>
    </div>
  </div>
);

/* 1. PRODUCTS PANEL */
const ProductsMegaPanel: React.FC<{ onSelect: () => void }> = ({ onSelect }) => (
  <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
    <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:col-span-9 lg:grid-cols-3">
      {PRODUCTS_MENU.columns.map((colGroups, colIdx) => (
        <div key={colIdx} className="space-y-5">
          {colGroups.map((group) => (
            <div key={group.heading}>
              <p className="font-mono-ticker mb-2.5 text-[10px] font-medium uppercase tracking-[0.08em] text-[var(--text-muted)]">
                {group.heading}
              </p>
              <div className="space-y-1.5">
                {group.items.map((item) => (
                  <RichMenuItemRow key={item.id} item={item} onSelect={onSelect} />
                ))}
              </div>
            </div>
          ))}
        </div>
      ))}
    </div>

    <div className="lg:col-span-3">
      <FeaturedColumnCard card={PRODUCTS_MENU.featured} onSelect={onSelect} />
    </div>
  </div>
);

/* 2. SOLUTIONS PANEL (Compact & balanced layout) */
const SolutionsMegaPanel: React.FC<{ onSelect: () => void }> = ({ onSelect }) => (
  <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
    <div className="lg:col-span-6">
      <p className="font-mono-ticker mb-2.5 text-[10px] font-medium uppercase tracking-[0.08em] text-[var(--text-muted)]">
        OUR PURPOSE
      </p>

      <SmartLink
        href={SOLUTIONS_MENU.featuredStory.href}
        onClick={onSelect}
        className="group/story block"
      >
        <div className="relative overflow-hidden rounded-xl theme-inverse bg-[var(--action-primary)] px-4 py-3.5 text-[var(--text-inverse)]">
          <div className="absolute inset-0 bg-[radial-gradient(circle_at_25%_20%,var(--grid-color),transparent_55%),radial-gradient(circle_at_85%_80%,var(--dot-color),transparent_60%)] transition-transform duration-500 group-hover/story:scale-105" />
          <div className="relative z-10 flex flex-col gap-3">
            <div className="flex items-center justify-between gap-2">
              <span className="rounded bg-[var(--action-pressed)] px-2 py-0.5 font-mono-ticker text-[9.5px] uppercase tracking-wider backdrop-blur-xs">
                {SOLUTIONS_MENU.featuredStory.company}
              </span>
              <span className="rounded-full bg-[var(--accent)] px-2.5 py-0.5 text-[10.5px] font-medium text-[var(--on-accent)]">
                {SOLUTIONS_MENU.featuredStory.metric}
              </span>
            </div>
            <div>
              <p className="text-[15px] font-medium leading-snug text-[var(--text-inverse)]">
                “Every act of kindness has a place to begin.”
              </p>
              <div className="mt-1 flex items-center gap-1 text-[12px] text-[var(--text-inverse)]/80">
                <span>{SOLUTIONS_MENU.featuredStory.title} — {SOLUTIONS_MENU.featuredStory.subtitle}</span>
                <ArrowRight className="size-3 shrink-0 -translate-x-0.5 opacity-0 transition-all duration-200 group-hover/story:translate-x-0.5 group-hover/story:opacity-100" />
              </div>
            </div>
          </div>
        </div>
      </SmartLink>

      <div className="mt-3 grid grid-cols-1 gap-2 border-t border-[var(--border-subtle)] pt-3 sm:grid-cols-2">
        {SOLUTIONS_MENU.secondaryStories.map((story) => (
          <SmartLink
            key={story.id}
            href={story.href}
            onClick={onSelect}
            className="group/sec flex items-center gap-2.5 rounded-lg p-1.5 transition-colors hover:bg-[var(--surface-soft)]"
          >
            <div className="flex h-9 w-12 shrink-0 items-center justify-center rounded-md border border-[var(--border-subtle)] theme-inverse bg-[var(--action-primary)] px-1 text-center">
              <span className="font-mono-ticker text-[8px] tracking-wider text-[var(--text-inverse)]">
                {story.tag.split(' ')[0]}
              </span>
            </div>
            <div className="min-w-0 flex-1">
              <div className="flex items-center gap-1">
                <span className="truncate text-[13px] font-medium text-[var(--text-primary)]">
                  {story.title}
                </span>
                <ArrowRight className="size-3 shrink-0 -translate-x-1 text-[var(--text-primary)] opacity-0 transition-all duration-200 group-hover/sec:translate-x-0.5 group-hover/sec:opacity-100" />
              </div>
              <p className="truncate text-[11.5px] text-[var(--text-muted)]">{story.subtitle}</p>
            </div>
          </SmartLink>
        ))}
      </div>
    </div>

    <div className="flex flex-col justify-between border-t border-[var(--border-subtle)] pt-4 lg:col-span-3 lg:border-t-0 lg:border-l lg:pl-6 lg:pt-0">
      <div>
        <p className="font-mono-ticker mb-2.5 text-[10px] font-medium uppercase tracking-[0.08em] text-[var(--text-muted)]">
          ABOUT GIVE-AID
        </p>
        <ul className="space-y-1.5">
          {SOLUTIONS_MENU.bySize.map((item) => (
            <li key={item.label}>
              <SmartLink
                href={item.href}
                onClick={onSelect}
                className="group/link inline-flex items-center gap-1.5 py-0.5 text-[13.5px] font-medium text-[var(--text-primary)] transition-colors hover:text-[var(--text-primary)]"
              >
                <span>{item.label}</span>
                <ArrowRight className="size-3.5 -translate-x-1 opacity-0 transition-all duration-200 group-hover/link:translate-x-0.5 group-hover/link:opacity-100" />
              </SmartLink>
            </li>
          ))}
        </ul>
      </div>

      <div className="mt-4 border-t border-[var(--border-subtle)] pt-3">
        <SmartLink
          href="/about"
          onClick={onSelect}
          className="nav-underline-link inline-flex items-center gap-1.5 text-[13px] font-medium text-[var(--text-primary)]"
        >
          <span>Read About Us</span>
          <ArrowRight className="size-3.5" />
        </SmartLink>
      </div>
    </div>

    <div className="border-t border-[var(--border-subtle)] pt-4 lg:col-span-3 lg:border-t-0 lg:border-l lg:pl-6 lg:pt-0">
      <p className="font-mono-ticker mb-2.5 text-[10px] font-medium uppercase tracking-[0.08em] text-[var(--text-muted)]">
        EXPLORE THE COMMUNITY
      </p>
      <ul className="space-y-1.5">
        {SOLUTIONS_MENU.byIndustry.map((ind, index) => (
          <li key={ind}>
            <SmartLink
              href={SOLUTIONS_MENU.discoverLinks[index]}
              onClick={onSelect}
              className="group/ind inline-flex items-center gap-1.5 py-0.5 text-[13.5px] font-medium text-[var(--text-primary)] transition-colors hover:text-[var(--text-primary)]"
            >
              <span>{ind}</span>
              <ArrowRight className="size-3.5 -translate-x-1 opacity-0 transition-all duration-200 group-hover/ind:translate-x-0.5 group-hover/ind:opacity-100" />
            </SmartLink>
          </li>
        ))}
      </ul>
    </div>
  </div>
);

/* 3. PARTNERS PANEL */
const PartnersMegaPanel: React.FC<{ onSelect: () => void }> = ({ onSelect }) => (
  <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
    <div className="flex flex-col justify-between lg:col-span-4">
      <div className="space-y-2">
        {PARTNERS_MENU.leftPrograms.map((item) => (
          <RichMenuItemRow key={item.id} item={item} onSelect={onSelect} />
        ))}
      </div>
      <div className="mt-4 border-t border-[var(--border-subtle)] pt-3">
        <SmartLink
          href="/partners"
          onClick={onSelect}
          className="nav-underline-link inline-flex items-center gap-1.5 text-[13px] font-medium text-[var(--text-primary)]"
        >
          <span>Meet Our Partners</span>
          <ArrowRight className="size-3.5" />
        </SmartLink>
      </div>
    </div>

    <div className="grid grid-cols-1 gap-6 border-t border-[var(--border-subtle)] pt-4 sm:grid-cols-2 lg:col-span-5 lg:border-t-0 lg:border-l lg:pl-6 lg:pt-0">
      {PARTNERS_MENU.middleColumns.map((col, idx) => (
        <div key={idx} className="space-y-4">
          {col.map((group) => (
            <div key={group.heading}>
              <p className="font-mono-ticker mb-2 text-[10px] font-medium uppercase tracking-[0.08em] text-[var(--text-muted)]">
                {group.heading}
              </p>
              <ul className="space-y-1.5">
                {group.links.map((lnk) => (
                  <li key={lnk.label}>
                    <SmartLink
                      href={lnk.href}
                      onClick={onSelect}
                      className="group/pl inline-flex items-center gap-1.5 text-[13.5px] font-medium text-[var(--text-primary)] hover:text-[var(--text-primary)]"
                    >
                      <span>{lnk.label}</span>
                      <ArrowRight className="size-3.5 -translate-x-1 opacity-0 transition-all duration-200 group-hover/pl:translate-x-0.5 group-hover/pl:opacity-100" />
                    </SmartLink>
                  </li>
                ))}
              </ul>
            </div>
          ))}
        </div>
      ))}
    </div>

    <div className="lg:col-span-3">
      <FeaturedColumnCard card={PARTNERS_MENU.featured} onSelect={onSelect} />
    </div>
  </div>
);

/* 4. RESOURCES PANEL */
const ResourcesMegaPanel: React.FC<{ onSelect: () => void }> = ({ onSelect }) => (
  <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
    <div className="lg:col-span-4">
      <p className="font-mono-ticker mb-2.5 text-[10px] font-medium uppercase tracking-[0.08em] text-[var(--text-muted)]">
        DISCOVER
      </p>
      <div className="space-y-1.5">
        {RESOURCES_MENU.discoverItems.map((item) => (
          <RichMenuItemRow key={item.id} item={item} onSelect={onSelect} />
        ))}
      </div>
    </div>

    <div className="grid grid-cols-1 gap-6 border-t border-[var(--border-subtle)] pt-4 sm:grid-cols-2 lg:col-span-5 lg:border-t-0 lg:border-l lg:pl-6 lg:pt-0">
      <div>
        <p className="font-mono-ticker mb-2.5 text-[10px] font-medium uppercase tracking-[0.08em] text-[var(--text-muted)]">
          CONNECT
        </p>
        <ul className="space-y-1.5">
          {RESOURCES_MENU.connectLinks.map((lnk) => (
            <li key={lnk.label}>
              <SmartLink
                href={lnk.href}
                onClick={onSelect}
                className="group/cl inline-flex items-center gap-1.5 text-[13.5px] font-medium text-[var(--text-primary)] hover:text-[var(--text-primary)]"
              >
                <span>{lnk.label}</span>
                <ArrowRight className="size-3.5 -translate-x-1 opacity-0 transition-all duration-200 group-hover/cl:translate-x-0.5 group-hover/cl:opacity-100" />
              </SmartLink>
            </li>
          ))}
        </ul>
      </div>

      <div>
        <p className="font-mono-ticker mb-2.5 text-[10px] font-medium uppercase tracking-[0.08em] text-[var(--text-muted)]">
          GET STARTED
        </p>
        <ul className="space-y-1.5">
          {RESOURCES_MENU.getStartedLinks.map((lnk) => (
            <li key={lnk.label}>
              <SmartLink
                href={lnk.href}
                onClick={onSelect}
                className="group/gl inline-flex items-center gap-1.5 text-[13.5px] font-medium text-[var(--text-primary)] hover:text-[var(--text-primary)]"
              >
                <span>{lnk.label}</span>
                <ArrowRight className="size-3.5 -translate-x-1 opacity-0 transition-all duration-200 group-hover/gl:translate-x-0.5 group-hover/gl:opacity-100" />
              </SmartLink>
            </li>
          ))}
        </ul>
      </div>
    </div>

    <div className="lg:col-span-3">
      <FeaturedColumnCard card={RESOURCES_MENU.featured} onSelect={onSelect} />
    </div>
  </div>
);

