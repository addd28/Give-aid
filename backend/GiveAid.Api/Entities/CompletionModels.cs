namespace GiveAid.Api.Entities;

// Configuration keys refer to backend secrets; credentials never belong in application data.
public sealed class PaymentRecipient
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string ConfigurationKey { get; set; } = "";
    public string MerchantId { get; set; } = "";
    public int? NgoId { get; set; }
    public bool IsGiveAid { get; set; }
    public bool IsApproved { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
public sealed class CampaignPartner
{
    public int ProgrammeId { get; set; }
    public int PartnerId { get; set; }
    public string Role { get; set; } = "";
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsConfirmed { get; set; }
    public bool LogoUseApproved { get; set; }
    public string Evidence { get; set; } = "";
    public Partner Partner { get; set; } = null!;
}
public sealed class FundEntry
{
    public int Id { get; set; }
    public int? ProgrammeId { get; set; } // null = Give-AID's separate ledger
    public string Kind { get; set; } = "Expense";
    public DateTime OccurredAtUtc { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string ReportedBy { get; set; } = "";
    public string? Outcome { get; set; }
    public string? ReviewStage { get; set; }
    public string? CorrectionReason { get; set; }
    public int? ReconciledByUserId { get; set; }
    public DateTime? ReconciledAtUtc { get; set; }
    public int? PublishedByUserId { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    public bool IsReconciled { get; set; }
    public bool IsPublished { get; set; }
    public string? DocumentKey { get; set; }
    public string? PublicDocumentKey { get; set; }
    public bool DocumentPublicApproved { get; set; }
    public int UpdatedByUserId { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
public sealed class VolunteerOpportunity
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Requirements { get; set; } = "";
    public string Location { get; set; } = "";
    public string TimeCommitment { get; set; } = "";
    public DateTime DeadlineUtc { get; set; }
    public int? ProgrammeId { get; set; }
    public string Status { get; set; } = "Draft";
    public int UpdatedByUserId { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
public sealed class VolunteerApplication
{
    public int Id { get; set; }
    public int OpportunityId { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Motivation { get; set; } = "";
    public string CvKey { get; set; } = "";
    public string Status { get; set; } = "Submitted";
    public string InternalNotes { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public int? ReviewedByUserId { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public VolunteerOpportunity Opportunity { get; set; } = null!;
}
public sealed class InterviewSchedule
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public int? DurationMinutes { get; set; }
    public bool IsCancelled { get; set; }
    public string Mode { get; set; } = "Online";
    public string Location { get; set; } = "";
    public string Contact { get; set; } = "";
    public string Instructions { get; set; } = "";
    public int Revision { get; set; } = 1;
    public string EmailStatus { get; set; } = "Pending";
    public DateTime? EmailLeaseUntilUtc { get; set; }
    public string? EmailError { get; set; }
    public DateTime? SentAtUtc { get; set; }
    public int UpdatedByUserId { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
