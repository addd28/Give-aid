import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { Link, MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, describe, expect, it } from 'vitest'
import { SeoProvider } from './SeoProvider'
import { PageMetadata } from './PageMetadata'
import { canonicalPath } from './metadata'
import { campaignTiming } from '../shared/website'
import type { Programme } from '../shared/website'

afterEach(() => { document.head.querySelectorAll('meta[name="giveaid-indexing"], meta[property^="og:"], meta[name="robots"], link[rel="canonical"]').forEach(node => node.remove()) })
describe('route metadata and fundraising dates', () => {
  it('updates title and share image per route, drops old images and never includes a capability in the canonical', async () => {
    const mode = document.createElement('meta'); mode.name = 'giveaid-indexing'; mode.content = 'allowed'; document.head.appendChild(mode)
    render(<MemoryRouter initialEntries={['/programmes/alpha']}><SeoProvider><Link to="/donations/123?access=private-value#secret">Open Private</Link><Routes><Route path="/programmes/alpha" element={<PageMetadata title="Alpha & Community" description="Published story" image="https://images.example/alpha.jpg" />} /><Route path="*" element={<p>Private page</p>} /></Routes></SeoProvider></MemoryRouter>)
    await waitFor(() => expect(document.title).toBe('Alpha & Community | Give-AID'))
    expect(document.querySelector('meta[property="og:image"]')).toHaveAttribute('content', 'https://images.example/alpha.jpg')
    expect(document.querySelector('meta[name="robots"]')).toHaveAttribute('content', 'index,follow')
    fireEvent.click(screen.getByRole('link', { name: 'Open Private' }))
    await waitFor(() => expect(document.querySelector('meta[name="robots"]')).toHaveAttribute('content', 'noindex,follow'))
    expect(document.querySelector('meta[property="og:image"]')).toBeNull()
    expect(document.querySelector('link[rel="canonical"]')?.getAttribute('href')).not.toMatch(/access|secret|private-value/)
  })
  it('keeps pagination self-canonical and strips search/sort parameters', () => {
    expect(canonicalPath('/programmes', '?page=2&search=education&sort=newest')).toBe('/programmes?page=2')
    expect(canonicalPath('/programmes/alpha', '?token=private')).toBe('/programmes/alpha')
  })
  it('shows when fundraising opens rather than days left before opening', () => {
    const row = { acceptsDonations: true, donationOpensAtUtc: '2030-01-02T00:00:00Z', donationClosesAtUtc: '2030-02-01T00:00:00Z' } as Programme
    expect(campaignTiming(row, Date.parse('2030-01-01T00:00:00Z'))).toContain('Opens on')
    expect(campaignTiming(row, Date.parse('2030-03-01T00:00:00Z'))).toBe('Fundraising closed')
  })
})
