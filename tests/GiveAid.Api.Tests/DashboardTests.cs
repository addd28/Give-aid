using System.Net;
using System.Net.Http.Json;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class DashboardTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [SqlServerFact]
    public async Task Dashboard_PaidAmountsAndMemberScopeRemainExact()
    {
        await using var app = await ApiScenario.Open();
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.Client.GetAsync("/api/admin/dashboard", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.Client.GetAsync("/api/dashboard/me", Ct)).StatusCode);
        await app.AsAdmin();
        var baseline = (await app.Client.GetFromJsonAsync<AdminDashboardResponse>("/api/admin/dashboard", Ct))!;
        var owner = await app.Register(); var other = await app.Register();
        await using var db = app.Context();
        var programme = await db.Programmes.FirstAsync(Ct);
        var cause = await db.Causes.FirstAsync(Ct);
        var now = DateTime.UtcNow;
        Donation Row(int? user, decimal amount, bool general = false, bool expired = false) => new() {
            UserId = user, DonorName = user == owner.User.Id ? "Owner private name" : "Other private name", DonorEmail = "private@example.invalid",
            ProgrammeId = general ? null : programme.Id, GeneralCauseId = general ? cause.Id : null,
            Amount = amount, Currency = "USD", Status = expired ? DonationStatus.Pending : DonationStatus.Paid,
            CreatedAtUtc = now.AddHours(-1), PaidAtUtc = expired ? null : now, ExpiresAtUtc = expired ? now.AddMinutes(-1) : null,
            IdempotencyKey = Guid.NewGuid().ToString("N"), RequestHash = new string('A', 64),
            GuestCheckoutHash = user == null ? new string('B', 64) : null,
            GuestAccessTokenHash = user == null ? new string('C', 64) : null,
            GuestAccessExpiresAtUtc = user == null ? now.AddDays(30) : null,
        };
        db.Donations.AddRange(Row(owner.User.Id, .1m), Row(owner.User.Id, .2m, true), Row(null, .3m), Row(other.User.Id, 999m, expired: true), Row(owner.User.Id, 5m, expired: true));
        db.SupportQueries.AddRange(new SupportQuery { UserId = owner.User.Id, Subject = "Owner question", Content = "Private owner content", CreatedAtUtc = now },
            new SupportQuery { UserId = other.User.Id, Subject = "Other private question", Content = "Private other content", CreatedAtUtc = now });
        await db.SaveChangesAsync(Ct);
        var admin = (await app.Client.GetFromJsonAsync<AdminDashboardResponse>("/api/admin/dashboard", Ct))!;
        Assert.Equal(baseline.Donations.PaidAmount + .6m, admin.Donations.PaidAmount);
        Assert.Equal(baseline.Donations.ProgrammePaidAmount + .4m, admin.Donations.ProgrammePaidAmount);
        Assert.Equal(baseline.Donations.GeneralCausePaidAmount + .2m, admin.Donations.GeneralCausePaidAmount);
        Assert.Equal(baseline.Donations.PaidCount + 3, admin.Donations.PaidCount);
        Assert.Equal(admin.Donations.PaidAmount, admin.Donations.ProgrammePaidAmount + admin.Donations.GeneralCausePaidAmount);
        Assert.Equal(7, admin.GivingTrend.Count);
        Assert.Equal(baseline.GivingTrend.Sum(x => x.Amount) + .6m, admin.GivingTrend.Sum(x => x.Amount));
        Assert.Equal(now.AddHours(7).ToString("yyyy-MM-dd"), admin.GivingTrend[^1].Date);
        app.Authorize(owner);
        Assert.Equal(HttpStatusCode.Forbidden, (await app.Client.GetAsync("/api/admin/dashboard", Ct)).StatusCode);
        using var response = await app.Client.GetAsync($"/api/dashboard/me?userId={other.User.Id}", Ct);
        var member = (await response.Content.ReadFromJsonAsync<MemberDashboardResponse>(Ct))!;
        Assert.Equal(.3m, member.Donations.PaidAmount); Assert.Equal(2, member.Donations.PaidCount);
        Assert.Equal(1, member.Donations.ExpiredCount); Assert.Equal(0, member.Donations.PendingCount);
        Assert.Equal(3, member.RecentDonations.Count);
        Assert.All(member.RecentDonations, row => Assert.Equal("Owner private name", row.DonorName));
        Assert.Equal("Owner question", Assert.Single(member.RecentQueries).Subject);
        Assert.DoesNotContain("Other private", await response.Content.ReadAsStringAsync(Ct));
        Assert.DoesNotContain("donorEmail", await response.Content.ReadAsStringAsync(Ct));
        Assert.True(response.Headers.CacheControl?.NoStore);
    }
}
