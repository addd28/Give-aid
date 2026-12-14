using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GiveAid.Api.DTOs;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateDonationRequest : IValidatableObject
{
    public bool IsGiveAidSupport { get; init; }
    public bool IsCampaignSandboxTest { get; init; }
    [StringLength(150, MinimumLength = 1)] public string? DonorName { get; init; }
    [StringLength(254), EmailAddress] public string? DonorEmail { get; init; }
    [Range(1, int.MaxValue)] public int? ProgrammeId { get; init; }
    [Range(1, int.MaxValue)] public int? GeneralCauseId { get; init; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal Amount { get; init; }
    [Required, RegularExpression("^(VND|USD)$")] public string Currency { get; init; } = "USD";
    [StringLength(500)] public string? Message { get; init; }
    public bool IsAnonymous { get; init; }
    [Required, StringLength(64, MinimumLength = 16), RegularExpression("^[A-Za-z0-9_-]+$")]
    public string IdempotencyKey { get; init; } = "";
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (IsGiveAidSupport ? ProgrammeId.HasValue || GeneralCauseId.HasValue : ProgrammeId.HasValue == GeneralCauseId.HasValue)
            yield return new("Choose exactly one campaign or cause.", [nameof(ProgrammeId)]);
        if (IsCampaignSandboxTest && (IsGiveAidSupport || ProgrammeId == null || GeneralCauseId != null || Currency != "USD"))
            yield return new("Campaign Sandbox tests require a public campaign and USD.", [nameof(IsCampaignSandboxTest)]);
        if (!ValidAmount(Amount)) yield return new("Donation Amount must be positive, have no more than two decimal places, and fit decimal(18,2).", [nameof(Amount)]);
    }
    public static bool ValidAmount(decimal amount) => amount > 0 && amount <= 9999999999999999.99m && decimal.Round(amount, 2) == amount;
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class StartPaymentRequest : IValidatableObject
{
    [Required, StringLength(64, MinimumLength = 16), RegularExpression("^[A-Za-z0-9_-]+$")] public string IdempotencyKey { get; init; } = "";
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public decimal Amount { get; init; }
    [Required, RegularExpression("^(VND|USD)$")] public string Currency { get; init; } = "VND";
    [Required, RegularExpression("^(Credit|Debit)$")] public string CardType { get; init; } = "Credit";
    [Required, StringLength(100, MinimumLength = 2)] public string Holder { get; init; } = "";
    [Required, StringLength(23, MinimumLength = 12), RegularExpression("^[0-9 -]+$")] public string Number { get; init; } = "";
    [Range(1, 12)] public int ExpiryMonth { get; init; }
    [Range(2020, 2100)] public int ExpiryYear { get; init; }
    [Required, RegularExpression("^[0-9]{3}$")] public string Cvv { get; init; } = "";
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (!CreateDonationRequest.ValidAmount(Amount)) yield return new("Enter a valid amount.", [nameof(Amount)]);
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PaymentCheckRequest;

public class DonationQuery : IValidatableObject
{
    [Range(1, 1000000)] public int Page { get; init; } = 1;
    [Range(1, 50)] public int PageSize { get; init; } = 12;
    [StringLength(100)] public string? Search { get; init; }
    [RegularExpression("^(Pending|Paid|Cancelled|Expired)$")] public string? Status { get; init; }
    [RegularExpression("^(Programme|GeneralCause|GiveAid)$")] public string? TargetType { get; init; }
    [Range(1, int.MaxValue)] public int? ProgrammeId { get; init; }
    [Range(1, int.MaxValue)] public int? CauseId { get; init; }
    [Range(1, int.MaxValue)] public int? NgoId { get; init; }
    [RegularExpression("^(VND|USD)$")] public string? Currency { get; init; }
    public bool? NeedsReview { get; init; }
    public DateOnly? FromDate { get; init; }
    public DateOnly? ToDate { get; init; }
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (FromDate > ToDate) yield return new("The start date must be on or before the end date.", [nameof(FromDate), nameof(ToDate)]);
        if (FromDate == DateOnly.MinValue || ToDate == DateOnly.MaxValue) yield return new("The filter date is outside the supported range.", [nameof(FromDate), nameof(ToDate)]);
    }
}
public sealed class DonationBreakdownQuery : DonationQuery
{
    [RegularExpression("^(Cause|Programme|Ngo)$")] public string GroupBy { get; init; } = "Cause";
}

public sealed record DonationResponse(
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] long Id,
    string DonationCode, int? UserId, string DonorName, string DonorEmail, int? ProgrammeId, int? GeneralCauseId, string TargetName,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Amount,
    string Currency, string? Message, bool IsAnonymous, string Status, DateTime CreatedAtUtc, DateTime? ExpiresAtUtc,
    DateTime? PaidAtUtc, bool CanPay, bool HasOpenAttempt, int AttemptCount,
    string? GuestAccessToken = null, DateTime? GuestAccessExpiresAtUtc = null, string? ReceiptEmailStatus = null, string? ProgrammeSlug = null,
    int? CauseId = null, string? CauseName = null, int? NgoId = null, string? NgoName = null, bool IsGiveAidSupport = false, string? RecipientName = null,
    bool IsCampaignSandboxTest = false);

public sealed record PaymentResponse(
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] long Id,
    string TransactionCode,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] long DonationId,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Amount,
    string Currency, string Status, string? CardBrand, string? CardLast4, string? FailureCode, string? FailureReason,
    DateTime CreatedAtUtc, DateTime? CompletedAtUtc, bool CanReconcile, string? Provider = null, string? PayPalOrderId = null, string? ProviderReference = null);
public sealed record DonationDetailResponse(DonationResponse Donation, IReadOnlyList<PaymentResponse> Payments);
public sealed record DonationStatisticsResponse(int TotalCount, int PaidCount, int PendingCount, int CancelledCount, int ExpiredCount,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal PaidAmount,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal ProgrammePaidAmount,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal GeneralCausePaidAmount,
    int PaidDonorCount, int OpenAttemptCount = 0,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal GiveAidPaidAmount = 0);

public sealed record DonationBreakdownResponse(int? ProgrammeId, int? CauseId, int? NgoId, string Name, string? CauseName, string? NgoName,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal PaidAmount,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal ProgrammePaidAmount,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal GeneralCausePaidAmount,
    int PaidCount, bool IsGiveAidSupport = false);
