using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using GiveAid.Api.Data;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed record PayPalResult(string Status, string? OrderId, string? CaptureId, string? Issue,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ApprovalUrl = null);
public sealed class PayPalService(GiveAidDbContext db, RecipientService recipients, IPayPalGateway gateway, TimeProvider clock)
{
    public async Task<PayPalResult> Process(long donationId, bool capture, bool cancel, CancellationToken ct,
        string? webhookOrderId = null, Uri? walletReturnBase = null)
    {
        // Session lock serializes gateway calls without holding a SQL transaction across HTTP.
        // Stable provider request IDs also recover retries after a server/process crash.
        await db.Database.OpenConnectionAsync(ct);
        var resource = "GiveAid:PayPal:" + donationId;
        var locked = false;
        try
        {
            var result = new SqlParameter("@result", System.Data.SqlDbType.Int) { Direction = System.Data.ParameterDirection.Output };
            await db.Database.ExecuteSqlRawAsync("EXEC @result=sys.sp_getapplock @Resource=@resource,@LockMode='Exclusive',@LockOwner='Session',@LockTimeout=5000",
                [result, new SqlParameter("@resource", resource)], ct);
            if ((int)result.Value < 0) throw new ApiProblemException(409, "Payment is processing. Refresh the donation before retrying.");
            locked = true;
            db.ChangeTracker.Clear();
            var d = await db.Donations.SingleAsync(x => x.Id == donationId, ct);
            if (d.IsCampaignSandboxTest && !cancel && !recipients.AllowsCampaignSandboxTestPayments)
                throw new ApiProblemException(409, "Campaign Sandbox tests are only available in development.");
            if (d.Currency != "USD" || d.RecipientConfigurationKey == null || d.RecipientMerchantId == null)
                throw new ApiProblemException(409, "This legacy donation does not have an approved USD Sandbox recipient.");
            var account = recipients.Account(d.RecipientConfigurationKey, d.RecipientMerchantId)
                ?? throw new ApiProblemException(503, "The saved recipient Sandbox REST app is not configured. Keep its original merchant credentials available for reconciliation.");
            var p = await db.PaymentTransactions.Where(x => x.DonationId == donationId && x.Provider == "PayPalSandbox" &&
                (webhookOrderId == null || x.PayPalOrderId == webhookOrderId)).OrderByDescending(x => x.Id).FirstOrDefaultAsync(ct);
            if (d.Status == DonationStatus.Paid && p?.Status == PaymentStatus.Succeeded) return Response(p);
            if (p?.Status is PaymentStatus.Succeeded or PaymentStatus.Cancelled) return Response(p);
            var now = DonationService.UtcNow(clock);
            if (p == null && (capture || cancel)) throw new ApiProblemException(409, "Create and approve an order first.");
            if (p == null || p.Status == PaymentStatus.Failed && !capture && !cancel)
            {
                await using var tx = await db.Database.BeginTransactionAsync(ct);
                if (!d.IsGiveAidSupport) await DonationService.LockTarget(db, d.ProgrammeId, d.GeneralCauseId, now, ct, d.IsCampaignSandboxTest);
                await FinancialLock.Acquire(db, "GiveAid:Donation:" + donationId, ct);
                if (d.Status != DonationStatus.Pending || d.ExpiresAtUtc <= now) throw new ApiProblemException(409, "Donation is closed or expired.");
                if (await db.PaymentTransactions.AnyAsync(x => x.DonationId == donationId && x.CompletedAtUtc == null, ct)) throw new ApiProblemException(409, "Another payment attempt is still open.");
                p = new PaymentTransaction { DonationId = d.Id, Provider = "PayPalSandbox", Amount = d.Amount, Currency = d.Currency,
                    IdempotencyKey = Guid.NewGuid().ToString("N"), CreatedAtUtc = now };
                db.Add(p); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
            }
            if (p == null) throw new ApiProblemException(409, "Create an order first.");
            if (cancel)
            {
                if (p.Status != PaymentStatus.Created) throw new ApiProblemException(409, "Capture may already be processing. Check the payment result first.");
                p.Status = PaymentStatus.Cancelled; p.CompletedAtUtc = now; d.Status = DonationStatus.Cancelled; d.UpdatedAtUtc = now;
                await db.SaveChangesAsync(ct); return Response(p);
            }
            if (p.CompletedAtUtc != null) return Response(p);
            try
            {
                if (p.PayPalOrderId == null)
                {
                    if (capture) return await Pending(p, "The PayPal order has not been confirmed. Return to checkout to resume it.", ct);
                    using var order = walletReturnBase is null
                        ? await gateway.Create(account, d, p, ct)
                        : await gateway.CreateWallet(account, d, p, walletReturnBase, ct);
                    var orderId = StringProperty(order.RootElement, "id");
                    if (string.IsNullOrWhiteSpace(orderId)) return await Pending(p, "Order creation could not be confirmed. Retry this donation to recover the same order.", ct);
                    p.PayPalOrderId = orderId;
                    p.FailureReason = null;
                    await db.SaveChangesAsync(ct);
                    if (walletReturnBase is not null)
                        return Response(p) with { ApprovalUrl = ApprovalLink(order.RootElement) };
                }
                if (!capture)
                {
                    if (walletReturnBase is null) return Response(p);
                    using var existing = await gateway.Get(account, p.PayPalOrderId, ct);
                    return Response(p) with { ApprovalUrl = ApprovalLink(existing.RootElement) };
                }
                using var current = await gateway.Get(account, p.PayPalOrderId, ct);
                if (Match(current.RootElement, d, p) is {} settled) return await Complete(d, p, settled, ct);
                if (webhookOrderId != null) return Response(p);
                if (MatchPurchaseUnit(current.RootElement, d, p) is null)
                    return await Pending(p, "The PayPal order could not be verified. Check the payment result again.", ct);
                var orderStatus = StringProperty(current.RootElement, "status");
                if (orderStatus is "CREATED" or "SAVED" or "PAYER_ACTION_REQUIRED")
                    return await Pending(p, "The payer still needs to approve this PayPal order.", ct);
                if (orderStatus != "APPROVED" || HasCapture(current.RootElement))
                    return await Pending(p, "PayPal has not confirmed a completed capture. Check the payment result again.", ct);
                if (p.Status == PaymentStatus.Created)
                {
                    now = DonationService.UtcNow(clock);
                    await using var targetCheck = await db.Database.BeginTransactionAsync(ct);
                    if (!d.IsGiveAidSupport) await DonationService.LockTarget(db, d.ProgrammeId, d.GeneralCauseId, now, ct, d.IsCampaignSandboxTest);
                    if (d.Status != DonationStatus.Pending || d.ExpiresAtUtc <= now) throw new ApiProblemException(409, "Donation is closed or expired. Cancel this uncaptured order.");
                    await targetCheck.CommitAsync(ct);
                }
                p.Status = PaymentStatus.Processing; await db.SaveChangesAsync(ct);
                using var captured = await gateway.Capture(account, p.PayPalOrderId, "capture-" + p.TransactionCode, ct);
                // Always read the provider order. A lost response / already-captured response is recovered here.
                using var verified = await gateway.Get(account, p.PayPalOrderId, ct);
                if (Match(verified.RootElement, d, p) is {} completed) return await Complete(d, p, completed, ct);
                var body = captured.RootElement;
                if (body.ValueKind == JsonValueKind.Object && body.TryGetProperty("details", out var details) && details.ValueKind == JsonValueKind.Array &&
                    details.EnumerateArray().Any(x => StringProperty(x, "issue") == "INSTRUMENT_DECLINED") &&
                    MatchPurchaseUnit(verified.RootElement, d, p) != null && !HasCapture(verified.RootElement))
                {
                    p.Status = PaymentStatus.Failed; p.CompletedAtUtc = DonationService.UtcNow(clock); p.FailureCode = "INSTRUMENT_DECLINED";
                    p.FailureReason = "PayPal declined the Sandbox payment method. You can try another method."; await db.SaveChangesAsync(ct); return Response(p);
                }
                return await Pending(p, "Capture is processing or could not be verified. Check this donation again; do not start a second donation.", ct);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            { return await Pending(p, "PayPal Sandbox could not be reached. Refresh and retry the same donation to reconcile its order.", CancellationToken.None); }
        }
        finally
        {
            if (locked) await db.Database.ExecuteSqlRawAsync("EXEC sys.sp_releaseapplock @Resource=@resource,@LockOwner='Session'", [new SqlParameter("@resource", resource)], CancellationToken.None);
            await db.Database.CloseConnectionAsync();
        }
    }
    private async Task<PayPalResult> Complete(Donation d, PaymentTransaction p, (string Id, decimal? Fee) capture, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Donations.FromSqlInterpolated($"SELECT * FROM dbo.Donations WITH (UPDLOCK,HOLDLOCK) WHERE Id={d.Id}").LoadAsync(ct);
        p.Status = PaymentStatus.Succeeded; p.ProviderReference = capture.Id; p.ProviderFee = capture.Fee;
        p.CompletedAtUtc = DonationService.UtcNow(clock); p.FailureCode = null; p.FailureReason = null;
        d.Status = DonationStatus.Paid; d.PaidAtUtc = p.CompletedAtUtc; d.UpdatedAtUtc = p.CompletedAtUtc;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Response(p);
    }
    private async Task<PayPalResult> Pending(PaymentTransaction p, string issue, CancellationToken ct)
    { p.FailureReason = issue; await db.SaveChangesAsync(ct); return Response(p); }
    private static PayPalResult Response(PaymentTransaction p) => new(p.Status.ToString(), p.PayPalOrderId, p.ProviderReference, p.FailureReason);
    private static string? ApprovalLink(JsonElement order)
    {
        if (order.ValueKind != JsonValueKind.Object || !order.TryGetProperty("links", out var links) || links.ValueKind != JsonValueKind.Array)
            return null;
        foreach (var link in links.EnumerateArray())
        {
            if (StringProperty(link, "rel") is not ("approve" or "payer-action")) continue;
            if (Uri.TryCreate(StringProperty(link, "href"), UriKind.Absolute, out var url) &&
                url.Scheme == Uri.UriSchemeHttps && url.Host is "www.sandbox.paypal.com" or "sandbox.paypal.com" &&
                url.IsDefaultPort && url.UserInfo.Length == 0)
                return url.AbsoluteUri;
        }
        return null;
    }
    private static string? StringProperty(JsonElement element, string name) => element.ValueKind == JsonValueKind.Object &&
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    private static bool HasCapture(JsonElement order) => order.GetProperty("purchase_units").EnumerateArray().Any(u =>
        u.TryGetProperty("payments", out var payments) && payments.ValueKind == JsonValueKind.Object &&
        payments.TryGetProperty("captures", out var captures) && captures.ValueKind == JsonValueKind.Array && captures.GetArrayLength() > 0);

    private static JsonElement? MatchPurchaseUnit(JsonElement order, Donation d, PaymentTransaction p)
    {
        try
        {
            if (StringProperty(order, "id") != p.PayPalOrderId || StringProperty(order, "intent") != "CAPTURE" ||
                d.Currency != "USD" || p.Currency != "USD" || !GiveAid.Api.DTOs.CreateDonationRequest.ValidAmount(d.Amount) || d.Amount != p.Amount) return null;
            var units = order.GetProperty("purchase_units"); if (units.GetArrayLength() != 1) return null;
            var unit = units[0];
            if (unit.GetProperty("reference_id").GetString() != d.DonationCode || unit.GetProperty("custom_id").GetString() != d.DonationCode ||
                unit.GetProperty("invoice_id").GetString() != p.TransactionCode || unit.GetProperty("payee").GetProperty("merchant_id").GetString() != d.RecipientMerchantId) return null;
            return MatchesAmount(unit.GetProperty("amount"), d) ? unit : null;
        }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException) { return null; }
    }

    private static bool MatchesAmount(JsonElement amount, Donation d) => StringProperty(amount, "currency_code") == d.Currency &&
        decimal.TryParse(StringProperty(amount, "value"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) && value == d.Amount;

    public static (string Id, decimal? Fee)? Match(JsonElement order, Donation d, PaymentTransaction p)
    {
        if (StringProperty(order, "status") != "COMPLETED" || MatchPurchaseUnit(order, d, p) is not {} unit) return null;
        try
        {
            var captures = unit.GetProperty("payments").GetProperty("captures"); if (captures.GetArrayLength() != 1) return null;
            var cap = captures[0];
            if (cap.GetProperty("status").GetString() != "COMPLETED" || !cap.GetProperty("final_capture").GetBoolean() ||
                !MatchesAmount(cap.GetProperty("amount"), d)) return null;
            decimal? fee = null;
            if (cap.TryGetProperty("seller_receivable_breakdown", out var breakdown) && breakdown.TryGetProperty("paypal_fee", out var f) && f.GetProperty("currency_code").GetString() == d.Currency)
            {
                if (!decimal.TryParse(StringProperty(f, "value"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsedFee)) return null;
                fee = parsedFee;
            }
            var id = cap.GetProperty("id").GetString(); return string.IsNullOrWhiteSpace(id) ? null : (id, fee);
        }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException) { return null; }
    }
}
