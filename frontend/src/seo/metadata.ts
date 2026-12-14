import { createContext } from 'react'

export type Metadata = { title: string; description?: string; image?: string | null; noindex?: boolean }
export const MetadataContext = createContext<(path: string, metadata: Metadata) => void>(() => {})
export function canonicalPath(pathname: string, search: string) {
  const params = new URLSearchParams(search), value = Number(params.get('page'))
  return pathname + (['/programmes', '/donate', '/events'].includes(pathname) && Number.isInteger(value) && value > 1 ? `?page=${value}` : '')
}
export function staticMetadata(path: string): Metadata {
  const titles: Record<string, string> = { '/': 'Make a difference with every donation.', '/programmes': 'Find a campaign to support', '/donate': 'Make a difference today', '/events': 'Be part of the next activity', '/about': 'About Us', '/help': 'Help Center', '/contact': 'Contact Us', '/partners': 'Our Partners', '/ngos': 'NGO Directory', '/causes': 'Explore Causes', '/gallery': 'Photos and Stories', '/privacy': 'Privacy Policy', '/terms': 'Terms and Conditions', '/login': 'Sign In', '/register': 'Register' }
  const privatePage = /^\/(?:admin|user|donations)(?:\/|$)/.test(path) || ['/login', '/register', '/donate/new'].includes(path)
  return { title: path.startsWith('/admin') ? "Administration" : titles[path] || (privatePage ? 'Your Account' : 'Give-AID'), description: 'Explore charitable organizations, community campaigns and published progress on Give-AID.', noindex: privatePage }
}
