import { fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { HealthStatus } from './HealthStatus'

const healthy = { status: 'ok', service: 'GIVE-AID API', timestampUtc: '2026-11-02T06:00:00Z' }
const jsonResponse = (body: unknown) => new Response(JSON.stringify(body), { headers: { 'Content-Type': 'application/json' } })

afterEach(() => { vi.unstubAllGlobals() })

describe('API health status', () => {
  it('shows loading, then the real API service response', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(jsonResponse(healthy)))
    render(<HealthStatus />)
    expect(screen.getByRole('heading', { name: "Checking the connection…" })).toBeInTheDocument()
    expect(await screen.findByText(/GIVE-AID API is online/)).toBeInTheDocument()
    expect(fetch).toHaveBeenCalledWith('http://localhost:5080/api/health', expect.objectContaining({ signal: expect.any(AbortSignal), credentials: 'omit' }))
  })

  it('shows a connection error and retries successfully', async () => {
    const fetchMock = vi.fn().mockRejectedValueOnce(new TypeError('Failed to fetch')).mockResolvedValueOnce(jsonResponse(healthy))
    vi.stubGlobal('fetch', fetchMock)
    render(<HealthStatus />)
    expect(await screen.findByRole('alert')).toHaveTextContent('Could not reach the API')
    fireEvent.click(screen.getByRole('button', { name: /Try Again/ }))
    expect(await screen.findByText(/GIVE-AID API is online/)).toBeInTheDocument()
    expect(fetchMock).toHaveBeenCalledTimes(2)
  })

  it('rejects a malformed health response', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(jsonResponse({ status: 'ok' })))
    render(<HealthStatus />)
    expect(await screen.findByRole('alert')).toHaveTextContent('unexpected format')
  })

  it('shows a Vietnamese error when a successful response contains invalid JSON', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response('{invalid JSON', {
      headers: { 'Content-Type': 'application/json' },
    })))
    render(<HealthStatus />)
    expect(await screen.findByRole('alert')).toHaveTextContent("The API response has an unexpected format.")
  })

  it('reports HTTP errors instead of displaying a healthy state', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 503 })))
    render(<HealthStatus />)
    expect(await screen.findByRole('alert')).toHaveTextContent('HTTP error 503')
  })

  it('cancels the request when the component unmounts', () => {
    const fetchMock = vi.fn().mockImplementation(() => new Promise(() => {}))
    vi.stubGlobal('fetch', fetchMock)
    const { unmount } = render(<HealthStatus />)
    const request = fetchMock.mock.calls[0][1] as RequestInit
    unmount()
    expect(request.signal?.aborted).toBe(true)
  })
})
