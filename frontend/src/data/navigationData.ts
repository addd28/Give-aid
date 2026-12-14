export type NavMenuKey = 'products' | 'solutions' | 'partners' | 'resources';
export interface NavRichItem {
  id: string; title: string; subtitle: string; href: string;
  badgeType: 'campaign' | 'donate' | 'directory' | 'events' | 'updates' | 'reports' | 'community';
}
export interface NavCategoryGroup { heading: string; items: NavRichItem[] }
export interface FeaturedMenuCard {
  eyebrow: string; brandTitle: string; brandSub: string; title: string;
  description: string; href: string; accentGradient: string;
}
export const NAV_ORDER: NavMenuKey[] = ['products', 'solutions', 'partners', 'resources'];
export const FEATURED_CAMPAIGN_CARD: FeaturedMenuCard = {
  eyebrow: 'Every contribution matters', brandTitle: 'Give-AID', brandSub: 'Together for our communities',
  title: 'Find a campaign to support', description: 'Meet the NGO, review the goal and follow published updates.',
  href: '/programmes', accentGradient: 'from-[var(--surface-card)] via-[var(--surface-soft)] to-[var(--surface-pressed)]',
};
export const PRODUCTS_MENU: { columns: NavCategoryGroup[][]; featured: FeaturedMenuCard } = {
  columns: [
    [{ heading: 'SUPPORT A CAUSE', items: [
      { id: 'campaigns', title: 'Charity Campaigns', subtitle: 'Explore goals and fundraising progress', href: '/donate', badgeType: 'campaign' },
      { id: 'donate', title: 'Donate Now', subtitle: 'Guest giving is welcome', href: '/donate/new', badgeType: 'donate' },
    ] }],
    [{ heading: 'DISCOVER', items: [
      { id: 'ngos', title: 'NGO Directory', subtitle: 'Meet the organizations behind each campaign', href: '/ngos', badgeType: 'directory' },
      { id: 'causes', title: 'Causes', subtitle: 'Find the causes you care about', href: '/causes', badgeType: 'community' },
    ] }],
    [{ heading: 'YOUR INVOLVEMENT', items: [
      { id: 'events', title: 'Events', subtitle: 'Upcoming campaign activities', href: '/events', badgeType: 'events' },
      { id: 'history', title: 'My Donation History', subtitle: 'View donations made with your account', href: '/user/donations', badgeType: 'reports' },
    ] }],
  ], featured: FEATURED_CAMPAIGN_CARD,
};
export const SOLUTIONS_MENU = {
  featuredStory: { company: 'OUR MISSION', title: 'Connecting people who care', subtitle: 'Discover the purpose behind Give-AID.', metric: 'Give-AID', href: '/about/our-mission' },
  secondaryStories: [
    { id: 'work', title: 'What we do', subtitle: 'Campaigns, community and shared progress', tag: 'MISSION', href: '/about/what-we-do' },
    { id: 'team', title: 'Our team', subtitle: 'Meet the people behind the platform', tag: 'PEOPLE', href: '/about/our-team' },
  ],
  bySize: [{ label: 'About Us', href: '/about' }, { label: 'Our Achievements', href: '/about/our-achievements' }, { label: 'Our Supporters', href: '/about/our-supporters' }, { label: 'Volunteer Opportunities', href: '/volunteers' }],
  byIndustry: ['Charity Campaigns', 'NGO Directory', 'Events', 'Activity Gallery'],
  discoverLinks: ['/programmes', '/ngos', '/events', '/gallery'],
};
export const PARTNERS_MENU = {
  leftPrograms: [
    { id: 'partners', title: 'Our Partners', subtitle: 'Organizations supporting Give-AID', href: '/partners', badgeType: 'community' as const },
    { id: 'ngos', title: 'NGO Directory', subtitle: 'Explore charitable organizations and their work', href: '/ngos', badgeType: 'directory' as const },
  ],
  middleColumns: [
    [{ heading: 'WORKING TOGETHER', links: [{ label: 'Our Supporters', href: '/about/our-supporters' }, { label: 'Contact Us', href: '/contact' }] }],
    [{ heading: 'TAKE PART', links: [{ label: 'Explore Campaigns', href: '/programmes' }, { label: 'Join an Activity', href: '/events' }] }],
  ], featured: FEATURED_CAMPAIGN_CARD,
};
export const RESOURCES_MENU = {
  discoverItems: [
    { id: 'help', title: 'Help Center', subtitle: 'Find guidance on giving and participating', href: '/help', badgeType: 'reports' as const },
    { id: 'gallery', title: 'Activity Gallery', subtitle: 'Published photos from campaigns', href: '/gallery', badgeType: 'updates' as const },
    { id: 'contact', title: 'Contact Us', subtitle: 'Get in touch with Give-AID', href: '/contact', badgeType: 'community' as const },
  ],
  connectLinks: [{ label: 'Ask a Question', href: '/user/queries' }, { label: 'Invite a Friend', href: '/user/invitations' }, { label: 'Events', href: '/events' }],
  getStartedLinks: [{ label: 'Donate Now', href: '/donate/new' }, { label: 'Create an Account', href: '/register' }, { label: 'Login', href: '/login' }],
  featured: FEATURED_CAMPAIGN_CARD,
};
