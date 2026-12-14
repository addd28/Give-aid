import type { HealthResponse } from '../shared/types'

export const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL || (import.meta.env.DEV ? 'http://localhost:5080' : window.location.origin)).replace(/\/+$/, '')

export function publicImageUrl(value?: string | null): string | undefined {
  return value?.startsWith('/api/media/') ? apiBaseUrl + value : value || undefined
}

function isHealthResponse(value: unknown): value is HealthResponse {
  if (typeof value !== 'object' || value === null) return false
  const health = value as Partial<HealthResponse>
  return health.status === 'ok' && typeof health.service === 'string' && health.service.length > 0
    && typeof health.timestampUtc === 'string' && /(?:Z|\+00:00)$/.test(health.timestampUtc)
    && Number.isFinite(Date.parse(health.timestampUtc))
}

export async function getHealth(signal?: AbortSignal): Promise<HealthResponse> {
  const baseUrl = new URL(apiBaseUrl)
  if (!['http:', 'https:'].includes(baseUrl.protocol)) throw new Error("The API address is invalid.")

  const controller = new AbortController()
  const abort = () => controller.abort()
  signal?.addEventListener('abort', abort, { once: true })
  if (signal?.aborted) controller.abort()
  let timedOut = false
  const timeout = setTimeout(() => { timedOut = true; controller.abort() }, 8000)

  try {
    const response = await fetch(`${apiBaseUrl}/api/health`, {
      headers: { Accept: 'application/json' },
      signal: controller.signal,
      credentials: 'omit',
    })
    if (!response.ok) throw new Error(`The API returned HTTP error ${response.status}.`)
    let data: unknown
    try {
      data = await response.json()
    } catch (error) {
      if (error instanceof SyntaxError) throw new Error("The API response has an unexpected format.")
      throw error
    }
    if (!isHealthResponse(data)) throw new Error("The API response has an unexpected format.")
    return data
  } catch (error) {
    if (timedOut) throw new Error("The API did not respond within 8 seconds. Try again.")
    throw error
  } finally {
    clearTimeout(timeout)
    signal?.removeEventListener('abort', abort)
  }
}
