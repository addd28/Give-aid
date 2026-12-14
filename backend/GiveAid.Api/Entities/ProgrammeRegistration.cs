using System.Text.Json.Serialization;

namespace GiveAid.Api.Entities;

public sealed class ProgrammeRegistration
{
    public int Id { get; set; }
    public int ProgrammeId { get; set; }
    public int UserId { get; set; }
    public string? Message { get; set; }
    public RegistrationStatus Status { get; set; } = RegistrationStatus.Pending;
    public int? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public DateTime RegisteredAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];

    [JsonIgnore]
    public User User { get; set; } = null!;

    [JsonIgnore]
    public User? ReviewedByUser { get; set; }

    [JsonIgnore]
    public Programme Programme { get; set; } = null!;
}
