using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class PaymentService(GiveAidDbContext db, IMockPaymentGateway gateway, TimeProvider clock, IConfiguration configuration)
{
    public async Task<PaymentResponse> Start(long donationId, int? userId, StartPaymentRequest request, CancellationToken ct)
    {
        if (!configuration.GetValue<bool>("Payments:EnableLegacyMock")) throw new ApiProblemException(410, "Legacy mock payments are archived. Use PayPal Sandbox checkout.");
        if (request.Currency != "VND") throw new ApiProblemException(400, "USD payments require PayPal Sandbox.");
        var card = MockPaymentGateway.Validate(request, DonationService.UtcNow(clock));
        var reserved = await Reserve(donationId, userId, request, card, ct);
        if (reserved.Previous is {} previous) return previous;
        return await ContactGateway(reserved.Work!, submit: true, ct);
    }
    private async Task<(MockCharge? Work, PaymentResponse? Previous)> Reserve(long id, int? userId, StartPaymentRequest request, ValidatedMockCard card, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is not null) throw new InvalidOperationException("Payment requires independent short transactions.");
        var target = await db.Donations.AsNoTracking().Where(x => x.Id == id && (userId == null || x.UserId == userId))
            .Select(x => new { x.ProgrammeId, x.GeneralCauseId }).SingleOrDefaultAsync(ct)
            ?? throw new ApiProblemException(404, "Your donation was not found.");
        db.ChangeTracker.Clear();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Same lock order as programme edits / donation creation: target before donation.
        // A replay can still be read after the target closes, without another charge.
        var replay = await db.PaymentTransactions.AsNoTracking().Where(x => x.DonationId == id && x.IdempotencyKey == request.IdempotencyKey)
            .SingleOrDefaultAsync(ct);
        if (replay is not null)
        {
            CheckReplay(replay, request, card); await tx.CommitAsync(ct); return (null, Response(replay));
        }
        var now = DonationService.UtcNow(clock);
        await DonationService.LockTarget(db, target.ProgrammeId, target.GeneralCauseId, now, ct);
        var donation = await LockedDonation(id, userId, ct);
        // Repeat under the donation lock: another request may have reserved this key.
        replay = await db.PaymentTransactions.AsNoTracking().SingleOrDefaultAsync(x => x.DonationId == id && x.IdempotencyKey == request.IdempotencyKey, ct);
        if (replay is not null)
        { CheckReplay(replay, request, card); await tx.CommitAsync(ct); return (null, Response(replay)); }
        if (request.Amount != donation.Amount || request.Currency != donation.Currency)
            throw new ApiProblemException(409, "The amount or currency does not match the donation.");
        if (donation.Status != DonationStatus.Pending || donation.ExpiresAtUtc <= now)
            throw new ApiProblemException(409, "This donation is already paid, canceled or expired.");
        if (await db.PaymentTransactions.AnyAsync(x => x.DonationId == id && x.CompletedAtUtc == null, ct))
            throw new ApiProblemException(409, "A payment result is still pending. Check the result before starting another payment.");
        var attempt = new PaymentTransaction { DonationId = id, Provider = "Mock", Amount = donation.Amount, Currency = donation.Currency,
            IdempotencyKey = request.IdempotencyKey, CardBrand = card.Brand, CardLast4 = card.Last4, Status = PaymentStatus.Created, CreatedAtUtc = now };
        db.PaymentTransactions.Add(attempt); await db.SaveChangesAsync(ct);
        var work = Charge(attempt); await tx.CommitAsync(ct); db.ChangeTracker.Clear();
        return (work, null);
    }
    private static void CheckReplay(PaymentTransaction previous, StartPaymentRequest request, ValidatedMockCard card)
    {
        if (previous.Amount != request.Amount || previous.Currency != request.Currency || previous.CardBrand != card.Brand || previous.CardLast4 != card.Last4)
            throw new ApiProblemException(409, "This payment request was already used with different payment details. Check the result before trying again.");
    }
    public async Task<PaymentResponse> Reconcile(long donationId, int? ownerId, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is not null) throw new InvalidOperationException("Payment requires independent short transactions.");
        db.ChangeTracker.Clear();
        MockCharge? work = null; PaymentResponse? terminal = null;
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            await LockedDonation(donationId, ownerId, ct);
            var payment = await db.PaymentTransactions.Where(x => x.DonationId == donationId).OrderByDescending(x => x.Id).FirstOrDefaultAsync(ct)
                ?? throw new ApiProblemException(409, "There is no payment attempt to check yet.");
            if (payment.Provider != "Mock") throw new ApiProblemException(409, "Use PayPal Sandbox reconciliation for this payment.");
            if (payment.CompletedAtUtc is null) work = Charge(payment); else terminal = Response(payment);
            await tx.CommitAsync(ct);
        }
        db.ChangeTracker.Clear();
        return terminal ?? await ContactGateway(work!, submit: false, ct);
    }
    private async Task<PaymentResponse> ContactGateway(MockCharge work, bool submit, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is not null) throw new InvalidOperationException("Never call the gateway in a database transaction.");
        GatewayResult? result;
        try { result = submit ? await gateway.Submit(work, ct) : await gateway.Check(work, ct); }
        catch (OperationCanceledException) { throw; } // The committed reservation is recovered by a later reconcile.
        catch (Exception) { result = null; } // Do not log provider exceptions that might contain sensitive data.
        return await Apply(work, result, ct);
    }
    private async Task<PaymentResponse> Apply(MockCharge work, GatewayResult? result, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var donation = await LockedDonation(work.DonationId, null, ct);
        var payment = await db.PaymentTransactions.SingleOrDefaultAsync(x => x.Id == work.PaymentId && x.DonationId == donation.Id, ct)
            ?? throw new ApiProblemException(409, "The payment attempt was not found.");
        if (payment.CompletedAtUtc is not null) { await tx.CommitAsync(ct); return Response(payment); }
        var verified = result is not null && result.PaymentId == payment.Id && result.DonationId == donation.Id &&
            result.TransactionCode == payment.TransactionCode && result.ProviderReference == "MOCK-" + payment.TransactionCode &&
            result.Amount == payment.Amount && result.Amount == donation.Amount && result.Amount == work.Amount &&
            result.Currency == payment.Currency && result.Currency == donation.Currency && result.Currency == work.Currency &&
            payment.Provider == "Mock" && payment.TransactionCode == work.TransactionCode &&
            result.Status is PaymentStatus.Succeeded or PaymentStatus.Failed or PaymentStatus.Processing && donation.Status == DonationStatus.Pending;
        var now = DonationService.UtcNow(clock);
        if (now < payment.CreatedAtUtc) now = payment.CreatedAtUtc;
        if (now < donation.CreatedAtUtc) now = donation.CreatedAtUtc;
        if (!verified)
        {
            payment.Status = PaymentStatus.Processing; payment.FailureCode = result is null ? "GATEWAY_UNAVAILABLE" : "UNVERIFIED_RESULT";
            payment.FailureReason = "The result has not been confirmed. Keep this payment open and check again.";
        }
        else
        {
            payment.Status = result!.Status; payment.ProviderReference = result.ProviderReference;
            payment.FailureCode = result.Status == PaymentStatus.Failed ? "MOCK_DECLINED" : result.Status == PaymentStatus.Processing ? "MOCK_PROCESSING" : null;
            payment.FailureReason = result.Status == PaymentStatus.Failed ? "The test card was declined. You can start a new payment attempt." :
                result.Status == PaymentStatus.Processing ? "The final result is not available yet. Please check again." : null;
            if (result.Status is PaymentStatus.Succeeded or PaymentStatus.Failed)
            {
                payment.CompletedAtUtc = now;
                if (result.Status == PaymentStatus.Succeeded)
                { donation.Status = DonationStatus.Paid; donation.PaidAtUtc = now; donation.UpdatedAtUtc = now; }
            }
        }
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return Response(payment);
    }
    private async Task<Donation> LockedDonation(long id, int? ownerId, CancellationToken ct) => await db.Donations
        .FromSqlInterpolated($"SELECT * FROM dbo.Donations WITH (UPDLOCK, HOLDLOCK) WHERE Id={id}")
        .SingleOrDefaultAsync(x => ownerId == null || x.UserId == ownerId, ct)
        ?? throw new ApiProblemException(404, "Your donation was not found.");
    private static MockCharge Charge(PaymentTransaction row) => new(row.Id, row.DonationId, row.TransactionCode, row.Amount,
        row.Currency, row.CardBrand, row.CardLast4, row.CreatedAtUtc);
    private static PaymentResponse Response(PaymentTransaction row) => new(row.Id, row.TransactionCode, row.DonationId, row.Amount,
        row.Currency, row.Status.ToString(), row.CardBrand, row.CardLast4, row.FailureCode, row.FailureReason == null ? null : ApiMessages.ToEnglish(row.FailureReason),
        row.CreatedAtUtc, row.CompletedAtUtc, row.CompletedAtUtc is null);
}
