using System.Net;
using System.Net.Http.Json;
using GiveAid.Api.DTOs;
using GiveAid.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class AdminDonationReportingTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static StartPaymentRequest Card(decimal amount, string number = "4242424242424242") => new()
    { Amount = amount, Number = number, Holder = "REPORT TEST", ExpiryMonth = 12, ExpiryYear = 2099, Cvv = "123", IdempotencyKey = Guid.NewGuid().ToString("N") };
    private static async Task Pay(HttpClient client, DonationResponse donation, string number = "4242424242424242")
    {
        using var reply = await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", Card(donation.Amount, number), Ct);
        Assert.True(reply.IsSuccessStatusCode);
    }

    [SqlServerFact]
    public async Task Breakdown_SqlSumsPaidOnly_SeparatesGeneralFundsAndIncludesGuest_WithoutDoubleCounting()
    {
        await using var app = await FinancialScenario.Open(); var auth = await app.Register(); using var owner = app.Client(auth);
        using var admin = app.Client(await app.Promote(await app.Register()));
        var programme = await app.Donate(owner, 100.25m); await Pay(owner, programme);
        var general = await app.Donate(owner, 50.50m, general: true); await Pay(owner, general);
        await app.Donate(owner, 30m);
        var failed = await app.Donate(owner, 20m); await Pay(owner, failed, "4000000000000002");
        var unknown = await app.Donate(owner, 40m); await Pay(owner, unknown, "4000000000009995");
        using var guest = app.Factory.CreateClient();
        using var checkoutReply = await guest.PostAsJsonAsync("/api/guest-donations/checkout", new {}, Ct);
        var checkout = (await checkoutReply.Content.ReadFromJsonAsync<GuestCheckoutResponse>(Ct))!;
        guest.DefaultRequestHeaders.Add(GuestDonationAccess.CheckoutHeader, checkout.CheckoutToken);
        using var create = await guest.PostAsJsonAsync("/api/guest-donations", new CreateDonationRequest { Currency = "VND", ProgrammeId = app.ProgrammeId, Amount = 7.75m, DonorName = "Report Guest", DonorEmail = "report-guest@example.invalid", IdempotencyKey = Guid.NewGuid().ToString("N") }, Ct);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var guestDonation = (await create.Content.ReadFromJsonAsync<DonationResponse>(Ct))!;
        guest.DefaultRequestHeaders.Add(GuestDonationAccess.AccessHeader, guestDonation.GuestAccessToken);
        using var payment = await guest.PostAsJsonAsync($"/api/guest-donations/{guestDonation.Id}/payments", Card(7.75m), Ct);
        Assert.Equal(HttpStatusCode.OK, payment.StatusCode);

        var scope = $"causeId={app.CauseId}";
        var stats = (await admin.GetFromJsonAsync<DonationStatisticsResponse>($"/api/admin/donations/statistics?currency=VND&{scope}", Ct))!;
        Assert.Equal(6, stats.TotalCount); Assert.Equal(3, stats.PaidCount); Assert.Equal(158.50m, stats.PaidAmount);
        Assert.Equal(108m, stats.ProgrammePaidAmount); Assert.Equal(50.50m, stats.GeneralCausePaidAmount);
        Assert.Equal(1, stats.PaidDonorCount); Assert.Equal(1, stats.OpenAttemptCount);
        var cause = Assert.Single((await admin.GetFromJsonAsync<PagedResponse<DonationBreakdownResponse>>($"/api/admin/donations/breakdown?currency=VND&groupBy=Cause&{scope}", Ct))!.Items);
        Assert.Equal(app.CauseId, cause.CauseId); Assert.Equal(stats.PaidAmount, cause.PaidAmount);
        Assert.Equal(cause.PaidAmount, cause.ProgrammePaidAmount + cause.GeneralCausePaidAmount);
        var ngos = (await admin.GetFromJsonAsync<PagedResponse<DonationBreakdownResponse>>($"/api/admin/donations/breakdown?currency=VND&groupBy=Ngo&{scope}", Ct))!;
        Assert.Equal(2, ngos.TotalCount); Assert.Equal(50.50m, Assert.Single(ngos.Items, row => row.NgoId == null).PaidAmount);
        var ngo = Assert.Single(ngos.Items, row => row.NgoId != null); Assert.Equal(108m, ngo.PaidAmount); Assert.Equal(0m, ngo.GeneralCausePaidAmount);
        var list = (await admin.GetFromJsonAsync<PagedResponse<DonationResponse>>($"/api/admin/donations?currency=VND&{scope}", Ct))!;
        var item = Assert.Single(list.Items, row => row.Id == programme.Id);
        Assert.Equal(app.CauseId, item.CauseId); Assert.Equal(ngo.NgoId, item.NgoId); Assert.NotEmpty(item.CauseName!); Assert.NotEmpty(item.NgoName!);
        Assert.Null(Assert.Single(list.Items, row => row.Id == general.Id).NgoId);
        var programmeRows = (await admin.GetFromJsonAsync<PagedResponse<DonationBreakdownResponse>>($"/api/admin/donations/breakdown?currency=VND&groupBy=Programme&{scope}", Ct))!;
        Assert.Equal(2, programmeRows.TotalCount); Assert.Equal(108m, Assert.Single(programmeRows.Items, row => row.ProgrammeId == app.ProgrammeId).PaidAmount);
        Assert.Equal(50.50m, Assert.Single(programmeRows.Items, row => row.ProgrammeId == null).PaidAmount);
    }

    [SqlServerFact]
    public async Task FiltersAndPagination_AreServerSideAndShareTheSameScopeAcrossTotalsAndBreakdown()
    {
        await using var app = await FinancialScenario.Open(); var auth = await app.Register(); using var client = app.Client(await app.Promote(auth));
        var programme = await app.Donate(client, 10.25m); await Pay(client, programme);
        var general = await app.Donate(client, 2.50m, general: true); await Pay(client, general);
        var pending = await app.Donate(client, 8m); await Pay(client, pending, "4000000000009995");
        await using var db = app.Context(); var parent = await db.Programmes.SingleAsync(row => row.Id == app.ProgrammeId, Ct);
        foreach (var type in new[] { "Programme", "GeneralCause" })
        {
            var query = $"causeId={app.CauseId}&targetType={type}&status=Paid&pageSize=1";
            var list = (await client.GetFromJsonAsync<PagedResponse<DonationResponse>>($"/api/admin/donations?currency=VND&{query}", Ct))!;
            var stats = (await client.GetFromJsonAsync<DonationStatisticsResponse>($"/api/admin/donations/statistics?currency=VND&{query}", Ct))!;
            var groups = (await client.GetFromJsonAsync<PagedResponse<DonationBreakdownResponse>>($"/api/admin/donations/breakdown?currency=VND&groupBy=Cause&{query}", Ct))!;
            Assert.Single(list.Items); Assert.Equal(1, stats.TotalCount); Assert.Equal(stats.PaidAmount, Assert.Single(groups.Items).PaidAmount);
            Assert.Equal(type == "Programme" ? 10.25m : 2.50m, stats.PaidAmount);
        }
        var ngoList = (await client.GetFromJsonAsync<PagedResponse<DonationResponse>>($"/api/admin/donations?currency=VND&ngoId={parent.NgoId}", Ct))!;
        Assert.Equal(2, ngoList.TotalCount); Assert.All(ngoList.Items, row => Assert.Equal(app.ProgrammeId, row.ProgrammeId));
        var review = (await client.GetFromJsonAsync<PagedResponse<DonationResponse>>($"/api/admin/donations?currency=VND&causeId={app.CauseId}&needsReview=true", Ct))!;
        Assert.Equal(pending.Id, Assert.Single(review.Items).Id);
        var first = (await client.GetFromJsonAsync<PagedResponse<DonationBreakdownResponse>>($"/api/admin/donations/breakdown?currency=VND&groupBy=Programme&causeId={app.CauseId}&pageSize=1", Ct))!;
        var second = (await client.GetFromJsonAsync<PagedResponse<DonationBreakdownResponse>>($"/api/admin/donations/breakdown?currency=VND&groupBy=Programme&causeId={app.CauseId}&pageSize=1&page=2", Ct))!;
        Assert.Equal(2, first.TotalCount); Assert.Equal(12.75m, Assert.Single(first.Items).PaidAmount + Assert.Single(second.Items).PaidAmount);
        var organisation = await db.Ngos.SingleAsync(row => row.Id == parent.NgoId, Ct); organisation.IsActive = false; await db.SaveChangesAsync(Ct);
        var archived = (await client.GetFromJsonAsync<DonationStatisticsResponse>($"/api/admin/donations/statistics?currency=VND&ngoId={parent.NgoId}", Ct))!;
        Assert.Equal(10.25m, archived.PaidAmount);
    }

    [SqlServerFact]
    public async Task CreatedDateFilters_UseVietnamDayBoundariesAndValidateInput()
    {
        await using var app = await FinancialScenario.Open(); using var client = app.Client(await app.Promote(await app.Register()));
        var donations = new List<DonationResponse>(); for (var index = 0; index < 4; index++) donations.Add(await app.Donate(client, 1m));
        var times = new[] { "2026-10-10T16:59:59.999Z", "2026-10-10T17:00:00Z", "2026-10-11T16:59:59.999Z", "2026-10-11T17:00:00Z" };
        await using (var db = app.Context())
        {
            for (var index = 0; index < 4; index++) { var row = await db.Donations.SingleAsync(row => row.Id == donations[index].Id, Ct); row.CreatedAtUtc = DateTime.Parse(times[index], null, System.Globalization.DateTimeStyles.AdjustToUniversal); row.ExpiresAtUtc = row.CreatedAtUtc.AddHours(1); }
            await db.SaveChangesAsync(Ct);
        }
        var result = (await client.GetFromJsonAsync<PagedResponse<DonationResponse>>($"/api/admin/donations?currency=VND&causeId={app.CauseId}&fromDate=2026-10-11&toDate=2026-10-11", Ct))!;
        Assert.Equal(new[] { donations[1].Id, donations[2].Id }.Order(), result.Items.Select(row => row.Id).Order());
        foreach (var query in new[] { "fromDate=2026-11-12&toDate=2026-11-11", "fromDate=0001-01-01", "toDate=9999-12-31", "causeId=0", "targetType=Other" })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/admin/donations/statistics?currency=VND&" + query, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/admin/donations/breakdown?currency=VND&groupBy=Invalid", Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task ReportingIsAdminOnly_AndExtendedFiltersNeverBypassAccountOwnership()
    {
        await using var app = await FinancialScenario.Open(); var auth = await app.Register(); using var owner = app.Client(auth);
        await app.Donate(owner, 12m); using var other = app.Client(await app.Register()); using var anonymous = app.Factory.CreateClient();
        foreach (var path in new[] { "/api/admin/donations", "/api/admin/donations/statistics", "/api/admin/donations/breakdown" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await other.GetAsync(path, Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path, Ct)).StatusCode);
        }
        var list = (await other.GetFromJsonAsync<PagedResponse<DonationResponse>>($"/api/donations?causeId={app.CauseId}&programmeId={app.ProgrammeId}", Ct))!;
        Assert.Empty(list.Items);
    }
}
