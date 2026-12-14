// Per-tab capabilities survive a lost response/reload. Never put them in query
// strings, localStorage, analytics or a request for a different donation.
type Checkout = { checkoutToken: string; expiresAtUtc: string }
let checkoutPending: Promise<Checkout> | null = null
export async function guestCheckout(issue: () => Promise<Checkout>): Promise<string> {
  const saved = sessionStorage.getItem('giveaid-guest-checkout')
  if (saved) {
    try { const scope = JSON.parse(saved) as Checkout; if (Date.parse(scope.expiresAtUtc) > Date.now()) return scope.checkoutToken } catch { /* Replace corrupt local state. */ }
  }
  checkoutPending ??= issue().then(scope => { sessionStorage.setItem('giveaid-guest-checkout', JSON.stringify(scope)); return scope }).finally(() => { checkoutPending = null })
  return (await checkoutPending).checkoutToken
}
export function guestIntent(reset = false) {
  if (reset || !sessionStorage.getItem('giveaid-guest-intent')) sessionStorage.setItem('giveaid-guest-intent', crypto.randomUUID())
  return sessionStorage.getItem('giveaid-guest-intent')!
}
export function saveGuestAccess(id: string, token: string) { sessionStorage.setItem(`giveaid-donation-${id}`, token) }
export function guestAccess(id: string) {
  const token = new URLSearchParams(window.location.hash.slice(1)).get('access')
  if (token && /^[A-Za-z0-9_-]{43}$/.test(token) && window.location.pathname === `/donations/${id}`) {
    saveGuestAccess(id, token)
    window.history.replaceState(window.history.state, '', window.location.pathname + window.location.search)
  }
  return sessionStorage.getItem(`giveaid-donation-${id}`) || ''
}
