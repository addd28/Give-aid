export interface Donation {
  isGiveAidSupport?: boolean; recipientName?: string | null; isCampaignSandboxTest?: boolean;
  id: string; donationCode: string; userId: number | null; guestAccessToken?: string | null; guestAccessExpiresAtUtc?: string | null; receiptEmailStatus?: string | null; donorName: string; donorEmail: string;
  programmeId: number | null; programmeSlug?: string | null; generalCauseId: number | null; targetName: string; amount: string; currency: string;
  message: string | null; isAnonymous: boolean; status: 'Pending' | 'Paid' | 'Cancelled' | 'Expired';
  createdAtUtc: string; expiresAtUtc: string | null; paidAtUtc: string | null; canPay: boolean; hasOpenAttempt: boolean; attemptCount: number;
  causeId?: number | null; causeName?: string | null; ngoId?: number | null; ngoName?: string | null;
}
export interface Payment {
  provider?: string | null; payPalOrderId?: string | null; providerReference?: string | null;
  id: string; transactionCode: string; donationId: string; amount: string; currency: string;
  status: 'Created' | 'Processing' | 'Succeeded' | 'Failed' | 'Cancelled'; cardBrand: string | null; cardLast4: string | null;
  failureCode: string | null; failureReason: string | null; createdAtUtc: string; completedAtUtc: string | null; canReconcile: boolean;
}
export interface DonationDetail { donation: Donation; payments: Payment[] }
export interface DonationStatistics {
  giveAidPaidAmount?: string; totalCount: number; paidCount: number; pendingCount: number; cancelledCount: number;
  expiredCount: number; paidAmount: string; programmePaidAmount: string; generalCausePaidAmount: string; paidDonorCount: number; openAttemptCount?: number }
export interface DonationBreakdown {
  isGiveAidSupport?: boolean;
  programmeId: number | null; causeId: number | null; ngoId: number | null; name: string; causeName: string | null; ngoName: string | null;
  paidAmount: string; programmePaidAmount: string; generalCausePaidAmount: string; paidCount: number;
}
export const donationStatuses = { Pending: "Awaiting Payment", Paid: "Paid", Cancelled: "Canceled", Expired: "Expired" }
export const paymentStatuses = { Created: "Received", Processing: "Processing / Result Pending", Succeeded: "Successful", Failed: "Declined", Cancelled: "Canceled" }
export const testCards = [
  ['4242424242424242', "Successful"], ['4000000000000002', "Declined"],
  ['4000000000003220', "Processing; check again after 5 seconds"], ['4000000000009995', "Result pending; check again"],
] as const
export function validMoney(value: string) {
  if (!/^[0-9]{1,16}(\.[0-9]{1,2})?$/.test(value)) return false
  const [whole, fraction = ''] = value.split('.')
  const cents = BigInt(whole) * 100n + BigInt(fraction.padEnd(2, '0'))
  return cents > 0n && cents <= 999999999999999999n
}
