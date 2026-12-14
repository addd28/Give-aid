import { useCallback, useEffect, useId, useRef, useState } from 'react'
import { LockKeyhole } from 'lucide-react'
import { request } from '../api/request'
import { useResource } from '../api/useResource'
import { DataState } from '../components/DataStates'
import type { Donation } from '../shared/donations'
import { money } from '../shared/website'
import type { CheckoutInfo } from '../completion/shared'
import { FormError } from '../completion/shared'
import './checkout.css'

interface Result { status: string; orderId: string | null; captureId: string | null; issue: string | null }
interface Callbacks { createOrder: () => Promise<string>; onApprove: () => Promise<void>; onError: () => void }
interface Field { render: (selector: string) => Promise<void> }
interface HostedComponent { isEligible: () => boolean; close?: () => void }
interface Cards extends HostedComponent {
  NameField: () => Field; NumberField: () => Field; ExpiryField: () => Field; CVVField: () => Field; submit: () => Promise<void>
}
interface Wallet extends HostedComponent { render: (selector: string) => Promise<void> }
interface PayPalSdk {
  Buttons: (options: Callbacks & {
    fundingSource: 'paypal'
    onClick: (_data: unknown, actions: { reject: () => Promise<void> }) => void | Promise<void>
    onCancel: () => void
  }) => Wallet
  CardFields?: (options: Callbacks) => Cards
}

const sdkLoads = new Map<string, Promise<PayPalSdk>>()
let sdkCount = 0
function loadSdk(clientId: string, merchantId: string, cardsEnabled: boolean) {
  const key = JSON.stringify([clientId, merchantId, cardsEnabled])
  const cached = sdkLoads.get(key)
  if (cached) return cached

  // Reopening a donation for another recipient must never reuse the previous merchant's SDK.
  const namespace = 'giveaidPayPal' + ++sdkCount
  const script = document.createElement('script')
  script.src = 'https://www.paypal.com/sdk/js?' + new URLSearchParams({
    'client-id': clientId, 'merchant-id': merchantId, currency: 'USD', locale: 'en_US', intent: 'capture',
    components: cardsEnabled ? 'buttons,card-fields' : 'buttons',
  })
  script.setAttribute('data-namespace', namespace)
  const load = new Promise<PayPalSdk>((resolve, reject) => {
    const failed = () => {
      sdkLoads.delete(key)
      script.remove()
      reject(new Error('PayPal Sandbox could not be loaded. Check your connection and retry.'))
    }
    script.onload = () => {
      const sdk = Reflect.get(window, namespace) as PayPalSdk | undefined
      if (sdk) resolve(sdk)
      else failed()
    }
    script.onerror = failed
  })
  sdkLoads.set(key, load)
  document.head.appendChild(script)
  return load
}

type PaymentAction = 'order' | 'capture' | 'cancel'
const retryMessage = 'Refresh the donation to check its payment status before retrying.'
export function PayPalCheckout({ donation, attemptStatus, onFinished, admin = false }: { donation: Donation; attemptStatus?: string; onFinished: (message: string) => void; admin?: boolean }) {
  const base = '/api/paypal/donations/' + donation.id
  const info = useResource<CheckoutInfo>(base + '/configuration')
  const [busy, setBusy] = useState(false), [error, setError] = useState<unknown>(null)
  const config = info.data
  const canChooseMethod = !admin && (donation.hasOpenAttempt ? attemptStatus === 'Created' : donation.canPay)
  const payment = (action: PaymentAction) => request<Result>(base + '/' + action, { method: 'POST', body: '{}' })

  async function check(action: 'capture' | 'cancel') {
    if (busy) return
    setBusy(true)
    setError(null)
    try {
      const result = await payment(action)
      onFinished(admin
        ? result.status === 'Succeeded' ? "PayPal Sandbox confirmed the payment."
          : result.status === 'Created' ? "PayPal has not confirmed payment. Check again after the donor approves it in PayPal."
          : "The result is still unconfirmed. Keep this transaction open to verify payment."
        : result.issue || (result.status === 'Succeeded' ? 'Payment confirmed by PayPal Sandbox.' : result.status))
    } catch (e) {
      setError(e)
    } finally {
      setBusy(false)
    }
  }

  return <section className="completion-panel payment-stage">
    <header className="payment-stage-header">
      <h3>{admin ? "Verify Payment" : 'Confirm Payment'}</h3>
      <p className="sandbox-label">PayPal Sandbox · {admin ? "Sandbox Test Mode" : 'Test payments only'}</p>
    </header>
    <DataState {...info} english={!admin} />
    {config && <>
      <dl className="paypal-checkout-summary" aria-label="Checkout summary"><div><dt>Donation Amount</dt><dd>{money(donation.amount, donation.currency)} {donation.currency === 'USD' && <span>USD</span>}</dd></div><div><dt>Payment Recipient</dt><dd>{donation.recipientName || config.recipientName}</dd></div></dl>
      {config.issue && <p role="status">{admin ? "This recipient's PayPal app is not configured." : config.issue}</p>}
      {donation.hasOpenAttempt && <>
        <p>{admin ? "A transaction is open. Check its status with PayPal." : 'A payment is already open. Check its result or resume checkout if it is awaiting approval.'}</p>
        <div className="completion-actions">
          <button className="button button-primary" disabled={busy || !config.canPay} onClick={() => check('capture')}>{admin ? "Check PayPal Status" : 'Check Payment Result'}</button>
          {!admin && attemptStatus === 'Created' && <button className="button" disabled={busy} onClick={() => check('cancel')}>Cancel Uncaptured Order</button>}
        </div>
      </>}
      {canChooseMethod && config.canPay && config.clientId && config.merchantId && <PayPalMethods
        key={JSON.stringify([config.clientId, config.merchantId, config.cardFieldsEnabled])}
        clientId={config.clientId} merchantId={config.merchantId} cardsEnabled={config.cardFieldsEnabled === true}
        amount={donation.amount} payment={payment} busy={busy} setBusy={setBusy} onFinished={onFinished} />}
    </>}
    <FormError error={error} />
  </section>
}

function PayPalMethods({ clientId, merchantId, cardsEnabled, amount, payment, busy, setBusy, onFinished }: {
  clientId: string; merchantId: string; cardsEnabled: boolean; amount: string
  payment: (action: PaymentAction) => Promise<Result>; busy: boolean; setBusy: (busy: boolean) => void; onFinished: (message: string) => void
}) {
  const id = useId().replace(/[^a-z0-9]/gi, '')
  const current = useRef({ payment, busy, onFinished })
  current.current = { payment, busy, onFinished }
  const submitting = useRef(false), cards = useRef<Cards | null>(null)
  const [methods, setMethods] = useState<{ wallet: boolean; cards: boolean }>()
  const [error, setError] = useState<unknown>(null)
  const [retry, setRetry] = useState(0)

  const begin = useCallback(() => {
    if (current.current.busy || submitting.current) return false
    submitting.current = true
    setBusy(true)
    setError(null)
    return true
  }, [setBusy])
  const finish = useCallback((message: string) => {
    if (!submitting.current) return
    submitting.current = false
    setBusy(false)
    current.current.onFinished(message)
  }, [setBusy])
  useEffect(() => {
    let active = true, wallet: Wallet | undefined, cardForm: Cards | undefined
    const callbacks: Callbacks = {
      createOrder: async () => {
        const result = await current.current.payment('order')
        if (!result.orderId || result.status !== 'Created') throw new Error(result.issue || 'The PayPal order could not be opened.')
        return result.orderId
      },
      onApprove: async () => {
        try {
          const result = await current.current.payment('capture')
          if (active) finish(result.status === 'Succeeded' ? 'Payment confirmed by PayPal Sandbox.' : result.issue || 'Payment is processing. Refresh to check its status.')
        } catch {
          if (active) finish(retryMessage)
        }
      },
      onError: () => { if (active) finish(retryMessage) },
    }
    loadSdk(clientId, merchantId, cardsEnabled).then(async sdk => {
      if (!active) return
      const [walletReady, cardsReady] = await Promise.allSettled([
        (async () => {
          wallet = sdk.Buttons?.({
            ...callbacks,
            fundingSource: 'paypal',
            onClick: (_data, actions) => { if (!begin()) return actions.reject() },
            onCancel: () => { if (active) finish('PayPal checkout was closed. You can resume the same donation.') },
          })
          if (!wallet?.isEligible()) return false
          await wallet.render('#' + id + '-wallet')
          return true
        })(),
        (async () => {
          if (!cardsEnabled) return false
          cardForm = sdk.CardFields?.(callbacks)
          if (!cardForm?.isEligible()) return false
          await Promise.all([
            cardForm.NameField().render('#' + id + '-name'),
            cardForm.NumberField().render('#' + id + '-number'),
            cardForm.ExpiryField().render('#' + id + '-expiry'),
            cardForm.CVVField().render('#' + id + '-cvv'),
          ])
          if (active) cards.current = cardForm
          return true
        })(),
      ])
      if (active) setMethods({
        wallet: walletReady.status === 'fulfilled' && walletReady.value,
        cards: cardsReady.status === 'fulfilled' && cardsReady.value,
      })
    }).catch(failure => { if (active) setError(failure) })
    return () => {
      active = false
      wallet?.close?.()
      cardForm?.close?.()
      cards.current = null
    }
  }, [clientId, merchantId, cardsEnabled, id, retry, begin, finish])

  async function submitCard() {
    if (!cards.current || !begin()) return
    try { await cards.current.submit() }
    catch { finish(retryMessage) }
  }

  return <div className="paypal-methods">
    {!methods && !error && <p role="status">Loading PayPal Sandbox payment options…</p>}
    <div id={id + '-wallet'} hidden={methods?.wallet === false || !!error} />
    {cardsEnabled && <div hidden={methods?.cards === false || !!error}>
      <h4>Pay by test card</h4>
      <div className="paypal-fields">
        <div><span>Cardholder name</span><div id={id + '-name'} /></div>
        <div><span>Card number</span><div id={id + '-number'} /></div>
        <div><span>Expiration date</span><div id={id + '-expiry'} /></div>
        <div><span>CVV</span><div id={id + '-cvv'} /></div>
      </div>
      <button className="button button-primary payment-submit" disabled={busy || !methods?.cards} onClick={submitCard}>
        <LockKeyhole size={17} aria-hidden="true" />{busy ? 'Processing…' : 'Pay ' + money(amount, 'USD') + ' USD'}
      </button>
    </div>}
    {methods && !methods.wallet && !methods.cards && <p role="alert" className="form-error">No PayPal Sandbox payment method is available for this checkout.</p>}
    <FormError error={error} />
    {(!!error || methods && !methods.wallet && !methods.cards) &&
      <button className="button" onClick={() => { setMethods(undefined); setError(null); setRetry(value => value + 1) }}>Reload Payment Options</button>}
  </div>
}
