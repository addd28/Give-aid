export interface UserProfile {
  id: number; fullName: string; email: string; phone: string | null; occupation: string | null;
  organizationName: string | null; role: 'Admin' | 'User'; isActive: boolean;
  createdAtUtc: string; rowVersion: string;
}
export interface AuthSession { accessToken: string; expiresAtUtc: string; user: UserProfile }
export interface PageResult<T> { items: T[]; totalCount: number; page: number; pageSize: number }
export interface DirectoryEntry {
  id: number; name: string; slug: string; description: string | null; isActive: boolean;
  logoUrl?: string | null; imageUrl?: string | null; email?: string | null; phone?: string | null;
  address?: string | null; websiteUrl?: string | null; displayOrder?: number;
}
export interface NgoProgramme {
  id: number; title: string; slug: string; causeName: string; startsAtUtc: string; endsAtUtc: string;
  status: 'Upcoming' | 'Ongoing' | 'Completed';
}
