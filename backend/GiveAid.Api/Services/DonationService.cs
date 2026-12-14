using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class DonationService(GiveAidDbContext db, TimeProvider clock, GuestDonationAccess guestAccess, RecipientService recipients, IConfiguration configuration)
{
    internal static DateTime UtcNow(TimeProvider clock) => new(clock.GetUtcNow().UtcTicks / TimeSpan.TicksPerMillisecond * TimeSpan.TicksPerMillisecond, DateTimeKind.Utc);
    private IQueryable<DonationResponse> Project(IQueryable<Donation> query)
    {
        var now = UtcNow(clock);
        var allowsCampaignTests = recipients.AllowsCampaignSandboxTestPayments;
        return query.Select(x => new DonationResponse(x.Id, x.DonationCode, x.UserId, x.DonorName, x.DonorEmail,
            x.ProgrammeId, x.GeneralCauseId, x.IsGiveAidSupport ? "Donate to Give-AID" : x.ProgrammeId != null ? x.Programme!.Title : x.GeneralCause!.Name,
            x.Amount, x.Currency, x.Message, x.IsAnonymous,
            (x.Status == DonationStatus.Pending && x.ExpiresAtUtc <= now &&
                !db.PaymentTransactions.Any(p => p.DonationId == x.Id && p.CompletedAtUtc == null) ? DonationStatus.Expired : x.Status).ToString(),
            x.CreatedAtUtc, x.ExpiresAtUtc, x.PaidAtUtc,
            x.Status == DonationStatus.Pending && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now) &&
                !db.PaymentTransactions.Any(p => p.DonationId == x.Id && p.CompletedAtUtc == null) &&
                (x.ProgrammeId != null ? x.Programme!.Ngo.IsActive && x.Programme.Cause.IsActive &&
                    (x.Programme.Status == ProgrammeStatus.Upcoming || x.Programme.Status == ProgrammeStatus.Ongoing || x.Programme.Status == ProgrammeStatus.Completed) &&
                    (x.IsCampaignSandboxTest ? allowsCampaignTests : x.Programme.AcceptsDonations &&
                        x.Programme.DonationOpensAtUtc <= now && x.Programme.DonationClosesAtUtc > now) : x.IsGiveAidSupport || x.GeneralCause!.IsActive),
            db.PaymentTransactions.Any(p => p.DonationId == x.Id && p.CompletedAtUtc == null),
            db.PaymentTransactions.Count(p => p.DonationId == x.Id), null, x.GuestAccessExpiresAtUtc, x.ReceiptEmailStatus,
            x.ProgrammeId != null ? x.Programme!.Slug : null,
            x.ProgrammeId != null ? x.Programme!.CauseId : x.GeneralCauseId,
            x.ProgrammeId != null ? x.Programme!.Cause.Name : x.GeneralCause!.Name,
            x.ProgrammeId != null ? (int?)x.Programme!.NgoId : null,
            x.ProgrammeId != null ? x.Programme!.Ngo.Name : null, x.IsGiveAidSupport, x.RecipientName, x.IsCampaignSandboxTest));
    }
    public async Task<(DonationResponse Donation, bool Created)> Create(int userId, CreateDonationRequest request, CancellationToken ct)
        => await CreateCore(userId, request, null, ct);
    public async Task<(DonationResponse Donation, bool Created)> CreateGuest(CreateDonationRequest request, string checkout, CancellationToken ct)
        => await CreateCore(null, request, guestAccess.RequireCheckout(checkout), ct);
    private async Task<(DonationResponse Donation, bool Created)> CreateCore(int? userId, CreateDonationRequest request, string? checkout, CancellationToken ct)
    {
        if (!CreateDonationRequest.ValidAmount(request.Amount))
            throw new ApiProblemException(400, "Donation Amount must be positive, have no more than two decimal places, and fit decimal(18,2).");
        if (request.Currency != "USD" && !(request.Currency == "VND" && configuration.GetValue<bool>("Payments:EnableLegacyMock")))
            throw new ApiProblemException(410, "New donations use USD PayPal Sandbox. Legacy VND records remain available in your history.");
        var name = request.DonorName?.Trim(); var email = request.DonorEmail?.Trim();
        if (userId is null && (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email)))
            throw new ApiProblemException(400, "Please enter your name and a valid contact email.");
        var checkoutHash = checkout is null ? null : GuestDonationAccess.Hash(checkout);
        var message = string.IsNullOrWhiteSpace(request.Message) ? null : request.Message.Trim();
        var canonical = JsonSerializer.Serialize(new { request.ProgrammeId, request.GeneralCauseId, request.IsGiveAidSupport,
            Amount = request.Amount.ToString("F2", CultureInfo.InvariantCulture), request.Currency, Message = message, request.IsAnonymous, DonorName = name, DonorEmail = email });
        if (userId is not null && name is null && email is null)
            canonical = JsonSerializer.Serialize(new { request.ProgrammeId, request.GeneralCauseId,
                Amount = request.Amount.ToString("F2", CultureInfo.InvariantCulture), request.Currency, Message = message, request.IsAnonymous });
        if (request.IsCampaignSandboxTest) canonical = "campaign-sandbox-test:" + canonical;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
        var keyHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.IdempotencyKey)));
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await FinancialLock.Acquire(db, $"GiveAid:Create:{(userId is null ? "guest-" + checkoutHash : "user-" + userId)}:{keyHash}", ct);
        var previous = await db.Donations.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId && x.GuestCheckoutHash == checkoutHash && x.IdempotencyKey == request.IdempotencyKey, ct);
        if (previous is not null)
        {
            if (previous.RequestHash != hash) throw new ApiProblemException(409, "This request was already used for another donation. Check your donation history before starting a new request.");
            await transaction.CommitAsync(ct);
            return (WithGuestToken(await Summary(previous.Id, userId, ct), checkout), false);
        }
        var now = UtcNow(clock);
        if (userId is {} accountId)
        {
            var profile = await db.Users.AsNoTracking().Where(x => x.Id == accountId && x.IsActive).Select(x => new { x.FullName, x.Email }).SingleAsync(ct);
            name ??= profile.FullName; email ??= profile.Email;
        }
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email)) throw new ApiProblemException(400, "Name and email are required.");
        var closes = request.IsGiveAidSupport ? null :
            await LockTarget(db, request.ProgrammeId, request.GeneralCauseId, now, ct, request.IsCampaignSandboxTest);
        PaymentRecipient? recipient = null;
        if (request.Currency == "USD")
        {
            await FinancialLock.Acquire(db, RecipientService.DirectoryLock, ct, shared: true);
            recipient = request.IsCampaignSandboxTest
                ? (await recipients.CampaignSandboxTestRecipient(ct))?.Recipient
                    ?? throw new ApiProblemException(409, "Campaign Sandbox testing is unavailable. Reopen the checkout.")
                : await recipients.Resolve(request.IsGiveAidSupport, request.ProgrammeId, ct);
        }
        else if (request.IsGiveAidSupport) throw new ApiProblemException(400, "Give-AID Sandbox requires USD.");
        if (!request.IsCampaignSandboxTest && request.ProgrammeId is {} campaignId &&
            !await db.Programmes.AnyAsync(p => p.Id == campaignId && p.Currency == request.Currency, ct))
            throw new ApiProblemException(409, "Campaign currency does not match the donation.");
        var expiry = now.AddMinutes(30);
        if (closes is {} limit && limit < expiry) expiry = limit;
        var row = new Donation { UserId = userId, DonorName = name, DonorEmail = email, GuestCheckoutHash = checkoutHash,
            GuestAccessTokenHash = checkout is null ? null : new string('0', 64), GuestAccessExpiresAtUtc = checkout is null ? null : now.AddDays(30),
            ReceiptEmailStatus = checkout is null || request.IsCampaignSandboxTest ? null : "Pending", ProgrammeId = request.ProgrammeId, GeneralCauseId = request.GeneralCauseId,
            IsGiveAidSupport = request.IsGiveAidSupport, IsCampaignSandboxTest = request.IsCampaignSandboxTest,
            RecipientName = recipient?.Name, RecipientConfigurationKey = recipient?.ConfigurationKey,
            RecipientMerchantId = recipient?.MerchantId, Amount = request.Amount, Currency = request.Currency, Message = message, IsAnonymous = request.IsAnonymous,
            IdempotencyKey = request.IdempotencyKey, RequestHash = hash, Status = DonationStatus.Pending, CreatedAtUtc = now, ExpiresAtUtc = expiry };
        db.Donations.Add(row); await db.SaveChangesAsync(ct);
        if (checkout is not null) { row.GuestAccessTokenHash = GuestDonationAccess.Hash(guestAccess.DonationToken(checkout, row.Id)); await db.SaveChangesAsync(ct); }
        await transaction.CommitAsync(ct);
        return (WithGuestToken(await Summary(row.Id, userId, ct), checkout), true);
    }
    private DonationResponse WithGuestToken(DonationResponse donation, string? checkout) => checkout is null ? donation :
        donation with { GuestAccessToken = guestAccess.DonationToken(checkout, donation.Id) };

    // All target validation is server-side. Holding the programme row also orders this
    // operation with ProgrammeService's destination changes, before inserting a donation.
    internal static bool FundraisingIsOpen(Programme programme, DateTime now) =>
        programme.AcceptsDonations && programme.TargetAmount is > 0 &&
        programme.DonationOpensAtUtc <= now && programme.DonationClosesAtUtc > now;

    internal static async Task<DateTime?> LockTarget(GiveAidDbContext db, int? programmeId, int? causeId, DateTime now, CancellationToken ct,
        bool isCampaignSandboxTest = false)
    {
        if (programmeId is {} id)
        {
            var programme = await db.Programmes.FromSqlInterpolated($"SELECT * FROM dbo.Programmes WITH (UPDLOCK, HOLDLOCK) WHERE Id={id}")
                .AsNoTracking().SingleOrDefaultAsync(ct) ?? throw new ApiProblemException(404, "Campaign not found.");
            if (programme.Status is not (ProgrammeStatus.Upcoming or ProgrammeStatus.Ongoing or ProgrammeStatus.Completed) ||
                !await db.Ngos.AnyAsync(x => x.Id == programme.NgoId && x.IsActive, ct) ||
                !await db.Causes.AnyAsync(x => x.Id == programme.CauseId && x.IsActive, ct))
                throw new ApiProblemException(404, "This campaign is no longer public.");
            if (isCampaignSandboxTest) return null;
            if (!FundraisingIsOpen(programme, now))
                throw new ApiProblemException(409, "This campaign is not currently accepting donations.");
            return programme.DonationClosesAtUtc;
        }
        var cause = await db.Causes.FromSqlInterpolated($"SELECT * FROM dbo.Causes WITH (UPDLOCK, HOLDLOCK) WHERE Id={causeId}")
            .AsNoTracking().SingleOrDefaultAsync(ct);
        if (cause is null || !cause.IsActive) throw new ApiProblemException(404, "This cause is no longer accepting donations.");
        return null;
    }

    private IQueryable<Donation> Filter(DonationQuery query, int? ownerId)
    {
        var rows = db.Donations.AsNoTracking().Where(x => ownerId == null || x.UserId == ownerId);
        if (ownerId == null || query.Currency != null)
        {
            var currency = query.Currency ?? "USD";
            rows = rows.Where(x => x.Currency == currency);
        }
        var now = UtcNow(clock);
        if (query.Status == "Expired") rows = rows.Where(x => x.Status == DonationStatus.Expired || x.Status == DonationStatus.Pending && x.ExpiresAtUtc <= now &&
            !db.PaymentTransactions.Any(p => p.DonationId == x.Id && p.CompletedAtUtc == null));
        else if (query.Status == "Pending") rows = rows.Where(x => x.Status == DonationStatus.Pending &&
            (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now || db.PaymentTransactions.Any(p => p.DonationId == x.Id && p.CompletedAtUtc == null)));
        else if (query.Status is {} status) { var code = Enum.Parse<DonationStatus>(status); rows = rows.Where(x => x.Status == code); }
        if (!string.IsNullOrWhiteSpace(query.Search)) rows = rows.Where(x => x.DonationCode.Contains(query.Search.Trim()) ||
            x.DonorName.Contains(query.Search.Trim()) || x.DonorEmail.Contains(query.Search.Trim()) ||
            (x.ProgrammeId != null ? x.Programme!.Title.Contains(query.Search.Trim()) || x.Programme.Cause.Name.Contains(query.Search.Trim()) || x.Programme.Ngo.Name.Contains(query.Search.Trim()) : x.IsGiveAidSupport ? "Donate to Give-AID".Contains(query.Search.Trim()) : x.GeneralCause!.Name.Contains(query.Search.Trim())));
        if (query.TargetType == "Programme") rows = rows.Where(x => x.ProgrammeId != null);
        else if (query.TargetType == "GiveAid") rows = rows.Where(x => x.IsGiveAidSupport);
        else if (query.TargetType == "GeneralCause") rows = rows.Where(x => x.GeneralCauseId != null);
        if (query.ProgrammeId is {} programme) rows = rows.Where(x => x.ProgrammeId == programme);
        if (query.CauseId is {} cause) rows = rows.Where(x => x.GeneralCauseId == cause || x.Programme!.CauseId == cause);
        if (query.NgoId is {} ngo) rows = rows.Where(x => x.Programme!.NgoId == ngo);
        if (query.NeedsReview is {} review) rows = rows.Where(x => db.PaymentTransactions.Any(p => p.DonationId == x.Id && p.CompletedAtUtc == null) == review);
        // The filter is labelled "Created Date (Vietnam Time)" in the admin UI.
        if (query.FromDate is {} from) { var start = DateTime.SpecifyKind(from.ToDateTime(TimeOnly.MinValue).AddHours(-7), DateTimeKind.Utc); rows = rows.Where(x => x.CreatedAtUtc >= start); }
        if (query.ToDate is {} to) { var end = DateTime.SpecifyKind(to.ToDateTime(TimeOnly.MinValue).AddDays(1).AddHours(-7), DateTimeKind.Utc); rows = rows.Where(x => x.CreatedAtUtc < end); }
        return rows;
    }
    public async Task<PagedResponse<DonationResponse>> List(DonationQuery query, int? ownerId, CancellationToken ct)
    {
        var rows = Filter(query, ownerId); var total = await rows.CountAsync(ct);
        var items = await Project(rows.OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)).ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }
    private async Task<DonationResponse> Summary(long id, int? ownerId, CancellationToken ct) =>
        await Project(db.Donations.AsNoTracking().Where(x => x.Id == id && (ownerId == null || x.UserId == ownerId))).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Your donation was not found.");
    public async Task<DonationDetailResponse> Detail(long id, int? ownerId, CancellationToken ct)
    {
        var summary = await Summary(id, ownerId, ct);
        var payments = await db.PaymentTransactions.AsNoTracking().Where(x => x.DonationId == id)
            .OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id)
            .Select(x => new PaymentResponse(x.Id, x.TransactionCode, x.DonationId, x.Amount, x.Currency, x.Status.ToString(),
                x.CardBrand, x.CardLast4, x.FailureCode, x.FailureReason == null ? null : ApiMessages.ToEnglish(x.FailureReason), x.CreatedAtUtc, x.CompletedAtUtc, x.CompletedAtUtc == null, x.Provider, x.PayPalOrderId, x.ProviderReference)).ToListAsync(ct);
        return new(summary, payments);
    }
    public async Task Cancel(long id, int? userId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = await db.Donations.FromSqlInterpolated($"SELECT * FROM dbo.Donations WITH (UPDLOCK, HOLDLOCK) WHERE Id={id}")
            .SingleOrDefaultAsync(x => userId == null || x.UserId == userId, ct) ?? throw new ApiProblemException(404, "Your donation was not found.");
        if (row.Status != DonationStatus.Pending || await db.PaymentTransactions.AnyAsync(x => x.DonationId == id && x.CompletedAtUtc == null, ct))
            throw new ApiProblemException(409, "A paid donation or a donation with a pending payment result cannot be canceled.");
        row.Status = DonationStatus.Cancelled; row.UpdatedAtUtc = UtcNow(clock);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    public async Task<DonationStatisticsResponse> Statistics(DonationQuery query, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var rows = Filter(query, null).Where(x => !x.IsCampaignSandboxTest);
        var now = UtcNow(clock);
        var paid = rows.Where(x => x.Status == DonationStatus.Paid);
        var statistics = new DonationStatisticsResponse(await rows.CountAsync(ct), await paid.CountAsync(ct),
            await rows.CountAsync(x => x.Status == DonationStatus.Pending && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now || db.PaymentTransactions.Any(p => p.DonationId == x.Id && p.CompletedAtUtc == null)), ct),
            await rows.CountAsync(x => x.Status == DonationStatus.Cancelled, ct),
            await rows.CountAsync(x => x.Status == DonationStatus.Expired || x.Status == DonationStatus.Pending && x.ExpiresAtUtc <= now && !db.PaymentTransactions.Any(p => p.DonationId == x.Id && p.CompletedAtUtc == null), ct),
            await paid.SumAsync(x => (decimal?)x.Amount, ct) ?? 0m,
            await paid.Where(x => x.ProgrammeId != null).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m,
            await paid.Where(x => x.GeneralCauseId != null).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m,
            await paid.Where(x => x.UserId != null).Select(x => x.UserId).Distinct().CountAsync(ct),
            await rows.CountAsync(x => db.PaymentTransactions.Any(p => p.DonationId == x.Id && p.CompletedAtUtc == null), ct),
            await paid.Where(x => x.IsGiveAidSupport).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m);
        await tx.CommitAsync(ct);
        return statistics;
    }
    public async Task<PagedResponse<DonationBreakdownResponse>> Breakdown(DonationBreakdownQuery query, CancellationToken ct)
    {
        var byCause = query.GroupBy == "Cause"; var byNgo = query.GroupBy == "Ngo"; var byProgramme = query.GroupBy == "Programme";
        var groups = Filter(query, null).Where(x => x.Status == DonationStatus.Paid && !x.IsCampaignSandboxTest).GroupBy(x => new
        {
            x.IsGiveAidSupport,
            ProgrammeId = byProgramme ? x.ProgrammeId : null,
            CauseId = byCause || byProgramme ? (x.ProgrammeId != null ? (int?)x.Programme!.CauseId : x.GeneralCauseId) : null,
            NgoId = byNgo || byProgramme ? (x.ProgrammeId != null ? (int?)x.Programme!.NgoId : null) : null,
            Name = x.IsGiveAidSupport ? "Donate to Give-AID" : byCause ? (x.ProgrammeId != null ? x.Programme!.Cause.Name : x.GeneralCause!.Name) :
                byNgo ? (x.ProgrammeId != null ? x.Programme!.Ngo.Name : "Cause Fund without an Assigned Organization") :
                (x.ProgrammeId != null ? x.Programme!.Title : x.GeneralCause!.Name),
            CauseName = byCause || byProgramme ? (x.ProgrammeId != null ? x.Programme!.Cause.Name : x.GeneralCause!.Name) : null,
            NgoName = byNgo || byProgramme ? (x.ProgrammeId != null ? x.Programme!.Ngo.Name : null) : null
        }).Select(g => new
        {
            g.Key.ProgrammeId, g.Key.CauseId, g.Key.NgoId, g.Key.Name, g.Key.CauseName, g.Key.NgoName, g.Key.IsGiveAidSupport,
            PaidAmount = g.Sum(x => x.Amount), ProgrammePaidAmount = g.Sum(x => x.ProgrammeId != null ? x.Amount : 0m),
            GeneralCausePaidAmount = g.Sum(x => x.GeneralCauseId != null ? x.Amount : 0m), PaidCount = g.Count()
        });
        var total = await groups.CountAsync(ct);
        var items = await groups.OrderByDescending(x => x.PaidAmount).ThenBy(x => x.Name).ThenBy(x => x.CauseId).ThenBy(x => x.NgoId).ThenBy(x => x.ProgrammeId)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(x => new DonationBreakdownResponse(x.ProgrammeId, x.CauseId, x.NgoId, x.Name, x.CauseName, x.NgoName, x.PaidAmount, x.ProgrammePaidAmount, x.GeneralCausePaidAmount, x.PaidCount, x.IsGiveAidSupport)).ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }
}
