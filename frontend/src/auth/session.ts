import { useSyncExternalStore } from 'react'
import type { AuthSession, UserProfile } from '../shared/accounts'
import { clearDonationDraft } from '../donations/donationDraft'
import { clearSandboxDrafts } from '../donations/sandboxDraft'

const STORAGE_KEY = 'giveaid-auth-session'

function readStoredSession(): AuthSession | null {
  try {
    if (typeof sessionStorage === 'undefined') return null
    const raw = sessionStorage.getItem(STORAGE_KEY)
    if (!raw) return null
    const parsed = JSON.parse(raw) as AuthSession | null
    if (
      !parsed ||
      typeof parsed.accessToken !== 'string' ||
      !parsed.accessToken ||
      typeof parsed.expiresAtUtc !== 'string' ||
      !parsed.user ||
      typeof parsed.user.id !== 'number'
    ) {
      sessionStorage.removeItem(STORAGE_KEY)
      return null
    }
    const expiresAt = Date.parse(parsed.expiresAtUtc)
    if (!Number.isFinite(expiresAt) || expiresAt <= Date.now()) {
      sessionStorage.removeItem(STORAGE_KEY)
      return null
    }
    return parsed
  } catch {
    return null
  }
}

function writeStoredSession(value: AuthSession | null) {
  try {
    if (typeof sessionStorage === 'undefined') return
    if (value) sessionStorage.setItem(STORAGE_KEY, JSON.stringify(value))
    else sessionStorage.removeItem(STORAGE_KEY)
  } catch {
    // Ignore storage quota / privacy mode errors and keep in-memory session.
  }
}

// Keep auth session across page reloads within the current browser tab.
let session: AuthSession | null = readStoredSession()
const listeners = new Set<() => void>()

export function getSession() {
  if (session) {
    const expiresAt = Date.parse(session.expiresAtUtc)
    if (Number.isFinite(expiresAt) && expiresAt <= Date.now()) {
      session = null
      writeStoredSession(null)
    }
  }
  return session
}

export function setSession(value: AuthSession | null) {
  clearDonationDraft()
  clearSandboxDrafts()
  session = value
  writeStoredSession(value)
  listeners.forEach(listener => listener())
}

export function updateSessionUser(user: UserProfile) {
  if (session) setSession({ ...session, user })
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => { listeners.delete(listener) }
}

export function useSession() {
  return useSyncExternalStore(subscribe, getSession, () => null)
}
