export type ShareTarget = { title: string; slug?: string }

export function publicShareUrl(slug?: string): string {
  let origin = window.location.origin
  const configured = import.meta.env.VITE_PUBLIC_SITE_URL?.trim()
  if (configured) {
    try {
      const website = new URL(configured)
      if (['http:', 'https:'].includes(website.protocol) && !website.username && !website.password) origin = website.origin
    } catch { /* Keep the current frontend usable if deployment configuration is invalid. */ }
  }
  // Construct a fresh public route; never carry the current query, hash or account data.
  return new URL(slug === undefined ? '/' : `/programmes/${encodeURIComponent(slug)}`, origin).href
}

export function gmailComposeUrl(target: ShareTarget, publicUrl: string): string {
  const campaign = target.slug !== undefined
  const subject = campaign ? `Join me in supporting ${target.title}` : 'Discover Give-AID with me'
  const body = campaign
    ? `Hi,\n\nI would like to share “${target.title}” on Give-AID with you. Read about the campaign and ways to get involved here:\n${publicUrl}\n\nPlease review the campaign details before deciding to take part.`
    : `Hi,\n\nI would like to introduce you to Give-AID. Explore charity campaigns and ways to get involved in your community here:\n${publicUrl}`
  const compose = new URL('https://mail.google.com/mail/')
  compose.search = new URLSearchParams({ view: 'cm', fs: '1', su: subject, body }).toString()
  return compose.href // Recipient intentionally omitted; the user chooses and sends in Gmail.
}
