using System.Net;
using System.Net.Http.Json;
using GiveAid.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class Phase07IntegrationTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [SqlServerFact]
    public async Task AdminCreatesDestination_UserPaysRetriesAndOwnsHistory_AdminPublishesResult_PublicSeesExactProgress()
    {
        await using var app = await FinancialScenario.Open();
        var tag = "qa07-" + Guid.NewGuid().ToString("N");
        using var admin = app.Client(await app.Promote(await app.Register()));
        using var owner = app.Client(await app.Register());
        using var stranger = app.Client(await app.Register());
        using var visitor = app.Factory.CreateClient();
        var baseline = (await admin.GetFromJsonAsync<DonationStatisticsResponse>("/api/admin/donations/statistics?currency=VND", Ct))!;
        try
        {
            var ngo = await Create<NgoResponse>(admin, "/api/admin/ngos", new NgoRequest { Name = tag, Slug = tag, Description = "NGO tích hợp" });
            var cause = await Create<CauseResponse>(admin, "/api/admin/causes", new CauseRequest { Name = tag, Slug = tag });
            var now = app.Clock.GetUtcNow().UtcDateTime;
            var programme = await Create<ProgrammeResponse>(admin, "/api/admin/programmes", new ProgrammeRequest
            {
                NgoId = ngo.Id, CauseId = cause.Id, Title = tag, Slug = tag, Description = "Chương trình kiểm thử toàn luồng",
                Status = "Ongoing", StartsAtUtc = now.AddHours(-1), EndsAtUtc = now.AddDays(1), AcceptsDonations = true,
                DonationOpensAtUtc = now.AddHours(-1), DonationClosesAtUtc = now.AddDays(1), TargetAmount = 100m, Currency = "VND"
            });
            Assert.Equal(0m, programme.RaisedAmount);
            var first = await Create<DonationResponse>(owner, "/api/donations", new CreateDonationRequest { Currency = "VND", ProgrammeId = programme.Id, Amount = 100.25m, IsAnonymous = true, IdempotencyKey = Guid.NewGuid().ToString("N") });
            Assert.Equal(HttpStatusCode.OK, (await owner.PostAsJsonAsync($"/api/donations/{first.Id}/payments", Card(first.Amount), Ct)).StatusCode);
            var second = await Create<DonationResponse>(owner, "/api/donations", new CreateDonationRequest { Currency = "VND", ProgrammeId = programme.Id, Amount = 50.50m, IdempotencyKey = Guid.NewGuid().ToString("N") });
            using var failed = await owner.PostAsJsonAsync($"/api/donations/{second.Id}/payments", Card(second.Amount, "4000000000000002"), Ct);
            Assert.Equal("Failed", (await failed.Content.ReadFromJsonAsync<PaymentResponse>(Ct))!.Status);
            Assert.Equal(100.25m, (await visitor.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{tag}", Ct))!.RaisedAmount);
            Assert.Equal(HttpStatusCode.OK, (await owner.PostAsJsonAsync($"/api/donations/{second.Id}/payments", Card(second.Amount), Ct)).StatusCode);
            var general = await Create<DonationResponse>(owner, "/api/donations", new CreateDonationRequest { Currency = "VND", GeneralCauseId = cause.Id, Amount = 25m, IdempotencyKey = Guid.NewGuid().ToString("N") });
            await owner.PostAsJsonAsync($"/api/donations/{general.Id}/payments", Card(general.Amount), Ct);

            var publicProgramme = (await visitor.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{tag}", Ct))!;
            Assert.Equal(150.75m, publicProgramme.RaisedAmount); Assert.Equal(1, publicProgramme.DonorCount);
            Assert.True(publicProgramme.RaisedAmount > publicProgramme.TargetAmount);
            var history = (await owner.GetFromJsonAsync<PagedResponse<DonationResponse>>("/api/donations", Ct))!;
            Assert.Equal(3, history.TotalCount); Assert.All(history.Items, x => Assert.Equal("Paid", x.Status));
            var retry = (await owner.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{second.Id}", Ct))!;
            Assert.Equal(2, retry.Payments.Count); Assert.Single(retry.Payments, x => x.Status == "Succeeded");
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/donations/{first.Id}", Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsJsonAsync($"/api/donations/{first.Id}/payments", Card(first.Amount), Ct)).StatusCode);
            Assert.Empty((await stranger.GetFromJsonAsync<PagedResponse<DonationResponse>>("/api/donations", Ct))!.Items);
            Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/admin/donations", Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/donations", Ct)).StatusCode);

            var result = await Create<ProgrammeUpdateResponse>(admin, $"/api/admin/programmes/{programme.Id}/updates", new ProgrammeUpdateRequest
            { Title = "Kết quả đã kiểm chứng", Content = "150.75 VND từ hai khoản chương trình, không cộng 25 VND quỹ chung.", UpdateType = "Result" });
            Assert.Empty((await visitor.GetFromJsonAsync<PagedResponse<ProgrammeUpdateResponse>>($"/api/programmes/{tag}/updates", Ct))!.Items);
            using var publish = await admin.PutAsJsonAsync($"/api/admin/programmes/{programme.Id}/updates/{result.Id}", new ProgrammeUpdateRequest
            { Title = result.Title, Content = result.Content, UpdateType = "Result", IsPublished = true, RowVersion = result.RowVersion }, Ct);
            Assert.Equal(HttpStatusCode.OK, publish.StatusCode);
            var timeline = (await visitor.GetFromJsonAsync<PagedResponse<ProgrammeUpdateResponse>>($"/api/programmes/{tag}/updates", Ct))!;
            Assert.Equal(result.Content, Assert.Single(timeline.Items).Content); Assert.True(timeline.Items[0].IsPublished);
            var statistics = (await admin.GetFromJsonAsync<DonationStatisticsResponse>("/api/admin/donations/statistics?currency=VND", Ct))!;
            Assert.Equal(baseline.PaidAmount + 175.75m, statistics.PaidAmount); Assert.Equal(baseline.ProgrammePaidAmount + 150.75m, statistics.ProgrammePaidAmount); Assert.Equal(baseline.GeneralCausePaidAmount + 25m, statistics.GeneralCausePaidAmount);
        }
        finally
        {
            // Delete only newly API-created destinations carrying this exact random tag.
            // The FinancialScenario below separately cleans its own random-tagged users.
            await using var db = app.Context();
            var programmeIds = db.Programmes.Where(x => x.Slug == tag).Select(x => x.Id);
            var causeIds = db.Causes.Where(x => x.Slug == tag).Select(x => x.Id);
            var donationIds = db.Donations.Where(x => x.ProgrammeId != null && programmeIds.Contains(x.ProgrammeId.Value) ||
                x.GeneralCauseId != null && causeIds.Contains(x.GeneralCauseId.Value)).Select(x => x.Id);
            await db.PaymentTransactions.Where(x => donationIds.Contains(x.DonationId)).ExecuteDeleteAsync(Ct);
            await db.Donations.Where(x => donationIds.Contains(x.Id)).ExecuteDeleteAsync(Ct);
            await db.ProgrammeUpdates.Where(x => programmeIds.Contains(x.ProgrammeId)).ExecuteDeleteAsync(Ct);
            await db.Programmes.Where(x => x.Slug == tag).ExecuteDeleteAsync(Ct);
            await db.Causes.Where(x => x.Slug == tag).ExecuteDeleteAsync(Ct);
            await db.Ngos.Where(x => x.Slug == tag).ExecuteDeleteAsync(Ct);
        }
    }
    private static StartPaymentRequest Card(decimal amount, string number = "4242424242424242") => new()
    { Amount = amount, Number = number, Holder = "QA TEST", ExpiryMonth = 12, ExpiryYear = 2099, Cvv = "123", IdempotencyKey = Guid.NewGuid().ToString("N") };
    private static async Task<T> Create<T>(HttpClient client, string path, object input)
    {
        using var response = await client.PostAsJsonAsync(path, input, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode); return (await response.Content.ReadFromJsonAsync<T>(Ct))!;
    }
}
