import { PayPalCheckout } from './PayPalCheckout'
import { useUiText } from '../locales/ui'
import { lazy, Suspense, useEffect, useState } from 'react'
import { guestAccess } from './guestAccess'
import { useLocation, useParams } from 'react-router-dom'
import { AppLink as Link } from '../components/AppLink'
import { request } from '../api/request'
import { useResource } from '../api/useResource'
import { DataState, Pagination } from '../components/DataStates'
import type { PageResult } from '../shared/accounts'
import type { Donation, DonationDetail } from '../shared/donations'
import { donationStatuses, paymentStatuses } from '../shared/donations'
import { campaignFundsPath, dateTime, money } from '../shared/website'
import type { Programme } from '../shared/website'
import { CampaignProgress } from '../components/CampaignProgress'
const AdminDonationsPage = lazy(() => import('./AdminDonations').then(module => ({ default: module.AdminDonationsPage })))

export function DonationListPage({ admin = false }: { admin?: boolean }) {
  return admin ? <Suspense fallback={<DataState loading retry={() => {}} />}><AdminDonationsPage /></Suspense> : <DonationHistoryPage />
}
function DonationHistoryPage() {
  const t = useUiText()
  const [page, setPage] = useState(1)
  const [filter, setFilter] = useState('')
  const result = useResource<PageResult<Donation>>(`/api/donations?page=${page}&pageSize=12${filter}`)
  return <><div className="directory-heading"><h2>{t("My Donations")}</h2><Link className="button button-primary" to="/donate/new">{t("New Donation")}</Link></div>
    <form className="search-form" onSubmit={event => { event.preventDefault(); const fields = new FormData(event.currentTarget); setFilter(`&search=${encodeURIComponent(String(fields.get('search') || ''))}&status=${String(fields.get('status') || '')}`); setPage(1) }}><label>{t("Search Donation Code")}<input name="search" type="search" maxLength={100} /></label><label>{t("Status")}<select name="status"><option value="">{t("All")}</option>{Object.entries(donationStatuses).map(([value, label]) => <option key={value} value={value}>{t(label)}</option>)}</select></label><button className="button">{t("Search")}</button></form>
    <DataState {...result} />{result.data && <>{!result.data.items.length && <p className="data-message">{t("No matching donations yet.")}</p>}<div className="table-scroll"><table className="data-table"><thead><tr><th>{t("Code / Purpose")}</th><th>{t("Amount")}</th><th>{t("Status")}</th><th>{t("Details")}</th></tr></thead><tbody>{result.data.items.map(row => <tr key={row.id}><td>{row.donationCode}<small className="table-subtitle">{row.targetName}</small></td><td>{money(row.amount, row.currency)}</td><td>{t(donationStatuses[row.status])}{row.hasOpenAttempt && <small className="table-subtitle">{t("A payment is being processed")}</small>}</td><td><Link className="text-link" to={`/user/donations/${row.id}`}>{t("View Details")}</Link></td></tr>)}</tbody></table></div><Pagination page={page} totalCount={result.data.totalCount} pageSize={12} onChange={setPage} /></>}</>
}

export function DonationDetailPage({ admin = false, guest = false }: { admin?: boolean; guest?: boolean }) {
  const { donationId } = useParams()
  // A different donation starts its own payment intent and retry confirmation.
  return <DonationDetail key={`${admin}:${guest}:${donationId}`} donationId={donationId || ''} admin={admin} guest={guest} />
}

function DonationDetail({ donationId, admin, guest }: { donationId: string; admin: boolean; guest: boolean }) {
  const t = useUiText()
  const location = useLocation()
  const previous = location.state?.donationsReturnTo
  const adminReturn = typeof previous === 'string' && previous.startsWith('/admin/donations?') ? previous : '/admin/donations'
  const [accessToken] = useState(() => guest ? guestAccess(donationId) : '')
  const base = `/api/${guest ? 'guest-donations' : `${admin ? 'admin/' : ''}donations`}/${encodeURIComponent(donationId)}`
  const result = useResource<DonationDetail>(base)
  const [busy, setBusy] = useState(false)
  const [notice, setNotice] = useState('')
  const detail = result.data
  const [paymentNotice,setPaymentNotice] = useState(false)
  const displayNotice = paymentNotice && detail?.donation.status === 'Paid'
    ? admin ? "PayPal Sandbox confirmed the payment." : 'Payment confirmed by PayPal Sandbox.' : notice
  const campaignTest = detail?.donation.isCampaignSandboxTest === true
  const confirmedProgrammeId = detail?.donation.status === 'Paid' && !campaignTest ? detail.donation.programmeId : null
  useEffect(() => {
    if (confirmedProgrammeId) window.dispatchEvent(new CustomEvent('giveaid-donation-paid', { detail: { programmeId: confirmedProgrammeId } }))
  }, [confirmedProgrammeId])
  async function act(action: 'reconcile' | 'cancel' | 'receipt') {
    setBusy(true); setNotice(''); setPaymentNotice(false)
    try { await request(`${base}/${action}`, { method: 'POST', body: '{}' }); setNotice(t("Checked with the server. The latest status is shown below.")); result.retry() }
    catch (failure) { setNotice((failure as Error).message); result.retry() } finally { setBusy(false) }
  }
  function paymentFinished(message: string) { setPaymentNotice(true); setNotice(message); result.retry() }
  return <><Link className="text-link" to={guest ? '/donate' : admin ? adminReturn : '/user/donations'}>{guest ? t("← Donate") : admin ? t("← Manage Donations") : t("← Donation History")}</Link><h2>{t("Donation Details")}</h2>{displayNotice && <p role="status" className="data-message">{displayNotice}</p>}<DataState {...result} />{detail && <>
    <section className="donation-summary"><p className="eyebrow">{detail.donation.donationCode}</p><h3>{detail.donation.targetName}</h3><p>{admin ? "Payment Recipient: " : 'Funds received by: '}{detail.donation.recipientName || (admin ? "Historical transaction with no saved recipient" : 'Legacy recipient not recorded')}</p><p className="donation-amount">{money(detail.donation.amount, detail.donation.currency)}</p><p>{t("Status: ")}<strong>{t(donationStatuses[detail.donation.status])}</strong></p><p>{t("Created ")}{dateTime(detail.donation.createdAtUtc)}{t(" · Payment due ")}{dateTime(detail.donation.expiresAtUtc)}</p>{detail.donation.paidAtUtc && <p>{t("Paid ")}{dateTime(detail.donation.paidAtUtc)}</p>}{detail.donation.message && <p className="detail-description">{detail.donation.message}</p>}<p>{detail.donation.isAnonymous ? t("Hide my name from the public donation history") : t("Show my name in the public donation history")}</p>{admin && <p>{t("Member: ")}{detail.donation.donorName} · {detail.donation.donorEmail}</p>}</section>
    {admin && <section className="donation-admin-purpose" aria-label={t("Donation Classification")}>
      <div><span>{t("Donation Type")}</span><strong>{detail.donation.isGiveAidSupport ? "Donate to Give-AID" : detail.donation.programmeId ? t("Campaign") : t("Cause Fund")}</strong></div>
      {detail.donation.isGiveAidSupport ? <div><span>Direct Recipient</span><strong>{detail.donation.recipientName || 'Give-AID'}</strong></div> : <>
        <div><span>{t("Cause")}</span><strong>{detail.donation.causeName || (!detail.donation.programmeId ? detail.donation.targetName : t("Not provided"))}</strong></div>
        <div><span>{t("Organizing NGO")}</span><strong>{detail.donation.programmeId ? detail.donation.ngoName || t("Not provided") : t("No NGO assigned")}</strong></div>
        {!detail.donation.programmeId && <p>{t("This donation supports a cause fund and has not been allocated to a campaign or NGO.")}</p>}
      </>}
    </section>}
     {campaignTest && <p className="data-message">PayPal Sandbox test · USD test funds. Campaign fundraising totals are reported separately.</p>}
     {confirmedProgrammeId && detail.donation.programmeSlug && <ConfirmedCampaignSummary programmeId={confirmedProgrammeId} slug={detail.donation.programmeSlug} />}
    {detail.donation.currency !== 'USD' && detail.donation.hasOpenAttempt && <div className="processing-notice"><h3>{t("Payment processing or result pending")}</h3><p>{t("Keep this donation open and check the server for the result before attempting another payment.")}</p><button className="button button-primary" disabled={busy} onClick={() => act('reconcile')}>{busy ? t("Checking…") : t("Check Result")}</button></div>}
    {detail.donation.currency === 'USD' && detail.donation.status === 'Pending' && (detail.donation.canPay || detail.donation.hasOpenAttempt) && <PayPalCheckout admin={admin} donation={detail.donation} attemptStatus={detail.payments[0]?.status} onFinished={paymentFinished} />}
    {!admin && detail.donation.currency !== 'USD' && detail.donation.status === 'Pending' && <p>Legacy simulated payments are archived. Please create a new USD Sandbox donation from an approved campaign.</p>}
    {!admin && detail.donation.status === 'Pending' && !detail.donation.hasOpenAttempt && <button className="button button-quiet" disabled={busy} onClick={() => act('cancel')}>{t("Cancel Unpaid Donation")}</button>}
     {guest && accessToken && <section className="data-message"><p><a href={`/donations/${donationId}#access=${accessToken}`} referrerPolicy="no-referrer">{t("Save Your Private Donation Link")}</a>{t(" · Access expires ")}{dateTime(detail.donation.guestAccessExpiresAtUtc || null)}</p><p>{t("Keep this link private. Guest donations do not appear automatically in account history.")}</p>{detail.donation.status === 'Paid' && <>{!campaignTest && <><p>{t("Confirmation email: ")}{detail.donation.receiptEmailStatus === 'Sent' ? t("Accepted by the mail server.") : detail.donation.receiptEmailStatus === 'Sending' ? t("Sending.") : t("Not sent yet; please keep your private donation link.")}</p>{detail.donation.receiptEmailStatus !== 'Sent' && <button className="button" disabled={busy} onClick={() => act('receipt')}>{t("Retry Confirmation Email")}</button>}</>}<Link to="/register">{t("Register for future activities")}</Link></>}</section>}
    <h3 className="payment-history-title">{t("Payment Attempts")}</h3>{!detail.payments.length && <p className="data-message">{t("No payment attempts yet.")}</p>}<div className="table-scroll"><table className="data-table"><thead><tr><th>{t("Transaction Code")}</th><th>{admin ? "Payment Method" : 'Payment Method'}</th><th>{t("Status")}</th><th>{t("Date and Time")}</th></tr></thead><tbody>{detail.payments.map(row => <tr key={row.id}><td>{row.transactionCode}{row.payPalOrderId && <small className="table-subtitle">PayPal Order: {row.payPalOrderId}</small>}{row.providerReference && <small className="table-subtitle">{admin ? "Reference: " : 'Capture / reference: '}{row.providerReference}</small>}</td><td>{row.provider === 'PayPalSandbox' ? 'PayPal Sandbox' : row.cardLast4 ? `${row.cardBrand || ''} · •••• ${row.cardLast4}` : (admin ? "Legacy simulation transaction" : 'Legacy simulated payment')}</td><td>{t(paymentStatuses[row.status])}{row.failureReason && <small className="table-subtitle">{t(row.failureReason)}</small>}</td><td>{dateTime(row.completedAtUtc || row.createdAtUtc)}</td></tr>)}</tbody></table></div>
  </>}</>
}

function ConfirmedCampaignSummary({ programmeId, slug }: { programmeId: number; slug: string }) {
  const t = useUiText()
  const result = useResource<Programme>('/api/programmes/' + encodeURIComponent(slug))
  const row = result.data?.id === programmeId ? result.data : undefined
  return <section className="donation-summary"><h3>{t("Campaign Progress After Payment")}</h3><p>{t("The totals below have been refreshed from the server.")}</p><DataState {...result} />{row && <>
    <p><strong>{row.title}</strong></p><div lang="en"><CampaignProgress row={row} /></div>
    <div className="completion-actions">
      <Link className="button button-primary" to={campaignFundsPath(row.slug)}>{t("See how funds are used")}</Link>
      <Link className="button" to={'/programmes/' + encodeURIComponent(row.slug)}>{t("View Campaign and Updates →")}</Link>
    </div>
  </>}</section>
}
