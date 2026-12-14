import type { DonationStatistics } from '../shared/donations'

export interface DashboardDonation { id: string; donationCode: string; donorName: string; targetName: string; status: string; createdAtUtc: string; amount: string; currency?: string }
export interface DashboardQuery { id: number; subject: string; userName: string; status: string; createdAtUtc: string }
export interface DashboardDay { date: string; count: number; amount: string }
export interface AdminDashboard {
  generatedAtUtc: string; donations: DonationStatistics; userCount: number; activeUserCount: number; activeNgoCount: number;
  activePartnerCount: number; draftPageCount: number; pendingRegistrationCount: number; openQueryCount: number; processingPaymentCount: number;
  programmes: { status: string; count: number }[]; givingTrend: DashboardDay[]; recentDonations: DashboardDonation[]; recentQueries: DashboardQuery[];
}
export interface MemberDashboard {
  generatedAtUtc: string; donations: DonationStatistics; registrationCount: number; pendingRegistrationCount: number; openQueryCount: number;
  recentDonations: DashboardDonation[]; recentQueries: DashboardQuery[];
  upcomingActivities: { id: number; programmeTitle: string; programmeSlug: string; status: string; startsAtUtc: string; endsAtUtc: string; location: string | null }[];
}
export function initials(name: string) { return name.trim().split(/\s+/).filter(Boolean).slice(-2).map(word => word[0]).join('').toUpperCase() || 'GA' }
export function shortDate(value: string) { return new Date(value).toLocaleDateString('en-US', { day: '2-digit', month: '2-digit', year: 'numeric', timeZone: 'Asia/Ho_Chi_Minh' }) }
export function shortTime(value: string) { return new Date(value).toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit', timeZone: 'Asia/Ho_Chi_Minh' }) }
