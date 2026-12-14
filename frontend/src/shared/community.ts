export interface Registration {
  id: number; programmeId: number; programmeTitle: string; programmeSlug: string; userId: number;
  userName: string; userEmail: string; message: string | null; status: 'Pending' | 'Approved' | 'Rejected' | 'Cancelled';
  registeredAtUtc: string; reviewedAtUtc: string | null; reviewerName: string | null;
  rowVersion: string; canCancel: boolean; canReapply: boolean; userPhone?: string | null;
}
export interface SupportQuery {
  id: number; userId: number; userName: string; subject: string; content: string;
  status: 'Open' | 'InProgress' | 'Resolved' | 'Closed'; createdAtUtc: string; updatedAtUtc: string | null; rowVersion: string;
  lastReplyPreview?: string | null; lastReplyAtUtc?: string | null; lastReplyIsAdmin?: boolean | null;
}
export interface QueryReply { id: number; queryId: number; senderUserId: number; senderName: string; isAdmin: boolean; content: string; createdAtUtc: string }
export interface Invitation {
  id: number; senderUserId: number; senderName: string; recipientEmail: string; programmeId: number | null;
  programmeTitle: string | null; message: string | null; sendStatus: 'Pending' | 'Sending' | 'Sent' | 'Failed';
  attemptCount: number; lastError: string | null; nextAttemptAtUtc: string | null; sentAtUtc: string | null; createdAtUtc: string; canRetry: boolean;
}
export interface InvitationSettings {
  maxPerHour: number; resendCooldownMinutes: number; maxAttempts: number; deliveryAvailable: boolean; deliveryNotice: string;
}
export interface GalleryImage { id: number; programmeId: number | null; programmeUpdateId: number | null; programmeTitle: string; updateTitle: string | null; imageUrl: string; caption: string | null; displayOrder: number; createdAtUtc: string }
export const registrationStatuses = { Pending: "Pending Review", Approved: "Approved", Rejected: "Rejected", Cancelled: "Canceled" }
export const queryStatuses = { Open: "Awaiting Reply", InProgress: "In Progress", Resolved: "Resolved", Closed: "Closed" }
export const invitationStatuses = { Pending: "Pending", Sending: "Sending", Sent: "Sent", Failed: "Failed" }
export type ProgrammeChoice = { id: number; title: string; slug: string; status: string; endsAtUtc: string }
