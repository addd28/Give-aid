using System.Globalization;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

// Read-only, bounded projections. Member queries always use the authenticated subject.
public sealed class DashboardService(GiveAidDbContext db, TimeProvider clock)
{
    private IQueryable<Donation> Donations(int? owner) => db.Donations.AsNoTracking().Where(x =>
        !x.IsCampaignSandboxTest && x.Currency == "USD" && (owner == null || x.UserId == owner));

    private async Task<DonationStatisticsResponse> Money(int? owner, DateTime now, CancellationToken ct)
    {
        // Match donation-list expiry: an unfinished payment keeps a pending donation open.
        var rows = Donations(owner).Select(x => new {
            Status = x.Status == DonationStatus.Pending && x.ExpiresAtUtc <= now &&
                !db.PaymentTransactions.Any(p => p.DonationId == x.Id && p.CompletedAtUtc == null) ? DonationStatus.Expired : x.Status,
            x.Amount, x.ProgrammeId, x.GeneralCauseId, x.IsGiveAidSupport
        });
        // Monetary sums and their programme/general split come from the same SQL aggregate.
        var groups = await rows.GroupBy(x => x.Status).Select(g => new {
            Status = g.Key, Count = g.Count(), Amount = g.Sum(x => x.Amount),
            Programme = g.Sum(x => x.ProgrammeId != null ? x.Amount : 0m),
            General = g.Sum(x => x.GeneralCauseId != null ? x.Amount : 0m), Support = g.Sum(x => x.IsGiveAidSupport ? x.Amount : 0m)
        }).ToListAsync(ct);
        var paid = groups.SingleOrDefault(x => x.Status == DonationStatus.Paid);
        int Count(DonationStatus status) => groups.SingleOrDefault(x => x.Status == status)?.Count ?? 0;
        var donors = await Donations(owner).Where(x => x.Status == DonationStatus.Paid && x.UserId != null)
            .Select(x => x.UserId).Distinct().CountAsync(ct);
        return new(groups.Sum(x => x.Count), Count(DonationStatus.Paid), Count(DonationStatus.Pending),
            Count(DonationStatus.Cancelled), Count(DonationStatus.Expired), paid?.Amount ?? 0m,
            paid?.Programme ?? 0m, paid?.General ?? 0m, donors, GiveAidPaidAmount: paid?.Support ?? 0m);
    }

    private Task<List<DashboardDonation>> RecentDonations(int? owner, DateTime now, CancellationToken ct) => db.Donations.AsNoTracking()
        .Where(x => !x.IsCampaignSandboxTest && (owner == null || x.UserId == owner))
        .OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id).Take(5)
        .Select(x => new DashboardDonation(x.Id, x.DonationCode, x.DonorName,
            x.IsGiveAidSupport ? "Donate to Give-AID" : x.ProgrammeId != null ? x.Programme!.Title : x.GeneralCause!.Name,
            x.Status == DonationStatus.Pending && x.ExpiresAtUtc <= now &&
                !db.PaymentTransactions.Any(p => p.DonationId == x.Id && p.CompletedAtUtc == null) ? "Expired" : x.Status.ToString(),
            x.CreatedAtUtc, x.Amount, x.Currency)).ToListAsync(ct);

    private Task<List<DashboardQuery>> RecentQueries(int? owner, CancellationToken ct) => db.SupportQueries.AsNoTracking()
        .Where(x => (owner == null || x.UserId == owner) && (x.Status == SupportQueryStatus.Open || x.Status == SupportQueryStatus.InProgress))
        .OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id).Take(4)
        .Select(x => new DashboardQuery(x.Id, x.Subject, x.User.FullName, x.Status.ToString(), x.CreatedAtUtc)).ToListAsync(ct);

    public async Task<AdminDashboardResponse> Admin(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var money = await Money(null, now, ct);
        var users = await db.Users.CountAsync(ct);
        var activeUsers = await db.Users.CountAsync(x => x.IsActive, ct);
        var ngos = await db.Ngos.CountAsync(x => x.IsActive, ct);
        var partners = await db.Partners.CountAsync(x => x.IsActive, ct);
        var drafts = await db.ContentPages.CountAsync(x => !x.IsPublished, ct);
        var registrations = await db.ProgrammeRegistrations.CountAsync(x => x.Status == RegistrationStatus.Pending, ct);
        var queries = await db.SupportQueries.CountAsync(x => x.Status == SupportQueryStatus.Open || x.Status == SupportQueryStatus.InProgress, ct);
        var processing = await db.PaymentTransactions.CountAsync(x => x.Status == PaymentStatus.Processing && !x.Donation.IsCampaignSandboxTest, ct);
        var programmes = await db.Programmes.GroupBy(x => x.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync(ct);

        // Vietnam has a fixed UTC+7 offset. Group by the visitor-facing calendar day.
        var today = now.AddHours(7).Date;
        var from = today.AddDays(-6).AddHours(-7);
        var daily = await Donations(null).Where(x => x.Status == DonationStatus.Paid && x.PaidAtUtc >= from && x.PaidAtUtc <= now)
            .GroupBy(x => x.PaidAtUtc!.Value.AddHours(7).Date)
            .Select(g => new { Date = g.Key, Count = g.Count(), Amount = g.Sum(x => x.Amount) }).ToListAsync(ct);
        var trend = Enumerable.Range(0, 7).Select(i => {
            var date = today.AddDays(i - 6); var day = daily.SingleOrDefault(x => x.Date == date);
            return new DashboardDay(date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), day?.Count ?? 0, day?.Amount ?? 0m);
        }).ToArray();
        return new(now, money, users, activeUsers, ngos, partners, drafts, registrations, queries, processing,
            Enum.GetValues<ProgrammeStatus>().Select(s => new DashboardCount(s.ToString(), programmes.SingleOrDefault(x => x.Status == s)?.Count ?? 0)).ToArray(),
            trend, await RecentDonations(null, now, ct), await RecentQueries(null, ct));
    }

    public async Task<MemberDashboardResponse> Member(int userId, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var money = await Money(userId, now, ct);
        var registrations = db.ProgrammeRegistrations.AsNoTracking().Where(x => x.UserId == userId);
        var total = await registrations.CountAsync(ct);
        var pending = await registrations.CountAsync(x => x.Status == RegistrationStatus.Pending, ct);
        var queries = await db.SupportQueries.CountAsync(x => x.UserId == userId &&
            (x.Status == SupportQueryStatus.Open || x.Status == SupportQueryStatus.InProgress), ct);
        var activities = await registrations.Where(x => (x.Status == RegistrationStatus.Approved || x.Status == RegistrationStatus.Pending) &&
            (x.Programme.Status == ProgrammeStatus.Upcoming || x.Programme.Status == ProgrammeStatus.Ongoing) && x.Programme.EndsAtUtc > now)
            .OrderBy(x => x.Programme.StartsAtUtc).ThenBy(x => x.Id).Take(4)
            .Select(x => new DashboardActivity(x.Id, x.Programme.Title, x.Programme.Slug, x.Status.ToString(),
                x.Programme.StartsAtUtc, x.Programme.EndsAtUtc, x.Programme.Location)).ToListAsync(ct);
        return new(now, money, total, pending, queries, await RecentDonations(userId, now, ct), activities, await RecentQueries(userId, ct));
    }
}
