using System.Text.Json.Serialization;

namespace GiveAid.Api.Entities;

public sealed class QueryReply
{
    public int Id { get; set; }
    public int QueryId { get; set; }
    public int SenderUserId { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }

    [JsonIgnore]
    public SupportQuery Query { get; set; } = null!;

    [JsonIgnore]
    public User SenderUser { get; set; } = null!;
}
