using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Services;

namespace GiveAid.Api.Infrastructure;

public sealed record ValidatedMockCard(string Brand, string Last4);
public sealed record MockCharge(long PaymentId, long DonationId, string TransactionCode, decimal Amount, string Currency,
    string? CardBrand, string? CardLast4, DateTime CreatedAtUtc);
public sealed record GatewayResult(long PaymentId, long DonationId, string TransactionCode, string ProviderReference,
    decimal Amount, string Currency, PaymentStatus Status, string? FailureCode = null);

public interface IMockPaymentGateway
{
    Task<GatewayResult> Submit(MockCharge charge, CancellationToken ct);
    Task<GatewayResult> Check(MockCharge charge, CancellationToken ct);
}

public sealed class MockPaymentGateway(TimeProvider clock) : IMockPaymentGateway
{
    // Only these synthetic numbers are accepted. Nothing sends card data to a real provider.
    private static readonly HashSet<string> TestNumbers = ["4242424242424242", "4000000000000002", "4000000000003220", "4000000000009995"];
    public static ValidatedMockCard Validate(StartPaymentRequest input, DateTime now)
    {
        var number = input.Number.Replace(" ", "").Replace("-", "");
        var sum = 0; var doubleDigit = false;
        for (var index = number.Length - 1; index >= 0; index--)
        {
            var digit = number[index] - '0';
            if (digit is < 0 or > 9) throw new ApiProblemException(400, "The test card number is invalid.");
            if (doubleDigit) { digit *= 2; if (digit > 9) digit -= 9; }
            sum += digit; doubleDigit = !doubleDigit;
        }
        if (!TestNumbers.Contains(number) || sum % 10 != 0)
            throw new ApiProblemException(400, "Use one of the listed test card numbers. Do not use a real card.");
        if (input.Holder.Trim().Length < 2 || !input.Holder.Any(char.IsLetter))
            throw new ApiProblemException(400, "The test cardholder name must have at least 2 characters and include a letter.");
        if (input.ExpiryYear < now.Year || input.ExpiryYear == now.Year && input.ExpiryMonth < now.Month)
            throw new ApiProblemException(400, "The test card has expired. Choose the current month or a future expiry date.");
        return new("Visa", number[^4..]);
    }
    public Task<GatewayResult> Submit(MockCharge charge, CancellationToken ct) => Result(charge, ct);
    public Task<GatewayResult> Check(MockCharge charge, CancellationToken ct) => Result(charge, ct);
    private Task<GatewayResult> Result(MockCharge charge, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var status = charge.CardLast4 switch
        {
            "4242" => PaymentStatus.Succeeded,
            "0002" => PaymentStatus.Failed,
            "3220" when clock.GetUtcNow().UtcDateTime >= charge.CreatedAtUtc.AddSeconds(5) => PaymentStatus.Succeeded,
            _ => PaymentStatus.Processing
        };
        return Task.FromResult(new GatewayResult(charge.PaymentId, charge.DonationId, charge.TransactionCode,
            "MOCK-" + charge.TransactionCode, charge.Amount, charge.Currency, status,
            status == PaymentStatus.Failed ? "MOCK_DECLINED" : status == PaymentStatus.Processing && charge.CardLast4 == "9995" ? "MOCK_UNKNOWN" : null));
    }
}
