using System.ComponentModel.DataAnnotations;

namespace GiveAid.Api.DTOs;

public sealed class PostRequest
{
    public int? ProgrammeId { get; init; }
    [Required, RegularExpression("^(Article|CampaignUpdate|VolunteerOpening)$")] public string Kind { get; init; } = "Article";
    [Required, StringLength(150)] public string Title { get; init; } = "";
    [StringLength(300)] public string Summary { get; init; } = "";
    [StringLength(100_000)] public string BodyHtml { get; init; } = "";
    [StringLength(500)] public string? CoverImageUrl { get; init; }
    [Range(1, 10_000)] public int? Openings { get; init; }
    [StringLength(5000)] public string Requirements { get; init; } = "";
    [StringLength(300)] public string Location { get; init; } = "";
    [StringLength(300)] public string TimeCommitment { get; init; } = "";
    [StringLength(2000)] public string Benefits { get; init; } = "";
    public DateTimeOffset? Deadline { get; init; }
    public IReadOnlyList<int>? PartnerIds { get; init; }
    public FundAllocationPlan? BudgetPlan { get; init; }
    public bool Publish { get; init; }
    public string? RowVersion { get; init; }
}

public sealed record PostPartnerResponse(int Id, string Name, string? LogoUrl, string? WebsiteUrl, string? Description);

public sealed record PostContent(string Title, string Summary, string BodyHtml, string? CoverImageUrl,
    int? Openings, string Requirements, string Location, string TimeCommitment, string Benefits, DateTimeOffset? Deadline,
    IReadOnlyList<int>? PartnerIds = null, FundAllocationPlan? BudgetPlan = null);

public sealed record PostResponse(int Id, int? ProgrammeId, string? ProgrammeTitle, string? ProgrammeSlug, string Kind,
    PostContent Content, string PublicPath, int? OpeningId, bool CanApply, DateTime? PublishedAtUtc, bool HasUnpublishedChanges, string? RowVersion,
    IReadOnlyList<PostPartnerResponse>? Partners = null);
