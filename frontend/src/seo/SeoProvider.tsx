import { useEffect, useState } from 'react'
import type { ReactNode } from 'react'
import { useLocation } from 'react-router-dom'
import { canonicalPath, MetadataContext, staticMetadata } from './metadata'
import type { Metadata } from './metadata'

export function SeoProvider({ children }: { children: ReactNode }) {
  const location = useLocation(), key = location.pathname + location.search
  const [page, setPage] = useState<{ path: string; metadata: Metadata } | null>(null)
  const [publish] = useState(() => (path: string, metadata: Metadata) => setPage({ path, metadata }))
  const metadata = page?.path === key ? page.metadata : staticMetadata(location.pathname)
  const { title, description = '', image, noindex } = metadata
  useEffect(() => {
    const serverOrigin = document.querySelector<HTMLLinkElement>('link[rel="canonical"]')?.href
    let origin = window.location.origin
    try {
      const configured = new URL(import.meta.env.VITE_PUBLIC_SITE_URL?.trim() || serverOrigin || origin)
      if (['http:', 'https:'].includes(configured.protocol) && !configured.username && !configured.password) origin = configured.origin
    } catch { /* Keep a valid local canonical if deployment configuration is incomplete. */ }
    const canonical = origin + canonicalPath(location.pathname, location.search)
    const filtered = ['search', 'status', 'sort', 'ngoId', 'causeId'].some(name => new URLSearchParams(location.search).has(name))
    const allowed = document.querySelector('meta[name="giveaid-indexing"]')?.getAttribute('content') === 'allowed'
    const privatePage = staticMetadata(location.pathname).noindex
    document.title = title.endsWith('Give-AID') ? title : title + ' | Give-AID'
    function meta(attribute: 'name' | 'property', name: string, value: string) {
      const nodes = Array.from(document.head.querySelectorAll<HTMLMetaElement>(`meta[${attribute}="${name}"]`))
      const node = nodes.shift() || document.createElement('meta'); nodes.forEach(duplicate => duplicate.remove())
      node.setAttribute(attribute, name); node.content = value
      if (!node.parentNode) document.head.appendChild(node)
    }
    meta('name', 'description', description)
    meta('name', 'robots', !allowed || noindex || privatePage || filtered ? 'noindex,follow' : 'index,follow')
    let link = document.querySelector<HTMLLinkElement>('link[rel="canonical"]')
    if (!link) { link = document.createElement('link'); link.rel = 'canonical'; document.head.appendChild(link) }
    link.href = canonical
    meta('property', 'og:title', document.title); meta('property', 'og:description', description); meta('property', 'og:type', 'website'); meta('property', 'og:url', canonical)
    document.querySelectorAll('meta[property="og:image"]').forEach(node => node.remove())
    if (image) {
      try { const url = new URL(image, origin); if (['http:', 'https:'].includes(url.protocol) && !url.username && !url.password) meta('property', 'og:image', url.href) } catch { /* Omit unusable images. */ }
    }
    document.documentElement.lang = 'en-US'
  }, [title, description, image, noindex, location.pathname, location.search])
  return <MetadataContext.Provider value={publish}>{children}</MetadataContext.Provider>
}
