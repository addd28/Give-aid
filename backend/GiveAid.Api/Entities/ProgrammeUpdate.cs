using System.Text.Json.Serialization;

namespace GiveAid.Api.Entities;

public sealed class ProgrammeUpdate
{
    public int Id { get; set; }
    public int ProgrammeId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public ProgrammeUpdateType UpdateType { get; set; } = ProgrammeUpdateType.Progress;
    public bool IsPublished { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    public int CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];

    [JsonIgnore]
    public Programme Programme { get; set; } = null!;

    [JsonIgnore]
    public User CreatedByUser { get; set; } = null!;
}
