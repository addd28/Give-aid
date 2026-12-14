using System.Net;
using System.Net.Http.Json;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class PublicTransparencyTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [SqlServerFact]
    public async Task PublicHistory_ProtectsAnonymousIdentityAndExportsOnlyPaidRows()
    {
        await using var app = await ApiScenario.Open();
        await using var db = app.Context();
        var ngo = await db.Ngos.FirstAsync(x => x.IsActive, Ct);
        var cause = await db.Causes.FirstAsync(x => x.IsActive, Ct);
        var programme = new Programme { NgoId = ngo.Id, CauseId = cause.Id, Title = "Public transparency test", Currency = "USD",
            Slug = $"transparency-{Guid.NewGuid():N}", Description = "Test only", Status = ProgrammeStatus.Ongoing,
            StartsAtUtc = DateTime.UtcNow.AddDays(-1), EndsAtUtc = DateTime.UtcNow.AddDays(1), CreatedAtUtc = DateTime.UtcNow };
        db.Programmes.Add(programme); await db.SaveChangesAsync(Ct);
        var user = await app.Register();
        var baseline = (await app.Client.GetFromJsonAsync<PublicStatisticsResponse>("/api/statistics", Ct))!;
        var donors = new[] { ("PrivateHiddenName", true, 10.25m, DonationStatus.Paid),
            ("=HYPERLINK(\"https://example.invalid\")", false, 20.50m, DonationStatus.Paid),
            ("UnpaidName", false, 999m, DonationStatus.Pending) };
        foreach (var (name, isAnonymous, amount, status) in donors)
            db.Donations.Add(new Donation { UserId = user.User.Id, DonorName = name, DonorEmail = "private@example.invalid",
                ProgrammeId = programme.Id, Currency = "USD", IsAnonymous = isAnonymous, Amount = amount, Status = status,
                CreatedAtUtc = DateTime.UtcNow.AddMinutes(-1), PaidAtUtc = status == DonationStatus.Paid ? DateTime.UtcNow : null,
                IdempotencyKey = Guid.NewGuid().ToString("N"), RequestHash = new string('A', 64) });
        var legacy = new Donation { UserId = user.User.Id, DonorName = "Legacy VND Donor", DonorEmail = "legacy@example.invalid",
            ProgrammeId = programme.Id, Currency = "VND", Amount = 125000m, Status = DonationStatus.Paid,
            CreatedAtUtc = DateTime.UtcNow, PaidAtUtc = DateTime.UtcNow,
            IdempotencyKey = Guid.NewGuid().ToString("N"), RequestHash = new string('B', 64) };
        db.Donations.Add(legacy);
        await db.SaveChangesAsync(Ct);
        app.Client.DefaultRequestHeaders.Authorization = null;
        var path = $"/api/programmes/{programme.Slug}/donations";
        var response = await app.Client.GetAsync(path + "?pageSize=1", Ct);
        var json = await response.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("donorEmail", json); Assert.DoesNotContain("userId", json);
        Assert.DoesNotContain("guest", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("donationCode", json); Assert.DoesNotContain("message", json);
        var first = (await response.Content.ReadFromJsonAsync<PagedResponse<PublicDonationResponse>>(Ct))!;
        Assert.Equal(2, first.TotalCount); Assert.Single(first.Items);
        Assert.All(first.Items, row => Assert.Equal("USD", row.Currency));
        var legacySearch = (await app.Client.GetFromJsonAsync<PagedResponse<PublicDonationResponse>>(path + "?search=Legacy", Ct))!;
        Assert.Equal(0, legacySearch.TotalCount); Assert.Empty(legacySearch.Items);
        var storedLegacy = await db.Donations.AsNoTracking().SingleAsync(x => x.Id == legacy.Id, Ct);
        Assert.Equal("VND", storedLegacy.Currency); Assert.Equal(125000m, storedLegacy.Amount);
        var second = (await app.Client.GetFromJsonAsync<PagedResponse<PublicDonationResponse>>(path + "?pageSize=1&page=2", Ct))!;
        Assert.NotEqual(first.Items[0].DonorName, second.Items[0].DonorName);
        var hiddenSearch = (await app.Client.GetFromJsonAsync<PagedResponse<PublicDonationResponse>>(path + "?search=PrivateHiddenName", Ct))!;
        Assert.Empty(hiddenSearch.Items);
        var anonymous = (await app.Client.GetFromJsonAsync<PagedResponse<PublicDonationResponse>>(path + "?anonymous=true", Ct))!;
        Assert.Equal("Anonymous Donor", Assert.Single(anonymous.Items).DonorName);
        Assert.Equal(10.25m, anonymous.Items[0].Amount);
        var amountFilter = (await app.Client.GetFromJsonAsync<PagedResponse<PublicDonationResponse>>(path + "?minAmount=11&maxAmount=21", Ct))!;
        Assert.Equal(20.50m, Assert.Single(amountFilter.Items).Amount);
        var tomorrow = DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd");
        var yesterday = DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd");
        Assert.Empty((await app.Client.GetFromJsonAsync<PagedResponse<PublicDonationResponse>>(path + "?fromDate=" + tomorrow, Ct))!.Items);
        Assert.Empty((await app.Client.GetFromJsonAsync<PagedResponse<PublicDonationResponse>>(path + "?toDate=" + yesterday, Ct))!.Items);
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.GetAsync(path + "?minAmount=20&maxAmount=10", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.GetAsync(path + "?minAmount=0.001", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.GetAsync(path + $"?fromDate={tomorrow}&toDate={yesterday}", Ct)).StatusCode);
        var filteredCsv = await app.Client.GetStringAsync(path + "/export?anonymous=true&maxAmount=10.25", Ct);
        Assert.Contains("Anonymous Donor", filteredCsv); Assert.DoesNotContain("HYPERLINK", filteredCsv);
        var export = await app.Client.GetAsync(path + "/export", Ct);
        Assert.Equal("text/csv", export.Content.Headers.ContentType!.MediaType);
        var csv = await export.Content.ReadAsStringAsync(Ct);
        Assert.Contains("Anonymous Donor", csv); Assert.Contains("\"'=HYPERLINK", csv);
        Assert.DoesNotContain("Legacy VND Donor", csv); Assert.DoesNotContain(",VND,", csv);
        Assert.DoesNotContain("PrivateHiddenName", csv); Assert.DoesNotContain("private@example.invalid", csv);
        Assert.DoesNotContain("UnpaidName", csv); Assert.Contains("20.50", csv);
        var stats = (await app.Client.GetFromJsonAsync<PublicStatisticsResponse>("/api/statistics", Ct))!;
        Assert.Equal(baseline.TotalDonations + 30.75m, stats.TotalDonations);
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.GetAsync(path + "?pageSize=51", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.GetAsync(path + "?page=0", Ct)).StatusCode);
        programme.Status = ProgrammeStatus.Draft; await db.SaveChangesAsync(Ct);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync(path, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync(path + "/export", Ct)).StatusCode);
        stats = (await app.Client.GetFromJsonAsync<PublicStatisticsResponse>("/api/statistics", Ct))!;
        Assert.Equal(baseline.TotalDonations, stats.TotalDonations);
    }
}
