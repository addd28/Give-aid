namespace GiveAid.Api.Entities;

[Flags]
public enum ProjectPermission { Content = 1, Recruitment = 2, Finance = 4, Payments = 8 }

public sealed class ProjectAdminGrant
{
    public int UserId { get; set; }
    public int ProgrammeId { get; set; }
    public ProjectPermission Permissions { get; set; }
}

public sealed class EditorialPost
{
    public int Id { get; set; }
    public int? ProgrammeId { get; set; }
    public int? OpeningId { get; set; }
    public string Kind { get; set; } = "Article";
    public string DraftJson { get; set; } = "";
    public string? PublishedJson { get; set; }
    public string PublishedTitle { get; set; } = "";
    public DateTime? PublishedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public bool HasUnpublishedChanges { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class PaymentAdjustment
{
    public long Id { get; set; }
    public long PaymentTransactionId { get; set; }
    public PaymentTransaction PaymentTransaction { get; set; } = null!;
    public string ProviderReference { get; set; } = "";
    public string Kind { get; set; } = "Refund";
    public string Currency { get; set; } = "USD";
    public decimal Amount { get; set; }
    public DateTime OccurredAtUtc { get; set; }
}

public sealed class FundEntryRevision
{
    public long Id { get; set; }
    public int FundEntryId { get; set; }
    public int UpdatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string Reason { get; set; } = "";
    public string PreviousJson { get; set; } = "";
}

public sealed class ApplicationReviewEvent
{
    public long Id { get; set; }
    public int ApplicationId { get; set; }
    public int UpdatedByUserId { get; set; }
    public string Status { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class InterviewNotification
{
    public long Id { get; set; }
    public int ApplicationId { get; set; }
    public int Revision { get; set; }
    public string Kind { get; set; } = "Invitation";
    public string Status { get; set; } = "Pending";
    public DateTime? LeaseUntilUtc { get; set; }
    public string? ProviderMessageId { get; set; }
}

public sealed class GmailConnection
{
    public int Id { get; set; }
    public string Mailbox { get; set; } = "";
    public string ProtectedRefreshToken { get; set; } = "";
    public DateTime ConnectedAtUtc { get; set; }
    public string? PendingStateHash { get; set; }
    public DateTime? PendingStateExpiresAtUtc { get; set; }
}
