using System.ComponentModel.DataAnnotations;

namespace GiveAid.Api.DTOs;

public sealed class PageQuery
{
    [Range(1, 1000000)] public int Page { get; init; } = 1;
    [Range(1, 50)] public int PageSize { get; init; } = 12;
    [StringLength(100)] public string? Search { get; init; }
}

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);

[AttributeUsage(AttributeTargets.Property)]
public sealed class SafeUrlAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is null || value is string text &&
        (string.IsNullOrEmpty(text) || Uri.TryCreate(text, UriKind.Absolute, out var uri) &&
            uri.Scheme is "http" or "https" && string.IsNullOrEmpty(uri.UserInfo));
    public SafeUrlAttribute() => ErrorMessage = "Enter a valid HTTP or HTTPS URL.";
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class ProgrammeCoverUrlAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => new SafeUrlAttribute().IsValid(value) ||
        value is string text && System.Text.RegularExpressions.Regex.IsMatch(text, @"\A/api/media/[a-f0-9]{32}\.(png|jpg)\z");
    public ProgrammeCoverUrlAttribute() => ErrorMessage = "Use an HTTP or HTTPS cover image URL or an image uploaded to this campaign.";
}

public sealed class NgoRequest
{
    [Required, StringLength(150)] public string Name { get; init; } = "";
    [Required, StringLength(160), RegularExpression(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    public string Slug { get; init; } = "";
    [StringLength(10000)] public string? Description { get; init; }
    [StringLength(500), SafeUrl] public string? LogoUrl { get; init; }
    [StringLength(254), EmailAddress] public string? Email { get; init; }
    [StringLength(25), RegularExpression(@"^[0-9+(). \-]*$")] public string? Phone { get; init; }
    [StringLength(300)] public string? Address { get; init; }
    [StringLength(500), SafeUrl] public string? WebsiteUrl { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed class CauseRequest
{
    [Required, StringLength(100)] public string Name { get; init; } = "";
    [Required, StringLength(120), RegularExpression(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    public string Slug { get; init; } = "";
    [StringLength(1000)] public string? Description { get; init; }
    [StringLength(500), SafeUrl] public string? ImageUrl { get; init; }
    [Range(0, int.MaxValue)] public int DisplayOrder { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed record NgoResponse(int Id, string Name, string Slug, string? Description, string? LogoUrl,
    string? Email, string? Phone, string? Address, string? WebsiteUrl, bool IsActive);
public sealed record CauseResponse(int Id, string Name, string Slug, string? Description,
    string? ImageUrl, int DisplayOrder, bool IsActive);
public sealed record NgoProgrammeResponse(int Id, string Title, string Slug, string CauseName,
    DateTime StartsAtUtc, DateTime EndsAtUtc, string Status);
