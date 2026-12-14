namespace GiveAid.Api.Entities;

// Numeric values are persisted as tinyint and must match the SQL reference.
public enum UserRole : byte { Admin = 1, User = 2 }
public enum ProgrammeStatus : byte { Draft = 1, Upcoming = 2, Ongoing = 3, Completed = 4, Cancelled = 5 }
public enum RegistrationStatus : byte { Pending = 1, Approved = 2, Rejected = 3, Cancelled = 4 }
public enum ProgrammeUpdateType : byte { Progress = 1, Result = 2 }
public enum DonationStatus : byte { Pending = 1, Paid = 2, Cancelled = 3, Expired = 4 }
public enum PaymentStatus : byte { Created = 1, Processing = 2, Succeeded = 3, Failed = 4, Cancelled = 5 }
public enum SupportQueryStatus : byte { Open = 1, InProgress = 2, Resolved = 3, Closed = 4 }
public enum InvitationSendStatus : byte { Pending = 1, Sending = 2, Sent = 3, Failed = 4 }
