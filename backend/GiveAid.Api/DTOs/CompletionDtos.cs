using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GiveAid.Api.DTOs;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class RecipientRequest
{
    [Required, StringLength(150)] public string Name { get; init; } = "";
    [Required, RegularExpression("^[A-Za-z][A-Za-z0-9_-]{0,63}$")] public string ConfigurationKey { get; init; } = "";
    [Required, RegularExpression("^[A-Za-z0-9]{5,128}$")] public string MerchantId { get; init; } = "";
    public int? NgoId { get; init; }
    public bool IsGiveAid { get; init; }
    public bool IsApproved { get; init; }
    public string? RowVersion { get; init; }
}
public sealed record RecipientResponse(int Id, string Name, string ConfigurationKey, string MerchantId, int? NgoId, bool IsGiveAid, bool IsApproved, bool Configured, string RowVersion, bool CardFieldsEnabled, string? ConfigurationIssue);
public sealed record CheckoutInfo(string TargetName, string RecipientName, string? Purpose, bool CanPay, string? Issue, string? ClientId, string? MerchantId, string Currency = "USD", bool CardFieldsEnabled = false, string? OrganizationName = null, bool CollectOnBehalf = false, bool IsCampaignSandboxTest = false);
public sealed class RecipientAssignment { [Range(1, int.MaxValue)] public int RecipientId { get; init; } [Required] public string RowVersion { get; init; } = ""; public bool CollectOnBehalf { get; init; } }
public sealed class SponsorRequest
{
    [Range(1, int.MaxValue)] public int PartnerId { get; init; }
    [Required, StringLength(100)] public string Role { get; init; } = "";
    [StringLength(1000)] public string? Description { get; init; }
    [Range(0, 10000)] public int DisplayOrder { get; init; }
    public bool IsConfirmed { get; init; }
    public bool LogoUseApproved { get; init; }
    [StringLength(2000)] public string Evidence { get; init; } = "";
}
public sealed record SponsorResponse(int PartnerId, string Name, string? LogoUrl, string? WebsiteUrl, string Role, string? Description, int DisplayOrder, bool IsConfirmed, bool LogoUseApproved, string? Evidence, string? ContactEmail = null);
public sealed class FundEntryRequest : IValidatableObject
{
    public int? ProgrammeId { get; init; }
    [Required, RegularExpression("^(Expense|CampaignUpdate|Transfer)$")] public string Kind { get; init; } = "Expense";
    public DateTime OccurredAtUtc { get; init; }
    [Required, StringLength(200)] public string Title { get; init; } = "";
    [Required, StringLength(10000)] public string Description { get; init; } = "";
    [StringLength(2000)] public string? Outcome { get; init; }
    [StringLength(1000)] public string? CorrectionReason { get; init; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal Amount { get; init; }
    [Required, RegularExpression("^(USD|VND)$")] public string Currency { get; init; } = "USD";
    [Required, StringLength(200)] public string ReportedBy { get; init; } = "";
    public bool IsReconciled { get; init; }
    public bool IsPublished { get; init; }
    public bool DocumentPublicApproved { get; init; }
    public string? RowVersion { get; init; }
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (OccurredAtUtc.Kind != DateTimeKind.Utc || OccurredAtUtc.Year < 2000 || OccurredAtUtc > DateTime.UtcNow)
            yield return new("The report date must be a valid UTC date and cannot be in the future.", [nameof(OccurredAtUtc)]);
        if (Kind != "CampaignUpdate" ? !CreateDonationRequest.ValidAmount(Amount) : Amount != 0)
            yield return new("Expenses require a positive amount; progress updates require an amount of zero.", [nameof(Amount)]);
        if (IsPublished && !IsReconciled) yield return new("Reconcile this entry before publishing it.", [nameof(IsReconciled)]);
    }
}
public sealed record FundEntryResponse(int Id, int? ProgrammeId, string Kind, DateTime OccurredAtUtc, string Title, string Description,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Amount, string Currency, string ReportedBy, bool IsReconciled, bool IsPublished,
    bool HasDocument, bool DocumentPublicApproved, int? UpdatedByUserId, DateTime UpdatedAtUtc, string? RowVersion,
    string? Outcome = null, string? ReviewStage = null, string? CorrectionReason = null,
    int? ReconciledByUserId = null, DateTime? ReconciledAtUtc = null, int? PublishedByUserId = null, DateTime? PublishedAtUtc = null,
    bool HasPublicDocument = false, IReadOnlyList<FundActivityPhoto>? Photos = null, string? DetailsUrl = null);
public sealed record FundActivityPhoto(string ImageUrl, string? Caption);
public sealed class FundTransitionRequest
{
    [Required, RegularExpression("^(Submit|Reconcile|Publish|Return|ApproveEvidence)$")] public string Action { get; init; } = "";
    [Required] public string RowVersion { get; init; } = "";
    [StringLength(1000)] public string? Reason { get; init; }
}
public sealed record FundAllocationItem(
    string Title,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] decimal Percentage,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Amount,
    string? Phase = null,
    string? Description = null);

public sealed record FundAllocationPlan(
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal TotalBudget,
    string Currency,
    string? Summary,
    IReadOnlyList<FundAllocationItem> Items);

public sealed record FundReport(string Currency, string Received, string? Fees, string Spent, string Remaining, DateTime AsOfUtc,
    string Source, IReadOnlyList<FundEntryResponse> Timeline, bool FeesIncomplete, bool ContainsSandboxPayments, string Refunds = "0.00", string Transfers = "0.00", DateTime? UpdatedAtUtc = null,
    FundAllocationPlan? BudgetPlan = null);
public sealed class OpportunityRequest
{
    [Required, StringLength(200)] public string Title { get; init; } = "";
    [Required, StringLength(10000)] public string Description { get; init; } = "";
    [Required, StringLength(5000)] public string Requirements { get; init; } = "";
    [Required, StringLength(300)] public string Location { get; init; } = "";
    [Required, StringLength(300)] public string TimeCommitment { get; init; } = "";
    public DateTime DeadlineUtc { get; init; }
    public int? ProgrammeId { get; init; }
    [Required, RegularExpression("^(Draft|Published|Closed)$")] public string Status { get; init; } = "Draft";
    public string? RowVersion { get; init; }
}
public sealed class ApplicationRequest
{
    [Required, StringLength(150)] public string FullName { get; init; } = "";
    [Required, EmailAddress, StringLength(254)] public string Email { get; init; } = "";
    [Required, StringLength(25), RegularExpression(@"^[0-9+(). \-]+$")] public string Phone { get; init; } = "";
    [Required, StringLength(4000)] public string Motivation { get; init; } = "";
    [Required] public IFormFile Cv { get; init; } = null!;
}
public sealed class ApplicationReviewRequest
{
    [Required, RegularExpression("^(Submitted|Screened|Accepted|Rejected|InterviewScheduled)$")] public string Status { get; init; } = "";
    [StringLength(5000)] public string InternalNotes { get; init; } = "";
    [Required] public string RowVersion { get; init; } = "";
}
public sealed class InterviewRequest
{
    // Browser submits an explicit +07:00 offset; no dependence on the server time zone.
    public DateTimeOffset StartsAt { get; init; }
    [Range(5, 480)] public int? DurationMinutes { get; init; }
    [Required, RegularExpression("^(Online|InPerson)$")] public string Mode { get; init; } = "Online";
    [Required, StringLength(500)] public string Location { get; init; } = "";
    [Required, StringLength(300)] public string Contact { get; init; } = "";
    [StringLength(4000)] public string Instructions { get; init; } = "";
    [Required] public string ApplicationRowVersion { get; init; } = "";
    public string? RowVersion { get; init; }
}
public sealed record OpportunityResponse(int Id, string Title, string Description, string Requirements, string Location, string TimeCommitment,
    DateTime DeadlineUtc, int? ProgrammeId, string Status, bool CanApply, string? RowVersion);
public sealed record InterviewResponse(int Id, DateTime StartsAtUtc, string TimeZone, string Mode, string Location, string Contact,
    string Instructions, int Revision, string EmailStatus, string? EmailError, DateTime? SentAtUtc, string? RowVersion,
    int? DurationMinutes = null, bool IsCancelled = false);
public sealed class InterviewCancelRequest
{
    [Required] public string ApplicationRowVersion { get; init; } = "";
    [Required] public string RowVersion { get; init; } = "";
}
public sealed record ApplicationResponse(int Id, int OpportunityId, string Position, int UserId, string FullName, string Email, string Phone,
    string Motivation, string Status, string? InternalNotes, DateTime CreatedAtUtc, DateTime UpdatedAtUtc, string RowVersion, InterviewResponse? Interview);
