using System.Text.Json.Serialization;

namespace GiveAid.Api.Entities;

public sealed class GalleryImage
{
    public int Id { get; set; }
    public int? ProgrammeId { get; set; }
    public int? ProgrammeUpdateId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? Caption { get; set; }
    public int DisplayOrder { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    [JsonIgnore]
    public ProgrammeUpdate? ProgrammeUpdate { get; set; }

    [JsonIgnore]
    public Programme? Programme { get; set; }
}
