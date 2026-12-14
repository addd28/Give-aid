import { apiBaseUrl } from './client'
import { getSession, setSession } from '../auth/session'
import { guestAccess } from '../donations/guestAccess'

export class ApiError extends Error {
  constructor(public status: number, message: string, public fields: Record<string, string[]> = {}) { super(message) }
}

export async function request<T>(path: string, options: RequestInit = {}, responseType: 'json' | 'blob' = 'json'): Promise<T> {
  const controller = new AbortController()
  const abort = () => controller.abort()
  options.signal?.addEventListener('abort', abort, { once: true })
  if (options.signal?.aborted) controller.abort()
  // Capture verifies the order through additional PayPal calls before returning.
  const paypalAction = /^\/api\/paypal\/donations\/[0-9]+\/(?:order|capture)$/.test(path)
  const timeout = setTimeout(() => controller.abort(), paypalAction ? 45000 : 10000)
  const token = getSession()?.accessToken
  const headers = new Headers(options.headers)
  headers.set('Accept-Language', 'en-US')
  const guestDonation = /^\/api\/(?:guest-donations|paypal\/donations)\/([0-9]+)(?:\/|$)/.exec(path)
  if (guestDonation) headers.set('X-Donation-Access', guestAccess(guestDonation[1]))
  if (!headers.has('Accept')) headers.set('Accept', responseType === 'blob' ? 'image/png,image/jpeg' : 'application/json')
  if (options.body && !(options.body instanceof FormData)) headers.set('Content-Type', 'application/json')
  if (token) headers.set('Authorization', `Bearer ${token}`)
  try {
    const response = await fetch(`${apiBaseUrl}${path}`, { ...options, headers, signal: controller.signal, credentials: 'omit', cache: 'no-store' })
    if (!response.ok) {
      if (response.status === 401 && token && getSession()?.accessToken === token) setSession(null)
      const problem = await response.json().catch(() => null) as { title?: string; errors?: Record<string, string[]> } | null
      const validation = problem?.errors ? Object.values(problem.errors).flat().join(' ') : ''
      const fallback = response.status === 401 ? 'Your session is invalid. Please sign in again.'
        : response.status === 403 ? 'You do not have permission to perform this action.'
          : response.status === 429 ? 'Too many requests. Please wait a minute.' : 'We could not complete your request.'
      throw new ApiError(response.status, validation || (response.status === 401 || response.status === 403 ? fallback : problem?.title) || fallback, problem?.errors)
    }
    if (response.status === 204) return undefined as T
    if (responseType === 'blob') return await response.blob() as T
    return await response.json() as T
  } catch (error) {
    if (error instanceof ApiError || options.signal?.aborted) throw error
    throw new Error('Could not connect to the server. Please try again.')
  } finally {
    clearTimeout(timeout); options.signal?.removeEventListener('abort', abort)
  }
}
