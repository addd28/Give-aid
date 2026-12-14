using System.Text.Json.Serialization;

namespace GiveAid.Api.Entities;

public sealed class Programme
{
    public int Id { get; set; }
    public int NgoId { get; set; }
    public int CauseId { get; set; }
    public int? PaymentRecipientId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string? BodyHtml { get; set; }
    public string? BudgetPlanJson { get; set; }
    public string? CoverImageUrl { get; set; }
    public string? Location { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public ProgrammeStatus Status { get; set; } = ProgrammeStatus.Draft;
    public bool AcceptsDonations { get; set; }
    public DateTime? DonationOpensAtUtc { get; set; }
    public DateTime? DonationClosesAtUtc { get; set; }
    public decimal? TargetAmount { get; set; }
    public string Currency { get; set; } = "VND";
    public bool CollectOnBehalf { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];

    [JsonIgnore]
    public Ngo Ngo { get; set; } = null!;

    [JsonIgnore]
    public Cause Cause { get; set; } = null!;
}
