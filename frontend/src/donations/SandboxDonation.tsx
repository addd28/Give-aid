import { useEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { ArrowRight, HeartHandshake, LockKeyhole } from 'lucide-react'
import { publicImageUrl } from '../api/client'
import { useResource } from '../api/useResource'
import { request } from '../api/request'
import { useSession } from '../auth/session'
import { DataState } from '../components/DataStates'
import { FieldError, FormError } from '../completion/shared'
import type { CheckoutInfo } from '../completion/shared'
import type { Programme } from '../shared/website'
import { money } from '../shared/website'
import type { Donation } from '../shared/donations'
import { validMoney } from '../shared/donations'
import { centsToDecimal, decimalToCents } from '../shared/money'
import { guestCheckout, saveGuestAccess } from './guestAccess'
import { readSandboxDraft, saveSandboxDraft, clearSandboxDrafts } from './sandboxDraft'
import '../completion/completion.css'
import './checkout.css'

type Props = { onBusyChange?: (busy: boolean) => void; onDirtyChange?: (dirty: boolean) => void }
export function SandboxDonation(props: Props) {
  const [params] = useSearchParams(), slug = params.get('programme'), cause = params.get('cause')
  const owner = useSession()?.user.id || 'guest'
  if (slug) return <CampaignTarget key={`${owner}:${slug}`} slug={slug} {...props} />
  if (cause) return <section className="completion-panel"><h2>Support a campaign</h2><p>Select a campaign to see its organizer and approved funds recipient.</p><Link className="button" to="/donate">Choose a Campaign</Link></section>
  return <DonationForm key={owner} {...props} />
}
function CampaignTarget({ slug, ...props }: Props & { slug: string }) {
  const result = useResource<Programme>('/api/programmes/' + encodeURIComponent(slug))
  return result.data ? <DonationForm programme={result.data} {...props} />
    : <section className="giving-form-panel"><DataState {...result} english /></section>
}
const suggestedAmounts = ['10.00', '25.00', '50.00', '100.00']
function DonationForm({ programme, onBusyChange, onDirtyChange }: Props & { programme?: Programme }) {
  const info = useResource<CheckoutInfo>('/api/checkout' + (programme ? '?programmeId=' + programme.id : ''))
  const session = useSession(), navigate = useNavigate()
  const scope = (session?.accessToken || 'guest') + ':' + (programme?.id || 'support')
  const [draft, setDraft] = useState(() => readSandboxDraft(scope) || { amount:'10.00',donorName:session?.user.fullName || '',donorEmail:session?.user.email || '',message:'',anonymous:false,intent:crypto.randomUUID(),attempted:false,dirty:false })
  const { amount, intent, dirty } = draft
  const [busy, setBusy] = useState(false), [error, setError] = useState<unknown>(null), [invalid, setInvalid] = useState<Record<string,string>>({})
  const formRef = useRef<HTMLFormElement>(null)
  useEffect(() => { saveSandboxDraft(scope,draft) }, [scope,draft])
  function update(patch: Partial<typeof draft>) { setDraft(p => ({ ...p,...patch,dirty:true })); setInvalid({}); setError(null) }
  useEffect(() => { onBusyChange?.(busy) }, [busy, onBusyChange])
  useEffect(() => { onDirtyChange?.(dirty) }, [dirty, onDirtyChange])
  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault(); if (busy || !info.data?.canPay) return
    const isCampaignSandboxTest = info.data.isCampaignSandboxTest === true
    setError(null); const errors: Record<string,string> = {}
    if (!validMoney(amount)) errors.amount='Enter an amount greater than zero with up to two decimal places.'
    if (!draft.donorName.trim()) errors.donorName='Enter your full name.'
    if (!/^[^\s@]+@[^\s@]+$/.test(draft.donorEmail)) errors.donorEmail='Enter a valid contact email.'
    if (Object.keys(errors).length) { setInvalid(errors); setError(new Error(Object.values(errors).join(' '))); formRef.current?.querySelector<HTMLElement>(`[name="${Object.keys(errors)[0]}"]`)?.focus(); return }
    setBusy(true); setDraft(p => ({ ...p,attempted:true }))
    try {
      const checkout = session ? null : await guestCheckout(() => request('/api/guest-donations/checkout', { method: 'POST', body: '{}' }))
      const result = await request<Donation>(session ? '/api/donations' : '/api/guest-donations', { method: 'POST', headers: checkout ? { 'X-Guest-Checkout': checkout } : undefined,
        body: JSON.stringify({ programmeId: programme?.id ?? null, generalCauseId: null, isGiveAidSupport: !programme,
          ...(isCampaignSandboxTest && { isCampaignSandboxTest }), currency: 'USD', amount: centsToDecimal(decimalToCents(amount)!), idempotencyKey: intent,
          donorName: draft.donorName, donorEmail: draft.donorEmail, message: draft.message, isAnonymous: draft.anonymous }) })
      if (!session && result.guestAccessToken) saveGuestAccess(result.id, result.guestAccessToken)
      clearSandboxDrafts(); onDirtyChange?.(false); navigate((session ? '/user/donations/' : '/donations/') + result.id)
    } catch (ex) { setError(ex) } finally { setBusy(false) }
  }
  return <section className="giving-layout">
    <aside className="giving-summary" aria-label="Donation summary">
      {programme?.coverImageUrl && <img className="giving-cover" src={publicImageUrl(programme.coverImageUrl)} alt="" referrerPolicy="no-referrer" />}
      <div className="giving-summary-content">
        <HeartHandshake size={28} aria-hidden="true" />
        <p className="giving-summary-label">{info.data?.isCampaignSandboxTest ? 'Testing campaign checkout' : programme ? 'Supporting this campaign' : 'Supporting the platform'}</p>
        <h2>{info.data?.targetName || programme?.title || 'Give-AID'}</h2>
        {info.data && <dl className="giving-summary-facts">
          {programme && <div><dt>Implementing Organization</dt><dd>{info.data.organizationName || programme.ngoName}</dd></div>}
          <div><dt>Payment Recipient</dt><dd>{info.data.recipientName}</dd></div>
          <div><dt>Donation Amount</dt><dd>{validMoney(amount) ? `${money(amount, 'USD')} USD` : 'Enter an amount'}</dd></div>
        </dl>}
        {info.data?.collectOnBehalf && <p>Give-AID collects donations on behalf of {info.data.organizationName || programme?.ngoName}.</p>}
        {info.data?.isCampaignSandboxTest && <p>This payment uses USD test funds. Campaign fundraising totals are reported separately.</p>}
        <p className="giving-security"><LockKeyhole size={16} aria-hidden="true" /> PayPal Sandbox · Test payments only</p>
      </div>
    </aside>
    <div className="giving-form-panel">
      <p className="giving-step">Donation details <span aria-hidden="true">→</span> <span>Payment</span></p>
      <h1>{programme ? 'Donate to This Campaign' : 'Donate to Give-AID'}</h1>
      <DataState {...info} english />
      {info.data && <>
        {info.data.purpose && <p className="detail-description">{info.data.purpose}</p>}
        {!info.data.canPay && <p role="status" className="data-message">{info.data.issue}</p>}
        <form ref={formRef} className="editor-form giving-form" noValidate onSubmit={submit}>
          <fieldset disabled={busy || draft.attempted || !info.data.canPay}>
            <label>Donation Amount
              <div className="giving-amount-input"><input aria-label="Donation Amount (USD)" name="amount" inputMode="decimal" maxLength={19} value={amount} onChange={e => update({ amount: e.target.value })} required aria-invalid={!!invalid.amount} aria-describedby={invalid.amount ? 'sandbox-amount-error' : undefined} /><span aria-hidden="true">USD</span></div>
              {invalid.amount && <small className="field-error" id="sandbox-amount-error">{invalid.amount}</small>}
              <FieldError error={error} name="Amount" />
            </label>
            <div className="giving-amounts" role="group" aria-label="Suggested amounts in USD">
              {suggestedAmounts.map(value => <button key={value} type="button" aria-pressed={decimalToCents(amount) === decimalToCents(value)} onClick={() => update({ amount: value })}>{money(value, 'USD')}</button>)}
            </div>
            <div className="giving-contact">
              <label>Donor Name<input name="donorName" required maxLength={150} value={draft.donorName} onChange={e => update({ donorName: e.target.value })} autoComplete="name" aria-invalid={!!invalid.donorName} /><FieldError error={error} name="DonorName" /></label>
              <label>Contact Email<input name="donorEmail" type="email" required maxLength={254} value={draft.donorEmail} onChange={e => update({ donorEmail: e.target.value })} autoComplete="email" aria-invalid={!!invalid.donorEmail} /><FieldError error={error} name="DonorEmail" /></label>
            </div>
            <label>Message (optional)<textarea name="message" maxLength={500} rows={2} value={draft.message} onChange={e => update({ message: e.target.value })} /><FieldError error={error} name="Message" /></label>
            <label className="checkbox-label"><input name="anonymous" type="checkbox" checked={draft.anonymous} onChange={e => update({ anonymous: e.target.checked })} />Hide my name in public donation history</label>
          </fieldset>
          <FormError error={error} />
          {draft.attempted && !!error && <p>Retry the same request to recover your donation. Its details are locked until the server confirms the result.</p>}
          <button className="button button-primary giving-submit" disabled={busy || !info.data.canPay}>{busy ? 'Saving…' : 'Continue to Payment'}<ArrowRight size={18} aria-hidden="true" /></button>
          <p className="giving-footnote">PayPal processes your payment. You can give as a guest.</p>
        </form>
      </>}
    </div>
  </section>
}
export function SupportGiveAidPage() { return <section className="page-width content-page"><SandboxDonation /></section> }
