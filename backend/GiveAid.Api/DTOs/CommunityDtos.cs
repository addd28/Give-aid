using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GiveAid.Api.DTOs;

public class CommunityQuery
{
    [Range(1, 1000000)] public int Page { get; init; } = 1;
    [Range(1, 50)] public int PageSize { get; init; } = 12;
    [StringLength(100)] public string? Search { get; init; }
}
public sealed class RegistrationQuery : CommunityQuery
{
    [Range(1, int.MaxValue)] public int? ProgrammeId { get; init; }
    [RegularExpression("^(Pending|Approved|Rejected|Cancelled)$")] public string? Status { get; init; }
}
public sealed class SupportQueryFilter : CommunityQuery
{
    [RegularExpression("^(Open|InProgress|Resolved|Closed)$")] public string? Status { get; init; }
}
public sealed class InvitationQuery : CommunityQuery
{
    [RegularExpression("^(Pending|Sending|Sent|Failed)$")] public string? Status { get; init; }
}
public sealed class GalleryQuery : CommunityQuery
{
    [Range(1, int.MaxValue)] public int? ProgrammeId { get; init; }
    [Range(1, int.MaxValue)] public int? ProgrammeUpdateId { get; init; }
}
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class RegistrationRequest
{
    [Range(1, int.MaxValue)] public int ProgrammeId { get; init; }
    [StringLength(500)] public string? Message { get; init; }
    [StringLength(12, MinimumLength = 12)] public string? RowVersion { get; init; }
}
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class RegistrationReviewRequest
{
    [Required, RegularExpression("^(Approved|Rejected)$")] public string Status { get; init; } = "";
    [Required, StringLength(12, MinimumLength = 12)] public string RowVersion { get; init; } = "";
}
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CommunityVersionRequest
{
    [Required, StringLength(12, MinimumLength = 12)] public string RowVersion { get; init; } = "";
}
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CommunityActionRequest;
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class QueryCreateRequest
{
    [Required, StringLength(200)] public string Subject { get; init; } = "";
    [Required, StringLength(4000)] public string Content { get; init; } = "";
}
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class QueryReplyRequest
{
    [Required, StringLength(4000)] public string Content { get; init; } = "";
    [Required, StringLength(12, MinimumLength = 12)] public string RowVersion { get; init; } = "";
}
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class QueryStatusRequest
{
    [Required, RegularExpression("^(Open|InProgress|Resolved|Closed)$")] public string Status { get; init; } = "";
    [Required, StringLength(12, MinimumLength = 12)] public string RowVersion { get; init; } = "";
}
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class InvitationCreateRequest
{
    [Required, StringLength(254), EmailAddress] public string RecipientEmail { get; init; } = "";
    [Range(1, int.MaxValue)] public int? ProgrammeId { get; init; }
    [StringLength(1000)] public string? Message { get; init; }
}
public sealed class GalleryUploadRequest : IValidatableObject
{
    [Range(1, int.MaxValue)] public int? ProgrammeId { get; init; }
    [Range(1, int.MaxValue)] public int? ProgrammeUpdateId { get; init; }
    [Required] public IFormFile File { get; init; } = null!;
    [StringLength(300)] public string? Caption { get; init; }
    [Range(0, int.MaxValue)] public int DisplayOrder { get; init; }
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (ProgrammeId.HasValue == ProgrammeUpdateId.HasValue)
            yield return new("Assign the image to exactly one campaign or campaign update.", [nameof(ProgrammeId)]);
    }
}
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class GalleryEditRequest
{
    [StringLength(300)] public string? Caption { get; init; }
    [Range(0, int.MaxValue)] public int DisplayOrder { get; init; }
}
public sealed record RegistrationResponse(int Id, int ProgrammeId, string ProgrammeTitle, string ProgrammeSlug,
    int UserId, string UserName, string UserEmail, string? Message, string Status, DateTime RegisteredAtUtc,
    DateTime? ReviewedAtUtc, string? ReviewerName, string RowVersion, bool CanCancel, bool CanReapply,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? UserPhone = null);
public sealed record RegistrationSummary(int Total, int Pending, int Approved, int Rejected, int Cancelled);
public sealed record AdminRegistrationPageResponse(IReadOnlyList<RegistrationResponse> Items, int TotalCount,
    int Page, int PageSize, RegistrationSummary Summary);
public sealed record QueryResponse(int Id, int UserId, string UserName, string Subject, string Content, string Status,
    DateTime CreatedAtUtc, DateTime? UpdatedAtUtc, string RowVersion,
    string? LastReplyPreview = null, DateTime? LastReplyAtUtc = null, bool? LastReplyIsAdmin = null);
public sealed record ReplyResponse(int Id, int QueryId, int SenderUserId, string SenderName, bool IsAdmin,
    string Content, DateTime CreatedAtUtc);
public sealed record InvitationResponse(int Id, int SenderUserId, string SenderName, string RecipientEmail,
    int? ProgrammeId, string? ProgrammeTitle, string? Message, string SendStatus, int AttemptCount,
    string? LastError, DateTime? NextAttemptAtUtc, DateTime? SentAtUtc, DateTime CreatedAtUtc, bool CanRetry);
public sealed record InvitationSettingsResponse(int MaxPerHour, int ResendCooldownMinutes, int MaxAttempts,
    bool DeliveryAvailable, string DeliveryNotice);
public sealed record GalleryResponse(int Id, int? ProgrammeId, int? ProgrammeUpdateId, string ProgrammeTitle,
    string? UpdateTitle, string ImageUrl, string? Caption, int DisplayOrder, DateTime CreatedAtUtc);
