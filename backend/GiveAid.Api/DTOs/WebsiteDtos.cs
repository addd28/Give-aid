using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GiveAid.Api.DTOs;

public sealed record PublicStatisticsResponse(
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal TotalDonations,
    int ActiveCampaigns, int NgoPartners, int CompletedProjects, string Currency);

public sealed class PublicDonationQuery : IValidatableObject
{
    [Range(1, 1000000)] public int Page { get; init; } = 1;
    [Range(1, 50)] public int PageSize { get; init; } = 12;
    [StringLength(100)] public string? Search { get; init; }
    public bool? Anonymous { get; init; }
    public decimal? MinAmount { get; init; }
    public decimal? MaxAmount { get; init; }
    public DateOnly? FromDate { get; init; }
    public DateOnly? ToDate { get; init; }
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        foreach (var (name, amount) in new[] { (nameof(MinAmount), MinAmount), (nameof(MaxAmount), MaxAmount) })
            if (amount is {} value && (value < 0 || value > 9999999999999999.99m || decimal.Round(value, 2) != value))
                yield return new("Amount filters must be non-negative decimal(18,2) values.", [name]);
        if (MinAmount > MaxAmount) yield return new("Maximum amount must not be less than minimum amount.", [nameof(MaxAmount)]);
        if (FromDate > ToDate) yield return new("To date must not precede from date.", [nameof(ToDate)]);
    }
}

// Deliberately excludes private contact data, internal identifiers, messages and payment metadata.
public sealed record PublicDonationResponse(string DonorName, bool IsAnonymous,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Amount,
    string Currency, DateTime? PaidAtUtc);

public sealed class ProgrammeQuery
{
    [Range(1, 1000000)] public int Page { get; init; } = 1;
    [Range(1, 50)] public int PageSize { get; init; } = 12;
    [StringLength(100)] public string? Search { get; init; }
    [Range(1, int.MaxValue)] public int? NgoId { get; init; }
    [Range(1, int.MaxValue)] public int? CauseId { get; init; }
    [RegularExpression("^(Draft|Upcoming|Ongoing|Completed|Cancelled)$")] public string? Status { get; init; }
    public bool? AcceptsDonations { get; init; }
    public bool IncludeCampaignSandboxTests { get; init; }
    [RegularExpression("^(soonest|newest|ending-soon|most-funded)$")] public string Sort { get; init; } = "soonest";
}

public sealed class VersionRequest
{
    [Required, StringLength(12, MinimumLength = 12)] public string RowVersion { get; init; } = "";
}

public class ProgrammeRequest : IValidatableObject
{
    [Range(1, int.MaxValue)] public int NgoId { get; init; }
    [Range(1, int.MaxValue)] public int CauseId { get; init; }
    [Required, StringLength(200)] public string Title { get; init; } = "";
    [Required, StringLength(220), RegularExpression(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    public string Slug { get; init; } = "";
    [Required, StringLength(30000)] public string Description { get; init; } = "";
    [StringLength(1000)] public string? Summary { get; init; }
    [StringLength(150000)] public string? BodyHtml { get; init; }
    [StringLength(30000)] public string? BudgetPlanJson { get; init; }
    [StringLength(500), ProgrammeCoverUrl] public string? CoverImageUrl { get; init; }
    [StringLength(300)] public string? Location { get; init; }
    public DateTime StartsAtUtc { get; init; }
    public DateTime EndsAtUtc { get; init; }
    [Required, RegularExpression("^(Draft|Upcoming|Ongoing|Completed|Cancelled)$")]
    public string Status { get; init; } = "Draft";
    public bool AcceptsDonations { get; init; }
    public DateTime? DonationOpensAtUtc { get; init; }
    public DateTime? DonationClosesAtUtc { get; init; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal? TargetAmount { get; init; }
    [Required, RegularExpression("^(VND|USD)$")] public string Currency { get; init; } = "USD";
    [StringLength(12, MinimumLength = 12)] public string? RowVersion { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (StartsAtUtc.Kind != DateTimeKind.Utc || EndsAtUtc.Kind != DateTimeKind.Utc || StartsAtUtc.Year < 1900 || EndsAtUtc < StartsAtUtc)
            yield return new("Activity dates must use UTC with a Z suffix, and the end date cannot precede the start date.", [nameof(EndsAtUtc)]);
        if (DonationOpensAtUtc.HasValue != DonationClosesAtUtc.HasValue ||
            DonationOpensAtUtc is { Kind: not DateTimeKind.Utc } || DonationClosesAtUtc is { Kind: not DateTimeKind.Utc } ||
            DonationClosesAtUtc?.Ticks / TimeSpan.TicksPerMillisecond <= DonationOpensAtUtc?.Ticks / TimeSpan.TicksPerMillisecond)
            yield return new("Provide both fundraising dates in UTC, with the closing date after the opening date.", [nameof(DonationClosesAtUtc)]);
        if (TargetAmount is { } target && (target <= 0 || target > 9999999999999999.99m || decimal.Round(target, 2) != target))
            yield return new("Fundraising Goal must be positive, have no more than two decimal places, and fit decimal(18,2).", [nameof(TargetAmount)]);
        if (AcceptsDonations && (TargetAmount is null || DonationOpensAtUtc is null || DonationClosesAtUtc is null || Status == "Cancelled"))
            yield return new("Accepting donations requires a valid fundraising goal and donation period for a campaign that has not been canceled.", [nameof(AcceptsDonations)]);
    }
}

public sealed class ProgrammeWithCoverRequest : ProgrammeRequest
{
    public IFormFile? CoverFile { get; init; }
}

public sealed record ProgrammeResponse(int Id, int NgoId, string NgoName, int CauseId, string CauseName,
    string Title, string Slug, string Description, string? CoverImageUrl, string? Location,
    DateTime StartsAtUtc, DateTime EndsAtUtc, string Status, bool AcceptsDonations,
    DateTime? DonationOpensAtUtc, DateTime? DonationClosesAtUtc,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal? TargetAmount,
    string Currency,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal RaisedAmount,
    int DonorCount, string RowVersion, int SuccessfulDonationCount = 0, string NgoSlug = "", int? PaymentRecipientId = null,
    string? Summary = null, string? BodyHtml = null, bool CollectOnBehalf = false, string? BudgetPlanJson = null);

public sealed class ProgrammeUpdateRequest
{
    [Required, StringLength(200)] public string Title { get; init; } = "";
    [Required, StringLength(30000)] public string Content { get; init; } = "";
    [Required, RegularExpression("^(Progress|Result)$")] public string UpdateType { get; init; } = "Progress";
    public bool IsPublished { get; init; }
    [StringLength(12, MinimumLength = 12)] public string? RowVersion { get; init; }
}
public sealed record ProgrammeUpdateResponse(int Id, int ProgrammeId, string Title, string Content,
    string UpdateType, bool IsPublished, DateTime? PublishedAtUtc, DateTime CreatedAtUtc, string RowVersion);

public sealed class ContentPageRequest
{
    [Required, StringLength(160), RegularExpression(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")] public string Slug { get; init; } = "";
    [Required, StringLength(200)] public string Title { get; init; } = "";
    [Required, StringLength(50000)] public string Body { get; init; } = "";
    public bool IsPublished { get; init; }
    [StringLength(12, MinimumLength = 12)] public string? RowVersion { get; init; }
}
public sealed record PageSummary(int Id, string Slug, string Title, bool IsPublished, DateTime? PublishedAtUtc, string RowVersion);
public sealed record ContentPageResponse(int Id, string Slug, string Title, string Body, bool IsPublished, DateTime? PublishedAtUtc, string RowVersion);

public sealed class PartnerRequest
{
    [EmailAddress, StringLength(254)] public string? ContactEmail { get; init; }
    [Required, StringLength(150)] public string Name { get; init; } = "";
    [StringLength(500), SafeUrl] public string? LogoUrl { get; init; }
    [StringLength(500), SafeUrl] public string? WebsiteUrl { get; init; }
    [StringLength(1000)] public string? Description { get; init; }
    [Range(0, int.MaxValue)] public int DisplayOrder { get; init; }
    public bool IsActive { get; init; } = true;
}
public sealed record PartnerResponse(int Id, string Name, string? LogoUrl, string? WebsiteUrl, string? Description, int DisplayOrder, bool IsActive, string? ContactEmail = null);

public sealed class TeamMemberRequest
{
    [Required, StringLength(150)] public string FullName { get; init; } = "";
    [Required, StringLength(100)] public string Position { get; init; } = "";
    [StringLength(2000)] public string? Bio { get; init; }
    [StringLength(500), SafeUrl] public string? PhotoUrl { get; init; }
    [Range(0, int.MaxValue)] public int DisplayOrder { get; init; }
    public bool IsActive { get; init; } = true;
}
public sealed record TeamMemberResponse(int Id, string FullName, string Position, string? Bio, string? PhotoUrl, int DisplayOrder, bool IsActive);

public sealed class SiteSettingsRequest
{
    [Required, StringLength(150)] public string SiteName { get; init; } = "";
    [StringLength(500), SafeUrl] public string? LogoUrl { get; init; }
    [Required, EmailAddress, StringLength(254)] public string ContactEmail { get; init; } = "";
    [StringLength(25), RegularExpression(@"^[0-9+(). \-]*$")] public string? Phone { get; init; }
    [StringLength(300)] public string? Address { get; init; }
    [StringLength(2000)] public string? ContactContent { get; init; }
    [Required, RegularExpression("^(VND|USD)$")] public string DefaultCurrency { get; init; } = "USD";
    [StringLength(12, MinimumLength = 12)] public string? RowVersion { get; init; }
}
public sealed record SiteSettingsResponse(string SiteName, string? LogoUrl, string ContactEmail, string? Phone,
    string? Address, string? ContactContent, string DefaultCurrency, string RowVersion);
