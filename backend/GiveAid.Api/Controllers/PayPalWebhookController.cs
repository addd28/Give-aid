using System.Globalization;
using System.Text.Json;
using GiveAid.Api.Data;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Controllers;

[ApiController, AllowAnonymous, Route("api/paypal/webhooks")]
public sealed class PayPalWebhookController(GiveAidDbContext db, RecipientService recipients, IPayPalGateway gateway, PayPalService paypal, TimeProvider clock) : ControllerBase
{
    private static readonly string[] SignatureHeaders = ["PAYPAL-AUTH-ALGO", "PAYPAL-CERT-URL", "PAYPAL-TRANSMISSION-ID", "PAYPAL-TRANSMISSION-SIG", "PAYPAL-TRANSMISSION-TIME"];

    [HttpPost("{key}"), RequestSizeLimit(128_000)]
    public async Task<IActionResult> Receive(string key, JsonElement payload, CancellationToken ct)
    {
        if (key.Length is < 1 or > 64 || key.Any(x => !char.IsAsciiLetterOrDigit(x) && x is not ('-' or '_')) || recipients.WebhookAccount(key) is not {} account)
            return NotFound();
        var headers = new Dictionary<string, string>();
        foreach (var name in SignatureHeaders)
        {
            if (!Request.Headers.TryGetValue(name, out var values) || values.Count != 1 || string.IsNullOrWhiteSpace(values[0]) || values[0]!.Length > 1024)
                return BadRequest();
            headers.Add(name, values[0]!);
        }
        if (payload.ValueKind != JsonValueKind.Object || !await gateway.VerifyWebhook(account, headers, payload, ct)) return Unauthorized();
        var kind = Value(payload, "event_type");
        if (!payload.TryGetProperty("resource", out var resource) || Value(resource, "id") is not { Length: > 0 and <= 100 } id) return NoContent();
        if (kind == "PAYMENT.CAPTURE.COMPLETED")
        {
            var orderId = Related(resource, "order_id");
            if (orderId is null) return NoContent();
            var donationId = await db.PaymentTransactions.Where(x => x.PayPalOrderId == orderId && x.Provider == "PayPalSandbox" &&
                x.Donation.RecipientConfigurationKey == key && x.Donation.RecipientMerchantId == account.MerchantId)
                .Select(x => (long?)x.DonationId).SingleOrDefaultAsync(ct);
            if (donationId is null) return NoContent();
            var result = await paypal.Process(donationId.Value, true, false, ct, orderId);
            return result.Status == "Succeeded" ? NoContent() : StatusCode(503);
        }
        if (kind is not ("PAYMENT.CAPTURE.REFUNDED" or "PAYMENT.CAPTURE.REVERSED")) return NoContent();

        var reversal = kind == "PAYMENT.CAPTURE.REVERSED";
        var captureId = reversal ? Related(resource, "capture_id") ?? id : CaptureLink(resource) ?? Related(resource, "capture_id");
        if (captureId is null) return NoContent();
        var payment = await db.PaymentTransactions.AsNoTracking().Where(x => x.Provider == "PayPalSandbox" && x.ProviderReference == captureId &&
            x.Status == PaymentStatus.Succeeded && x.Donation.RecipientConfigurationKey == key && x.Donation.RecipientMerchantId == account.MerchantId)
            .SingleOrDefaultAsync(ct);
        // A refund may arrive before the completed capture has been reconciled locally.
        if (payment is null)
        {
            var orderId = Related(resource, "order_id");
            var pending = await db.PaymentTransactions.AnyAsync(x => x.Provider == "PayPalSandbox" && x.Donation.RecipientConfigurationKey == key &&
                (x.PayPalOrderId == orderId && orderId != null || x.Status == PaymentStatus.Processing), ct);
            return pending ? StatusCode(503) : NoContent();
        }
        using var refund = reversal ? null : await gateway.GetRefund(account, id, ct);
        var adjustment = refund?.RootElement ?? resource;
        if (!reversal && (Value(adjustment, "id") != id || CaptureLink(adjustment) != captureId || Value(adjustment, "status") != "COMPLETED"))
            return StatusCode(503);
        if (!adjustment.TryGetProperty("amount", out var amount) || Value(amount, "currency_code") != payment.Currency ||
            !decimal.TryParse(Value(amount, "value"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) ||
            value <= 0 || value > payment.Amount || decimal.Round(value, 2) != value)
            return BadRequest();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await FinancialLock.Acquire(db, $"GiveAid:PaymentAdjustments:{payment.Id}", ct);
        var reference = (reversal ? "reversal-" + captureId : "refund-" + id);
        var booked = db.PaymentAdjustments.Where(x => x.PaymentTransactionId == payment.Id);
        if (await booked.AnyAsync(x => x.ProviderReference == reference || x.Kind == "Reversal", ct)) return NoContent();
        var available = payment.Amount - await booked.SumAsync(x => x.Amount, ct);
        if (!reversal && value > available) return Conflict();
        var applied = Math.Min(value, available);
        if (applied <= 0) return NoContent();
        db.PaymentAdjustments.Add(new PaymentAdjustment { PaymentTransactionId = payment.Id, ProviderReference = reference,
            Amount = applied, Currency = payment.Currency, Kind = reversal ? "Reversal" : "Refund", OccurredAtUtc = DonationService.UtcNow(clock) });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }

    private static string? Related(JsonElement resource, string key) => resource.TryGetProperty("supplementary_data", out var extra) &&
        extra.ValueKind == JsonValueKind.Object && extra.TryGetProperty("related_ids", out var ids) ? Value(ids, key) : null;

    private static string? CaptureLink(JsonElement resource)
    {
        if (resource.ValueKind != JsonValueKind.Object || !resource.TryGetProperty("links", out var links) || links.ValueKind != JsonValueKind.Array) return null;
        foreach (var link in links.EnumerateArray())
        {
            if (Value(link, "rel") != "up" || !Uri.TryCreate(Value(link, "href"), UriKind.Absolute, out var uri)) continue;
            const string prefix = "/v2/payments/captures/";
            if (uri.AbsolutePath.StartsWith(prefix, StringComparison.Ordinal) && uri.AbsolutePath[prefix.Length..] is { Length: > 0 and <= 100 } id &&
                id.All(x => char.IsAsciiLetterOrDigit(x) || x == '-')) return id;
        }
        return null;
    }

    private static string? Value(JsonElement node, string key) => node.ValueKind == JsonValueKind.Object && node.TryGetProperty(key, out var value) &&
        value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
