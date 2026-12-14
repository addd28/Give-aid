using System.Text.Json.Serialization;

namespace GiveAid.Api.Entities;

public sealed class PaymentTransaction
{
    public long Id { get; set; }
    public long DonationId { get; set; }
    public string TransactionCode { get; set; } = null!;
    public string Provider { get; set; } = "Mock";
    public string? ProviderReference { get; set; }
    public string? PayPalOrderId { get; set; }
    public decimal? ProviderFee { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public PaymentStatus Status { get; set; } = PaymentStatus.Created;
    public string? CardBrand { get; set; }
    public string? CardLast4 { get; set; }
    public string? FailureCode { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];

    [JsonIgnore]
    public Donation Donation { get; set; } = null!;
}
