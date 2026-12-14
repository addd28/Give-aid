using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using GiveAid.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class UsdStandardizationTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RealGatewaySerializesUsdAndExactTwoDecimalString()
    {
        using var handler = new OrderRecorder(); using var client = new HttpClient(handler);
        var gateway = new PayPalGateway(client);
        var donation = new Donation { DonationCode = "USD-EXACT", Amount = 1250.50m, Currency = "USD", RecipientMerchantId = "TESTMERCHANT" };
        var payment = new PaymentTransaction { TransactionCode = "TX-USD", Amount = donation.Amount, Currency = "USD" };
        using var result = await gateway.Create(new PayPalAccount { ClientId = "test-client", ClientSecret = "test-secret" }, donation, payment, Ct);
        var amount = handler.Order.GetProperty("purchase_units")[0].GetProperty("amount");
        Assert.Equal("USD", amount.GetProperty("currency_code").GetString());
        Assert.Equal("1250.50", amount.GetProperty("value").GetString());
        Assert.Equal(JsonValueKind.String, amount.GetProperty("value").ValueKind);
        donation.Currency = "VND";
        await Assert.ThrowsAsync<ApiProblemException>(() => gateway.Create(new(), donation, payment, Ct));
    }

    [Fact]
    public void ReceiptUsesUsDollarsAndPreservesSubmittedNamesAndHistoricalCurrency()
    {
        var row = new Donation { DonorName = "Nguyễn Minh Anh", DonationCode = "KEEP-NAME", Amount = 1250.50m, Currency = "USD", RecipientName = "Approved Sandbox recipient" };
        var receipt = GuestDonationReceipt.Compose(row, "https://example.invalid/private");
        Assert.Contains("Donation Amount: $1,250.50 (USD)", receipt);
        Assert.Contains(row.DonorName, receipt);
        Assert.Contains(row.RecipientName, receipt);
        row.Currency = "VND";
        Assert.Contains("VND 1,250.50", GuestDonationReceipt.Compose(row, "https://example.invalid/private"));
        Assert.Equal(1250.50m, row.Amount);
    }

    [SqlServerFact]
    public async Task BothDestinationsKeepTheSameAmountThroughOrderCaptureReceiptAndReporting()
    {
        await using var s = await CompletionScenario.Open(); using var donor = s.Client(s.Member); using var admin = s.Client(s.Admin);
        foreach (var support in new[] { false, true })
        {
            var amount = support ? 1250.50m : 25.50m;
            var input = new CreateDonationRequest { IsGiveAidSupport = support, ProgrammeId = support ? null : s.Inner.ProgrammeId, Amount = amount, Currency = "USD", IdempotencyKey = Guid.NewGuid().ToString("N") };
            using var created = (await donor.PostAsJsonAsync("/api/donations", input, Ct)).EnsureSuccessStatusCode();
            var donation = (await created.Content.ReadFromJsonAsync<DonationResponse>(Ct))!;
            var checkout = (await donor.GetFromJsonAsync<CheckoutInfo>($"/api/paypal/donations/{donation.Id}/configuration", Ct))!;
            Assert.Equal("MERCHANTGIVEAID", checkout.MerchantId);
            using var orderResponse = (await donor.PostAsJsonAsync($"/api/paypal/donations/{donation.Id}/order", new { }, Ct)).EnsureSuccessStatusCode();
            var order = (await orderResponse.Content.ReadFromJsonAsync<PayPalResult>(Ct))!;
            using var provider = await s.Gateway.Get(new(), order.OrderId!, Ct);
            Assert.Equal(amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture), provider.RootElement.GetProperty("purchase_units")[0].GetProperty("amount").GetProperty("value").GetString());
            (await donor.PostAsJsonAsync($"/api/paypal/donations/{donation.Id}/capture", new { }, Ct)).EnsureSuccessStatusCode();
            var confirmation = (await donor.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{donation.Id}", Ct))!;
            Assert.Equal("Paid", confirmation.Donation.Status); Assert.Equal(amount, confirmation.Donation.Amount); Assert.Equal("USD", confirmation.Donation.Currency);
            await using var db = s.Inner.Context();
            var saved = await db.Donations.AsNoTracking().SingleAsync(x => x.Id == donation.Id, Ct);
            Assert.Contains(MoneyDisplay.Format(amount), GuestDonationReceipt.Compose(saved, "https://example.invalid/private"));
            var query = support ? "targetType=GiveAid" : $"targetType=Programme&programmeId={s.Inner.ProgrammeId}";
            var report = (await admin.GetFromJsonAsync<DonationStatisticsResponse>("/api/admin/donations/statistics?currency=USD&" + query, Ct))!;
            Assert.Equal(amount, report.PaidAmount);
        }
    }

    [SqlServerFact]
    public async Task NewUsdDonationsRejectInvalidAmountsAndCurrencyBeforeCreatingFinancialRows()
    {
        await using var s = await CompletionScenario.Open(); using var donor = s.Client(s.Member);
        await using var db = s.Inner.Context();
        var before = await db.Donations.CountAsync(x => x.UserId == s.Member.User.Id, Ct);
        foreach (var amount in new[] { "0", "-1", "1.001", "10000000000000000", "invalid" })
        {
            using var response = await donor.PostAsJsonAsync("/api/donations", new {
                programmeId = s.Inner.ProgrammeId, amount, currency = "USD", idempotencyKey = Guid.NewGuid().ToString("N")
            }, Ct);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("en-US", response.Content.Headers.ContentLanguage);
        }
        using var wrongCurrency = await donor.PostAsJsonAsync("/api/donations", new {
            programmeId = s.Inner.ProgrammeId, amount = "25.00", currency = "EUR", idempotencyKey = Guid.NewGuid().ToString("N")
        }, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, wrongCurrency.StatusCode);
        Assert.Contains("Use USD for new payments", await wrongCurrency.Content.ReadAsStringAsync(Ct));
        Assert.Equal(before, await db.Donations.CountAsync(x => x.UserId == s.Member.User.Id, Ct));
    }

    [SqlServerFact]
    public async Task LegacyVndStaysRecordedAndDoesNotIncreaseUsdTotals()
    {
        await using var s = await CompletionScenario.Open(); using var donor = s.Client(s.Member); using var admin = s.Client(s.Admin);
        var baseline = (await admin.GetFromJsonAsync<AdminDashboardResponse>("/api/admin/dashboard", Ct))!;
        await using var db = s.Inner.Context();
        var legacy = new Donation { UserId = s.Member.User.Id, ProgrammeId = s.Inner.ProgrammeId, DonorName = "Historical donor", DonorEmail = "legacy@example.invalid", Currency = "VND", Amount = 9000000.25m, Status = DonationStatus.Paid, CreatedAtUtc = DateTime.UtcNow, PaidAtUtc = DateTime.UtcNow, IdempotencyKey = Guid.NewGuid().ToString("N"), RequestHash = new string('A', 64) };
        db.Donations.Add(legacy); await db.SaveChangesAsync(Ct);
        var dashboard = (await admin.GetFromJsonAsync<AdminDashboardResponse>("/api/admin/dashboard", Ct))!;
        Assert.Equal(baseline.Donations.PaidAmount, dashboard.Donations.PaidAmount);
        Assert.Contains(dashboard.RecentDonations, x => x.Id == legacy.Id && x.Currency == "VND" && x.Amount == 9000000.25m);
        var campaign = (await donor.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{s.Inner.ProgrammeSlug}", Ct))!;
        Assert.Equal(0m, campaign.RaisedAmount);
        var stats = (await admin.GetFromJsonAsync<DonationStatisticsResponse>($"/api/admin/donations/statistics?programmeId={s.Inner.ProgrammeId}", Ct))!;
        Assert.Equal(0m, stats.PaidAmount);
        var recorded = await db.Donations.AsNoTracking().SingleAsync(x => x.Id == legacy.Id, Ct);
        Assert.Equal("VND", recorded.Currency); Assert.Equal(9000000.25m, recorded.Amount);
    }
}

internal sealed class OrderRecorder : HttpMessageHandler
{
    public JsonElement Order { get; private set; }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Assert.Equal("api-m.sandbox.paypal.com", request.RequestUri!.Host);
        if (request.RequestUri.AbsolutePath.Contains("oauth2")) return new(HttpStatusCode.OK) { Content = new StringContent("{\"access_token\":\"test-only\"}", Encoding.UTF8, "application/json") };
        using var payload = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)); Order = payload.RootElement.Clone();
        return new(HttpStatusCode.Created) { Content = new StringContent("{\"id\":\"ORDER-EXACT\",\"status\":\"CREATED\"}", Encoding.UTF8, "application/json") };
    }
}
