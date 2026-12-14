using System.Text.Json.Serialization;

namespace GiveAid.Api.Entities;

public sealed class Invitation
{
    public int Id { get; set; }
    public int SenderUserId { get; set; }
    public string RecipientEmail { get; set; } = string.Empty;
    public int? ProgrammeId { get; set; }
    public string? Message { get; set; }
    public InvitationSendStatus SendStatus { get; set; } = InvitationSendStatus.Pending;
    public int AttemptCount { get; set; }
    public string? LastError { get; set; }
    public DateTime? NextAttemptAtUtc { get; set; }
    public DateTime? SentAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    [JsonIgnore]
    public User SenderUser { get; set; } = null!;

    [JsonIgnore]
    public Programme? Programme { get; set; }
}
