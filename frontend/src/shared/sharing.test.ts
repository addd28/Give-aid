import { afterEach, describe, expect, it, vi } from 'vitest'
import { gmailComposeUrl, publicShareUrl } from './sharing'

afterEach(() => vi.unstubAllEnvs())

describe('public campaign and Gmail URLs', () => {
  it.each([
    { title: 'Tiếp bước đến trường — “Ước mơ” & sách + vở? #1', slug: 'tiep-buoc-den-truong' },
    { title: 'Giúp đỡ người già: 100% yêu thương / sẻ chia', slug: 'giup-do-nguoi-gia' },
  ])('keeps Vietnamese, punctuation and line breaks intact for $slug with no recipients', target => {
    vi.stubEnv('VITE_PUBLIC_SITE_URL', 'https://giveaid.example')
    const link = publicShareUrl(target.slug)
    const compose = new URL(gmailComposeUrl(target, link))
    expect(compose.origin).toBe('https://mail.google.com')
    expect(compose.pathname).toBe('/mail/')
    expect(compose.searchParams.get('su')).toBe(`Join me in supporting ${target.title}`)
    expect(compose.searchParams.get('body')).toBe(`Hi,\n\nI would like to share “${target.title}” on Give-AID with you. Read about the campaign and ways to get involved here:\nhttps://giveaid.example/programmes/${target.slug}\n\nPlease review the campaign details before deciding to take part.`)
    for (const field of ['to', 'cc', 'bcc']) expect(compose.searchParams.has(field)).toBe(false)
    expect(new URL(link).search).toBe(''); expect(new URL(link).hash).toBe('')
  })
  it('uses only the configured frontend origin and the public route', () => {
    vi.stubEnv('VITE_PUBLIC_SITE_URL', 'https://giveaid.example/account?token=private#access')
    expect(publicShareUrl('education & children')).toBe('https://giveaid.example/programmes/education%20%26%20children')
    expect(publicShareUrl()).toBe('https://giveaid.example/')
  })
  it.each(['', 'invalid-url', 'javascript:alert(1)', 'https://user:secret@example.invalid'])('falls back to the current origin for unusable configuration: %s', configured => {
    vi.stubEnv('VITE_PUBLIC_SITE_URL', configured)
    expect(publicShareUrl('current')).toBe(window.location.origin + '/programmes/current')
  })
  it('shares the homepage with a general invitation and no campaign or recipient', () => {
    vi.stubEnv('VITE_PUBLIC_SITE_URL', 'https://giveaid.example')
    const params = new URL(gmailComposeUrl({ title: 'Give-AID' }, publicShareUrl())).searchParams
    expect(params.get('su')).toBe('Discover Give-AID with me')
    expect(params.get('body')).toContain('\nhttps://giveaid.example/')
    expect(params.get('body')).not.toContain('/programmes/')
    expect(params.has('to')).toBe(false)
  })
})
