import { act, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { CampaignShare } from './CampaignShare'

function visit() { return render(<><CampaignShare title="A public campaign" slug="public-campaign" /><button>Other page action</button></>) }
function open() { const trigger = screen.getByRole('button', { name: 'Share' }); fireEvent.click(trigger); return trigger }
afterEach(() => { vi.useRealTimers(); vi.unstubAllGlobals(); vi.restoreAllMocks() })

describe('campaign sharing without the system share dialog', () => {
  it('opens Gmail through a direct new-tab link and keeps copying available if Gmail does not open', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined)
    vi.stubGlobal('navigator', { clipboard: { writeText } })
    visit(); open()
    const gmail = screen.getByRole('link', { name: 'Invite via Gmail' })
    expect(gmail).toHaveAttribute('target', '_blank')
    expect(gmail).toHaveAttribute('rel', 'noopener noreferrer')
    const params = new URL(gmail.getAttribute('href')!).searchParams
    expect(params.get('su')).toBe('Join me in supporting A public campaign')
    expect(params.get('body')).toContain('\n' + window.location.origin + '/programmes/public-campaign')
    expect(params.has('to')).toBe(false)
    gmail.addEventListener('click', event => event.preventDefault(), { once: true })
    fireEvent.click(gmail) // Simulate navigation being prevented; the panel remains usable.
    expect(screen.getByText('Choose a recipient and select Send in Gmail.')).toBeInTheDocument()
    expect(screen.queryByText(/Sent/)).not.toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Copy Link' }))
    expect(await screen.findByText('Link copied')).toBeInTheDocument()
    expect(writeText).toHaveBeenCalledWith(window.location.origin + '/programmes/public-campaign')
  })
  it('never opens the native share picker and offers an explicit close button', () => {
    const nativeShare = vi.fn()
    vi.stubGlobal('navigator', { share: nativeShare })
    visit(); const trigger = open()
    expect(nativeShare).not.toHaveBeenCalled()
    expect(screen.getByRole('region', { name: 'Share Campaign' })).toBeInTheDocument()
    expect(screen.getByLabelText('Public Link')).toHaveValue(window.location.origin + '/programmes/public-campaign')
    expect(trigger).toHaveAttribute('aria-expanded', 'true')
    fireEvent.click(screen.getByRole('button', { name: 'Close Sharing' }))
    expect(screen.queryByRole('region', { name: 'Share Campaign' })).not.toBeInTheDocument()
    expect(trigger).toHaveAttribute('aria-expanded', 'false'); expect(trigger).toHaveFocus()
  })

  it('closes on Escape, the trigger and outside interaction without blocking the page', () => {
    visit(); const trigger = open()
    fireEvent.keyDown(screen.getByLabelText('Public Link'), { key: 'Escape' })
    expect(trigger).toHaveFocus(); expect(trigger).toHaveAttribute('aria-expanded', 'false')
    open(); fireEvent.click(trigger); expect(trigger).toHaveAttribute('aria-expanded', 'false')
    open(); const other = screen.getByRole('button', { name: 'Other page action' })
    fireEvent.pointerDown(other); fireEvent.click(other)
    expect(other).toBeEnabled(); expect(trigger).toHaveAttribute('aria-expanded', 'false')
  })

  it('reports a copied link only after the clipboard confirms the write', async () => {
    let finish!: () => void
    const writeText = vi.fn(() => new Promise<void>(resolve => { finish = resolve }))
    vi.stubGlobal('navigator', { clipboard: { writeText } })
    visit(); open(); fireEvent.click(screen.getByRole('button', { name: 'Copy Link' }))
    expect(screen.queryByText('Link copied')).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Copying…' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Close Sharing' })).toBeEnabled()
    await act(async () => { finish() })
    expect(screen.getByText('Link copied')).toBeInTheDocument()
    expect(writeText).toHaveBeenCalledWith(window.location.origin + '/programmes/public-campaign')
  })

  it.each(['unavailable', 'denied'])('keeps manual copying available when the clipboard is %s', async mode => {
    vi.stubGlobal('navigator', mode === 'unavailable' ? {} : { clipboard: { writeText: vi.fn().mockRejectedValue(new Error('Denied')) } })
    visit(); open(); fireEvent.click(screen.getByRole('button', { name: 'Copy Link' }))
    expect(await screen.findByText('Could not copy automatically. Select and copy the link below.')).toBeInTheDocument()
    expect(screen.getByLabelText('Public Link')).toHaveFocus()
    expect(screen.getByRole('button', { name: 'Close Sharing' })).toBeEnabled()
    expect(screen.queryByText('Link copied')).not.toBeInTheDocument()
  })

  it('recovers from a clipboard request that never resolves', async () => {
    vi.useFakeTimers()
    vi.stubGlobal('navigator', { clipboard: { writeText: vi.fn(() => new Promise<void>(() => {})) } })
    visit(); open(); fireEvent.click(screen.getByRole('button', { name: 'Copy Link' }))
    expect(screen.getByRole('button', { name: 'Close Sharing' })).toBeEnabled()
    await act(async () => { await vi.advanceTimersByTimeAsync(2500) })
    expect(screen.getByText('Could not copy automatically. Select and copy the link below.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Copy Link' })).toBeEnabled()
    fireEvent.click(screen.getByRole('button', { name: 'Close Sharing' }))
    expect(screen.queryByRole('region', { name: 'Share Campaign' })).not.toBeInTheDocument()
  })

  it('can close during a pending copy and ignores its late result', async () => {
    let finish!: () => void
    vi.stubGlobal('navigator', { clipboard: { writeText: vi.fn(() => new Promise<void>(resolve => { finish = resolve })) } })
    visit(); const trigger = open(); fireEvent.click(screen.getByRole('button', { name: 'Copy Link' }))
    fireEvent.click(screen.getByRole('button', { name: 'Close Sharing' }))
    await act(async () => { finish() })
    expect(trigger).toHaveFocus(); expect(screen.queryByRole('region', { name: 'Share Campaign' })).not.toBeInTheDocument()
    open(); expect(screen.queryByText('Link copied')).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Copy Link' })).toBeEnabled()
  })
})
