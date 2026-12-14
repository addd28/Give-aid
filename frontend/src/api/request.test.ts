import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { request } from './request'
import { saveGuestAccess } from '../donations/guestAccess'
import { setSession } from '../auth/session'

const token='a'.repeat(43)
beforeEach(()=>{sessionStorage.clear();setSession(null);saveGuestAccess('50',token)})
afterEach(()=>{sessionStorage.clear();vi.unstubAllGlobals();vi.useRealTimers()})
describe('guest capability request routing',()=>{
  it('waits for server verification when PayPal capture takes longer than a regular request',async()=>{
    vi.useFakeTimers()
    vi.stubGlobal('fetch',vi.fn<typeof fetch>(async(_input,options)=>new Promise<Response>((resolve,reject)=>{
      const responseTimer=setTimeout(()=>resolve(new Response('{"status":"Succeeded"}',{headers:{'Content-Type':'application/json'}})),15000)
      options?.signal?.addEventListener('abort',()=>{clearTimeout(responseTimer);reject(new DOMException('Aborted','AbortError'))},{once:true})
    })))
    const response=expect(request('/api/paypal/donations/50/capture',{method:'POST',body:'{}'})).resolves.toEqual({status:'Succeeded'})
    await vi.advanceTimersByTimeAsync(15000)
    await response
  })
  it.each(['/api/guest-donations/50','/api/paypal/donations/50/configuration','/api/paypal/donations/50/order','/api/paypal/donations/50/capture'])('authenticates the matching private donation route %s',async path=>{
    const fetcher=vi.fn(async()=>new Response('{}',{headers:{'Content-Type':'application/json'}}));vi.stubGlobal('fetch',fetcher)
    await request(path)
    const [url,options]=fetcher.mock.calls[0] as unknown as [string,RequestInit]
    expect(new Headers(options.headers).get('X-Donation-Access')).toBe(token)
    expect(url).not.toContain(token)
  })
  it.each(['/api/paypal/donations/51/configuration','/api/paypal/donations/50-extra/configuration','/api/checkout?programmeId=50','/api/admin/donations/50'])('does not leak a donation capability to %s',async path=>{
    const fetcher=vi.fn(async()=>new Response('{}',{headers:{'Content-Type':'application/json'}}));vi.stubGlobal('fetch',fetcher)
    await request(path)
    const [,options]=fetcher.mock.calls[0] as unknown as [string,RequestInit]
    expect(new Headers(options.headers).get('X-Donation-Access')).not.toBe(token)
  })
})
