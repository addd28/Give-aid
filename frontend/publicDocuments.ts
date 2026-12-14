import fs from 'node:fs/promises'
import path from 'node:path'
import type { IncomingMessage, ServerResponse } from 'node:http'
import type { Plugin } from 'vite'

type Document = { statusCode: number; title: string; description: string; canonicalUrl: string; imageUrl?: string; indexable: boolean; allowIndexing: boolean; html: string }
const escape = (value: string) => value.replaceAll('&', '&amp;').replaceAll('"', '&quot;').replaceAll('<', '&lt;').replaceAll('>', '&gt;')
function inject(template: string, doc: Document) {
  const clean = template.replace(/<title>.*?<\/title>|<meta\s+[^>]*(?:name=["'](?:description|robots|giveaid-indexing)["']|property=["']og:[^"']+["'])[^>]*>|<link\s+[^>]*rel=["']canonical["'][^>]*>/gis, '')
  const head = `<title>${escape(doc.title)}</title><meta name="description" content="${escape(doc.description)}"><meta name="robots" content="${doc.indexable ? 'index,follow' : 'noindex,follow'}"><meta name="giveaid-indexing" content="${doc.allowIndexing ? 'allowed' : 'denied'}"><link rel="canonical" href="${escape(doc.canonicalUrl)}"><meta property="og:title" content="${escape(doc.title)}"><meta property="og:description" content="${escape(doc.description)}"><meta property="og:type" content="website"><meta property="og:url" content="${escape(doc.canonicalUrl)}">${doc.imageUrl ? `<meta property="og:image" content="${escape(doc.imageUrl)}">` : ''}`
  return clean.replace('</head>', head + '</head>').replace('<div id="root"></div>', '<div id="root">' + doc.html + '</div>')
}
export function publicDocuments(apiOrigin: string): Plugin {
  let root = ''
  function middleware(templatePath: string, transform?: (url: string, html: string) => Promise<string>) {
    return async (req: IncomingMessage, res: ServerResponse, next: () => void) => {
      const requested = req.url || '/', url = new URL(requested, 'http://localhost')
      const robot = ['/robots.txt', '/sitemap.xml'].includes(url.pathname)
      if (!['GET', 'HEAD'].includes(req.method || '') || !robot && (url.pathname.includes('.') || url.pathname.startsWith('/@') || /^\/(?:api|src|node_modules|assets)(\/|$)/.test(url.pathname))) { next(); return }
      try {
        if (robot) {
          const response = await fetch(apiOrigin + requested, { signal: AbortSignal.timeout(10000) })
          res.statusCode = response.status; res.setHeader('Content-Type', response.headers.get('content-type') || 'text/plain'); res.setHeader('Cache-Control', 'no-store')
          res.end(req.method === 'HEAD' ? undefined : Buffer.from(await response.arrayBuffer())); return
        }
        const response = await fetch(apiOrigin + '/api/site-document?path=' + encodeURIComponent(requested), { signal: AbortSignal.timeout(10000) })
        if (!response.ok) throw new Error('Public document unavailable')
        const doc = await response.json() as Document
        const template = await fs.readFile(templatePath, 'utf8')
        let html = inject(template, doc)
        if (transform) html = await transform(requested, html)
        res.statusCode = doc.statusCode; res.setHeader('Content-Type', 'text/html; charset=utf-8'); res.setHeader('Cache-Control', 'no-store')
        if (!doc.indexable) res.setHeader('X-Robots-Tag', 'noindex, follow')
        res.end(req.method === 'HEAD' ? undefined : html)
      } catch {
        // No fake campaign content if the API is offline. The React shell still
        // provides its normal retry states once loaded.
        let html = await fs.readFile(templatePath, 'utf8')
        html = inject(html, { statusCode: 503, title: 'Give-AID temporarily unavailable', description: 'Please try again shortly.', canonicalUrl: url.origin + url.pathname, indexable: false, allowIndexing: false, html: '<main><h1>Temporarily unavailable</h1><p>Please try again shortly.</p></main>' })
        if (transform) html = await transform(requested, html)
        res.statusCode = 503; res.setHeader('Content-Type', 'text/html; charset=utf-8'); res.setHeader('X-Robots-Tag', 'noindex'); res.end(req.method === 'HEAD' ? undefined : html)
      }
    }
  }
  return {
    name: 'giveaid-public-documents',
    configResolved(config) { root = config.root },
    configureServer(server) { server.middlewares.use(middleware(path.join(root, 'index.html'), (url, html) => server.transformIndexHtml(url, html))) },
    configurePreviewServer(server) { server.middlewares.use(middleware(path.join(root, server.config.build.outDir, 'index.html'))) },
  }
}
