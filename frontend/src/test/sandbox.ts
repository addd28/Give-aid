import { vi } from 'vitest'
export function testResponse(value: unknown, status = 200) { return new Response(status === 204 ? null : JSON.stringify(value),{status,headers:{'Content-Type':'application/json'}}) }
export function checkoutInfo(patch: Record<string,unknown> = {}) { return { targetName:'Donate to Give-AID',recipientName:'Give-AID approved recipient',purpose:'Support platform operations approved by the administrator.',canPay:true,issue:null,clientId:'local-test-'+crypto.randomUUID(),merchantId:'MERCHANT_TEST',currency:'USD',cardFieldsEnabled:true,...patch } }
type SdkCallbacks = { createOrder: () => Promise<string>; onApprove: () => Promise<void>; onError: () => void }
export function mockCardSdk(eligible = true, walletEligible = true) {
  const submit = vi.fn(), append = document.head.appendChild.bind(document.head)
  vi.spyOn(document.head,'appendChild').mockImplementation(<T extends Node>(node: T): T => {
    const result=append(node)
    const namespace = node instanceof HTMLScriptElement && node.getAttribute('data-namespace')
    if(namespace && namespace.startsWith('giveaidPayPal')) queueMicrotask(() => {
      Reflect.set(window, namespace, { CardFields: (options: SdkCallbacks) => {
        const field=()=>({render:async(selector:string)=>{const iframe=document.createElement('iframe');iframe.title='PayPal hosted card field';document.querySelector(selector)?.appendChild(iframe)}})
        submit.mockImplementation(async()=>{await options.createOrder();await options.onApprove()})
        return {isEligible:()=>eligible,NameField:field,NumberField:field,ExpiryField:field,CVVField:field,submit,close:()=>{}}
      }, Buttons: (options: SdkCallbacks & { onClick: (data: unknown, actions: { reject: () => Promise<void> }) => unknown }) => ({
        isEligible: () => walletEligible,
        render: async (selector: string) => {
          const button = document.createElement('button')
          button.textContent = 'Pay with PayPal'
          button.onclick = async () => {
            let rejected = false
            await options.onClick({}, { reject: async () => { rejected = true } })
            if (rejected) return
            try { await options.createOrder(); await options.onApprove() } catch { options.onError() }
          }
          document.querySelector(selector)?.appendChild(button)
        },
      }) })
      node.dispatchEvent(new Event('load'))
    })
    return result
  })
  return submit
}
