import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it } from 'vitest'
import type { Programme } from '../shared/website'
import { CampaignProgress } from './CampaignProgress'

const campaign: Programme = {
  id: 9, ngoId: 5, ngoName: 'Demo NGO', causeId: 1, causeName: 'Children', title: 'Meals for Children', slug: 'demo-meals',
  description: 'Demonstration campaign', coverImageUrl: null, location: null,
  startsAtUtc: '2020-01-01T00:00:00Z', endsAtUtc: '2099-01-01T00:00:00Z', status: 'Ongoing', acceptsDonations: true,
  donationOpensAtUtc: '2020-01-01T00:00:00Z', donationClosesAtUtc: '2099-01-01T00:00:00Z', targetAmount: '40000000.00',
  currency: 'VND', raisedAmount: '1850000.00', donorCount: 2, successfulDonationCount: 4, rowVersion: 'AAAAAAAAAAE=',
}

describe('campaign progress image recovery', () => {
  it.each([false, true])('recovers from failed icons while keeping progress read-only (compact=%s)', compact => {
    const { container } = render(<MemoryRouter initialEntries={['/donations/48']}><CampaignProgress row={campaign} compact={compact} /></MemoryRouter>)
    const icon = container.querySelector('.fundraising-progress-icon')!
    const gif = container.querySelector('img')!
    expect(gif).toHaveAttribute('src', '/images/icons/hand-heart-giveaid-v2-80.gif')
    expect(container.querySelector('source')).toHaveAttribute('media', '(prefers-reduced-motion: reduce)')
    fireEvent.error(gif)
    const png = container.querySelector('img')!
    expect(png).toHaveAttribute('src', '/images/icons/hand-heart-giveaid-v2.png')
    expect(container.querySelector('source')).toBeNull()
    expect(screen.queryByRole('link')).not.toBeInTheDocument()
    fireEvent.error(png)
    expect(container.querySelector('img')).toBeNull()
    expect(icon.querySelector('svg')).toHaveAttribute('aria-hidden', 'true')
    expect(screen.queryByRole('link')).not.toBeInTheDocument()
    expect(screen.getByRole('progressbar')).toHaveAttribute('value', '4.625')
  })
  it('keeps closed campaigns non-interactive when images fail', () => {
    const { container } = render(<MemoryRouter><CampaignProgress row={{ ...campaign, acceptsDonations: false }} /></MemoryRouter>)
    fireEvent.error(container.querySelector('img')!)
    fireEvent.error(container.querySelector('img')!)
    expect(screen.queryByRole('link')).not.toBeInTheDocument()
    expect(container.querySelector('.fundraising-progress-icon > svg')).toBeInTheDocument()
  })
})
