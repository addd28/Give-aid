using System.Net.Http.Json;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class EligibleCampaignCatalogueTests
{
    [SqlServerFact]
    public async Task PublicDonationCatalogueContainsOnlyOpenUsdCampaignsWhileAdminCanReviewExpiredOnes()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var s = await CompletionScenario.Open();
        using var visitor = s.Factory.CreateClient(); using var admin = s.Client(s.Admin);
        await using var db = s.Inner.Context();
        var campaign = await db.Programmes.SingleAsync(x => x.Id == s.Inner.ProgrammeId, ct);
        var now = s.Inner.Clock.GetUtcNow().UtcDateTime;
        var query = $"?ngoId={campaign.NgoId}&acceptsDonations=true";
        Assert.Equal(campaign.Id, Assert.Single((await visitor.GetFromJsonAsync<PagedResponse<ProgrammeResponse>>("/api/programmes" + query, ct))!.Items).Id);
        foreach (var state in new[] { "Expired", "NotOpen", "VND", "Disabled", "Draft" })
        {
            campaign.Status = state == "Draft" ? ProgrammeStatus.Draft : ProgrammeStatus.Ongoing;
            campaign.Currency = state == "VND" ? "VND" : "USD";
            campaign.AcceptsDonations = state != "Disabled";
            campaign.DonationOpensAtUtc = state == "NotOpen" ? now.AddDays(1) : now.AddDays(-2);
            campaign.DonationClosesAtUtc = state == "Expired" ? now.AddDays(-1) : now.AddDays(2);
            await db.SaveChangesAsync(ct);
            Assert.Empty((await visitor.GetFromJsonAsync<PagedResponse<ProgrammeResponse>>("/api/programmes" + query, ct))!.Items);
            if (state == "Expired")
                Assert.Contains((await admin.GetFromJsonAsync<PagedResponse<ProgrammeResponse>>("/api/admin/programmes" + query, ct))!.Items, x => x.Id == campaign.Id);
        }
    }
}
