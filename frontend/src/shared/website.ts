import { formatMoney } from './money'

export interface Programme {
  summary?: string | null; bodyHtml?: string | null; budgetPlanJson?: string | null;
  paymentRecipientId?: number | null;
  collectOnBehalf?: boolean;
  id: number; ngoId: number; ngoName: string; ngoSlug?: string; causeId: number; causeName: string;
  title: string; slug: string; description: string; coverImageUrl: string | null; location: string | null;
  startsAtUtc: string; endsAtUtc: string; status: string; acceptsDonations: boolean;
  donationOpensAtUtc: string | null; donationClosesAtUtc: string | null; targetAmount: string | null;
  currency: string; raisedAmount: string; donorCount: number; successfulDonationCount?: number; rowVersion: string;
}
export interface ProgrammeUpdate {
  id: number; programmeId: number; title: string; content: string; updateType: string;
  isPublished: boolean; publishedAtUtc: string | null; createdAtUtc: string; rowVersion: string;
}
export interface ContentPage { id: number; slug: string; title: string; body: string; isPublished: boolean; publishedAtUtc: string | null; rowVersion: string }
export interface Partner { id: number; name: string; logoUrl: string | null; websiteUrl: string | null; description: string | null; displayOrder: number; isActive: boolean }
export interface TeamMember { id: number; fullName: string; position: string; bio: string | null; photoUrl: string | null; displayOrder: number; isActive: boolean }
export interface SiteSettings { siteName: string; logoUrl: string | null; contactEmail: string; phone: string | null; address: string | null; contactContent: string | null; defaultCurrency: string; rowVersion: string }
export const programmeStatuses = { Draft: "Draft", Upcoming: "Upcoming", Ongoing: "Ongoing", Completed: "Completed", Cancelled: "Canceled" }
const englishStatuses: Record<string, string> = { Draft: 'Draft', Upcoming: 'Upcoming', Ongoing: 'Ongoing', Completed: 'Completed', Cancelled: 'Canceled' }
export function programmeStatus(status: string, english = false) { if (english) return englishStatuses[status] || status; return programmeStatuses[status as keyof typeof programmeStatuses] || status }
export const money = formatMoney
export function campaignMoney(row: Programme, field: 'raisedAmount' | 'targetAmount') {
  return money(row[field], row.currency)
}
export function campaignFundsPath(slug: string) {
  return `/programmes/${encodeURIComponent(slug)}?tab=funds#campaign-transparency`
}
export function dateTime(value: string | null) { return value ? new Date(value).toLocaleString('en-US') : 'Not published' }
export function fundraisingOpen(row: Programme) { return row.acceptsDonations && Boolean(row.donationOpensAtUtc && row.donationClosesAtUtc)
  && Date.parse(row.donationOpensAtUtc!) <= Date.now() && Date.parse(row.donationClosesAtUtc!) > Date.now() }

export function campaignTiming(row: Programme, now = Date.now()) {
  if (!row.acceptsDonations) return 'Not accepting donations'
  if (!row.donationOpensAtUtc || !row.donationClosesAtUtc) return 'Giving dates not published'
  if (Date.parse(row.donationOpensAtUtc) > now) return `Opens on ${new Date(row.donationOpensAtUtc).toLocaleDateString('en-US')}`
  const remaining = Date.parse(row.donationClosesAtUtc) - now
  if (remaining <= 0) return 'Fundraising closed'
  const days = Math.ceil(remaining / 86400000)
  return `${days} ${days === 1 ? 'day' : 'days'} left`
}
