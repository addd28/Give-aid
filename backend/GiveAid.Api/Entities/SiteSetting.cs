using System.Text.Json.Serialization;

namespace GiveAid.Api.Entities;

public sealed class SiteSetting
{
    public byte Id { get; set; } = 1;
    public string SiteName { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public string ContactEmail { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? ContactContent { get; set; }
    public string DefaultCurrency { get; set; } = "VND";
    public DateTime UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
