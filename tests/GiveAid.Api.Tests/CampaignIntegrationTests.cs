using System.Net;
using System.Net.Http.Json;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class CampaignIntegrationTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [SqlServerFact]
    public async Task CampaignListing_SortsFiltersAndPagesPaidTotalsWithoutLeakingDrafts()
    {
        await using var app = await ApiScenario.Open(); await app.AsAdmin();
        var tag = "campaign-test-" + Guid.NewGuid().ToString("N");
        var ngo = await app.Post<NgoResponse>("/api/admin/ngos", new NgoRequest { Name = tag, Slug = tag });
        var cause = await app.Post<CauseResponse>("/api/admin/causes", new CauseRequest { Name = tag, Slug = tag });
        var now = DateTime.UtcNow;
        ProgrammeRequest Input(string suffix, int starts, int closes, string currency) => new()
        {
            NgoId = ngo.Id, CauseId = cause.Id, Title = tag + suffix, Slug = tag + suffix,
            Description = "Integration test", Status = "Upcoming", StartsAtUtc = now.AddDays(starts), EndsAtUtc = now.AddDays(20),
            AcceptsDonations = true, DonationOpensAtUtc = now.AddDays(-1), DonationClosesAtUtc = now.AddDays(closes),
            Currency = currency, TargetAmount = currency == "VND" ? 2_595_900m : 100m
        };
        var first = await app.Post<ProgrammeResponse>("/api/admin/programmes", Input("-a", 2, 1, "VND"));
        var second = await app.Post<ProgrammeResponse>("/api/admin/programmes", Input("-b", 1, 5, "USD"));
        var donor = await app.Register();
        await using var db = app.Context();
        var firstEntity = await db.Programmes.SingleAsync(x => x.Id == first.Id, Ct);
        var secondEntity = await db.Programmes.SingleAsync(x => x.Id == second.Id, Ct);
        firstEntity.CreatedAtUtc = now.AddDays(-5); secondEntity.CreatedAtUtc = now.AddDays(-1);
        foreach (var (id, currency, amount, status) in new[] { (first.Id, "VND", 259_590m, DonationStatus.Paid), (second.Id, "USD", 20.50m, DonationStatus.Paid), (first.Id, "VND", 9_000_000m, DonationStatus.Pending) })
            db.Donations.Add(new Donation { UserId = donor.User.Id, DonorName = donor.User.FullName, DonorEmail = donor.User.Email,
                ProgrammeId = id, Currency = currency, Amount = amount, Status = status, CreatedAtUtc = now.AddMinutes(-1),
                PaidAtUtc = status == DonationStatus.Paid ? now : null, IdempotencyKey = Guid.NewGuid().ToString("N"), RequestHash = new string('B', 64) });
        await db.SaveChangesAsync(Ct);
        var basePath = $"/api/programmes?ngoId={ngo.Id}&causeId={cause.Id}&pageSize=1";
        foreach (var (sort, expected) in new[] { ("soonest", second.Id), ("newest", second.Id), ("ending-soon", first.Id), ("most-funded", second.Id) })
        {
            var page = (await app.Client.GetFromJsonAsync<PagedResponse<ProgrammeResponse>>(basePath + "&sort=" + sort, Ct))!;
            Assert.Equal(2, page.TotalCount); Assert.Equal(expected, Assert.Single(page.Items).Id);
            Assert.Equal(ngo.Slug, page.Items[0].NgoSlug);
        }
        var next = (await app.Client.GetFromJsonAsync<PagedResponse<ProgrammeResponse>>(basePath + "&sort=most-funded&page=2", Ct))!;
        var legacy = Assert.Single(next.Items);
        Assert.Equal(first.Id, legacy.Id);
        Assert.Equal("VND", legacy.Currency);
        Assert.Equal(259_590m, legacy.RaisedAmount);
        Assert.DoesNotContain("\"usdEstimate\"", await app.Client.GetStringAsync(basePath + "&sort=most-funded&page=2", Ct));
        var legacyHtml = (await app.Client.GetFromJsonAsync<GiveAid.Api.Services.PublicDocument>($"/api/site-document?path=%2Fprogrammes%2F{first.Slug}", Ct))!;
        Assert.Contains("Amount Raised: VND 259,590.00 · Fundraising Goal: VND 2,595,900.00", legacyHtml.Html);
        var search = (await app.Client.GetFromJsonAsync<PagedResponse<ProgrammeResponse>>(basePath + "&search=" + first.Title, Ct))!;
        Assert.Equal(first.Id, Assert.Single(search.Items).Id);
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.GetAsync(basePath + "&sort=invalid", Ct)).StatusCode);
        firstEntity.Status = ProgrammeStatus.Draft; await db.SaveChangesAsync(Ct);
        app.Client.DefaultRequestHeaders.Authorization = null;
        var publicRows = (await app.Client.GetFromJsonAsync<PagedResponse<ProgrammeResponse>>(basePath + "&sort=most-funded", Ct))!;
        Assert.Equal(1, publicRows.TotalCount); Assert.Equal(second.Id, Assert.Single(publicRows.Items).Id);
        Assert.Equal(20.50m, publicRows.Items[0].RaisedAmount);
        Assert.Equal("USD", publicRows.Items[0].Currency);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/programmes/{first.Slug}", Ct)).StatusCode);
    }
}
