using System.Text.Json.Serialization;

namespace GiveAid.Api.Entities;

public sealed class Donation
{
    public long Id { get; set; }
    public string DonationCode { get; set; } = null!;
    public int? UserId { get; set; }
    public string DonorName { get; set; } = null!;
    public string DonorEmail { get; set; } = null!;
    [JsonIgnore] public string? GuestCheckoutHash { get; set; }
    [JsonIgnore] public string? GuestAccessTokenHash { get; set; }
    public DateTime? GuestAccessExpiresAtUtc { get; set; }
    public string? ReceiptEmailStatus { get; set; }
    public DateTime? ReceiptEmailSentAtUtc { get; set; }
    [JsonIgnore] public DateTime? ReceiptEmailLeaseUntilUtc { get; set; }
    public int? ProgrammeId { get; set; }
    public int? GeneralCauseId { get; set; }
    public bool IsGiveAidSupport { get; set; }
    public bool IsCampaignSandboxTest { get; set; }
    public string? RecipientName { get; set; }
    public string? RecipientConfigurationKey { get; set; }
    public string? RecipientMerchantId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public string? Message { get; set; }
    public bool IsAnonymous { get; set; }
    public DonationStatus Status { get; set; } = DonationStatus.Pending;
    public string IdempotencyKey { get; set; } = string.Empty;
    public string RequestHash { get; set; } = string.Empty;
    public DateTime? ExpiresAtUtc { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];

    [JsonIgnore]
    public Cause? GeneralCause { get; set; }

    [JsonIgnore]
    public Programme? Programme { get; set; }

    [JsonIgnore]
    public User? User { get; set; }
}
