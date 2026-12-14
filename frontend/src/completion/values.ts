import { formatMoney } from '../shared/money'

export function usd(value: string, currency = 'USD') { return formatMoney(value, currency) }
export const applicationLabels: Record<string,string> = { Submitted: "Submitted", Screened: "Shortlisted", InterviewScheduled: "Interview Scheduled", Accepted: "Selected", Rejected: "Not Selected" }
export const englishApplicationLabels: Record<string,string> = { Submitted: 'Submitted', Screened: 'Shortlisted', InterviewScheduled: 'Interview Scheduled', Accepted: 'Selected', Rejected: 'Not Selected' }
export const emailLabels: Record<string,string> = { Pending: "Pending", Sending: "Sending", Sent: "Sent", Failed: "Failed" }
export function vietnamTime(value: string) {
  const date = new Date(value)
  return date.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric', timeZone: 'Asia/Ho_Chi_Minh' }) +
    ' at ' + date.toLocaleTimeString('en-US', { hour: 'numeric', minute: '2-digit', timeZone: 'Asia/Ho_Chi_Minh' }) + ' (Vietnam time)'
}
export interface CheckoutInfo { targetName: string; recipientName: string; purpose: string | null; canPay: boolean; issue: string | null; clientId: string | null; merchantId: string | null; currency: string; cardFieldsEnabled: boolean; organizationName?: string | null; collectOnBehalf?: boolean; isCampaignSandboxTest?: boolean }
