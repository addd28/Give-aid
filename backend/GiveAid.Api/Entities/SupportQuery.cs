using System.Text.Json.Serialization;

namespace GiveAid.Api.Entities;

public sealed class SupportQuery
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public SupportQueryStatus Status { get; set; } = SupportQueryStatus.Open;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];

    [JsonIgnore]
    public User User { get; set; } = null!;
}
