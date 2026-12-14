using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class Phase05PaymentTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static string Key() => Guid.NewGuid().ToString("N");
    private static StartPaymentRequest Card(decimal amount, string number = "4242424242424242", string? key = null) => new()
    { IdempotencyKey = key ?? Key(), Amount = amount, Number = number, Holder = "TEST HOLDER", ExpiryMonth = 12, ExpiryYear = 2099, Cvv = "123" };
    private static JsonObject Json(object input) => JsonSerializer.SerializeToNode(input, new JsonSerializerOptions(JsonSerializerDefaults.Web))!.AsObject();

    [SqlServerFact]
    public async Task Create_ConcurrentSameKeyCreatesOnceAndPayloadChangesConflict()
    {
        await using var app = await FinancialScenario.Open(); var auth = await app.Register(); using var client = app.Client(auth);
        var input = new CreateDonationRequest { Currency = "VND", ProgrammeId = app.ProgrammeId, Amount = 100.25m, Message = "Lời nhắn", IsAnonymous = true, IdempotencyKey = Key() };
        var replies = await Task.WhenAll(client.PostAsJsonAsync("/api/donations", input, Ct), client.PostAsJsonAsync("/api/donations", input, Ct));
        Assert.Contains(replies, x => x.StatusCode == HttpStatusCode.Created); Assert.Contains(replies, x => x.StatusCode == HttpStatusCode.OK);
        var first = (await replies[0].Content.ReadFromJsonAsync<DonationResponse>(Ct))!;
        Assert.Equal(first.Id, (await replies[1].Content.ReadFromJsonAsync<DonationResponse>(Ct))!.Id);
        await using var db = app.Context(); Assert.Equal(1, await db.Donations.CountAsync(x => x.UserId == auth.User.Id, Ct));
        var stored = await db.Donations.SingleAsync(x => x.Id == first.Id, Ct); Assert.Equal(64, stored.RequestHash.Length);
        var changed = Json(input); changed["amount"] = "100.26";
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/donations", changed, Ct)).StatusCode);
        changed = Json(input); changed["isAnonymous"] = false;
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/donations", changed, Ct)).StatusCode);
        var other = await app.Register(); using var otherClient = app.Client(other);
        Assert.Equal(HttpStatusCode.Created, (await otherClient.PostAsJsonAsync("/api/donations", input, Ct)).StatusCode);
        foreach (var reply in replies) reply.Dispose();
    }

    [SqlServerFact]
    public async Task Payment_DoubleClickAndCompetingKeyReserveOneAttemptOutsideGatewayTransaction()
    {
        PausingGateway? pause = null;
        await using var app = await FinancialScenario.Open(clock => pause = new PausingGateway(new MockPaymentGateway(clock)));
        var auth = await app.Register(); using var client = app.Client(auth); var donation = await app.Donate(client, 150m);
        var input = Card(donation.Amount);
        var pending = client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", input, Ct);
        try
        {
            await pause!.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10), Ct);
            await using (var observer = app.Context())
            {
                var reserved = await observer.PaymentTransactions.SingleAsync(x => x.DonationId == donation.Id, Ct);
                Assert.Equal(PaymentStatus.Created, reserved.Status); // Visible from another connection while the adapter is paused.
            }
            Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", input, Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", Card(donation.Amount), Ct)).StatusCode);
        }
        finally { pause!.Release.TrySetResult(); }
        using var reply = await pending; Assert.Equal(HttpStatusCode.OK, reply.StatusCode);
        var payment = (await reply.Content.ReadFromJsonAsync<PaymentResponse>(Ct))!; Assert.Equal("Succeeded", payment.Status); Assert.Equal(1, pause.Submits);
        using var replay = await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", input, Ct);
        Assert.Equal(payment.Id, (await replay.Content.ReadFromJsonAsync<PaymentResponse>(Ct))!.Id);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", Card(donation.Amount), Ct)).StatusCode);
        var detail = (await client.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{donation.Id}", Ct))!;
        Assert.Equal("Paid", detail.Donation.Status); Assert.Single(detail.Payments); Assert.False(detail.Donation.CanPay);
        Assert.Equal(150m, (await client.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{app.ProgrammeSlug}", Ct))!.RaisedAmount);
    }

    [SqlServerFact]
    public async Task Processing_ConcurrentDuplicateReconciliationMarksPaidOnce()
    {
        await using var app = await FinancialScenario.Open(); var auth = await app.Register(); using var client = app.Client(auth);
        var donation = await app.Donate(client, 25.50m);
        using var initial = await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", Card(donation.Amount, "4000000000003220"), Ct);
        Assert.Equal(HttpStatusCode.Accepted, initial.StatusCode);
        app.Clock.Advance(TimeSpan.FromSeconds(6));
        var results = await Task.WhenAll(client.PostAsJsonAsync($"/api/donations/{donation.Id}/reconcile", new {}, Ct),
            client.PostAsJsonAsync($"/api/donations/{donation.Id}/reconcile", new {}, Ct));
        Assert.All(results, x => Assert.Equal(HttpStatusCode.OK, x.StatusCode));
        foreach (var response in results) response.Dispose();
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/reconcile", new {}, Ct)).StatusCode);
        var detail = (await client.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{donation.Id}", Ct))!;
        Assert.Single(detail.Payments); Assert.Equal("Succeeded", detail.Payments[0].Status); Assert.Equal("Paid", detail.Donation.Status);
        var programme = (await client.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{app.ProgrammeSlug}", Ct))!;
        Assert.Equal(25.50m, programme.RaisedAmount); Assert.Equal(1, programme.DonorCount);
    }

    [SqlServerFact]
    public async Task Unknown_DoesNotExpireOrAllowRetryCancelOrClientSuccess()
    {
        await using var app = await FinancialScenario.Open(); var auth = await app.Register(); using var client = app.Client(auth);
        var donation = await app.Donate(client, 12m);
        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", Card(donation.Amount, "4000000000009995"), Ct)).StatusCode);
        app.Clock.Advance(TimeSpan.FromMinutes(40));
        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/reconcile", new {}, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", Card(donation.Amount), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/cancel", new {}, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/reconcile", new { status = "Succeeded" }, Ct)).StatusCode);
        var detail = (await client.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{donation.Id}", Ct))!;
        Assert.True(detail.Donation.HasOpenAttempt); Assert.False(detail.Donation.CanPay); Assert.Equal("Pending", detail.Donation.Status); Assert.Single(detail.Payments);
        Assert.Equal(0m, (await client.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{app.ProgrammeSlug}", Ct))!.RaisedAmount);
    }

    [SqlServerFact]
    public async Task Failed_AttemptKeyIsStableAndNewKeyCanRetryWithoutChangingDonation()
    {
        await using var app = await FinancialScenario.Open(); var auth = await app.Register(); using var client = app.Client(auth);
        var donation = await app.Donate(client, 50.25m); var input = Card(donation.Amount, "4000000000000002");
        using var failed = await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", input, Ct);
        Assert.Equal("Failed", (await failed.Content.ReadFromJsonAsync<PaymentResponse>(Ct))!.Status);
        var detail = (await client.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{donation.Id}", Ct))!;
        Assert.True(detail.Donation.CanPay); Assert.Equal(0m, (await client.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{app.ProgrammeSlug}", Ct))!.RaisedAmount);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", input, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", Card(donation.Amount, key: input.IdempotencyKey), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", Card(donation.Amount), Ct)).StatusCode);
        detail = (await client.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{donation.Id}", Ct))!;
        Assert.Equal("Paid", detail.Donation.Status); Assert.Equal(2, detail.Payments.Count); Assert.Single(detail.Payments, x => x.Status == "Succeeded");
        Assert.All(detail.Payments, x => Assert.Equal(donation.Amount, x.Amount)); Assert.Equal(donation.ProgrammeId, detail.Donation.ProgrammeId);
    }

    [SqlServerFact]
    public async Task OwnerBoundary_AndAdminStatisticsKeepGeneralCauseSeparate()
    {
        await using var app = await FinancialScenario.Open(); var owner = await app.Register(); var stranger = await app.Register();
        using var client = app.Client(owner); using var other = app.Client(stranger); var programme = await app.Donate(client, 10m);
        using var anonymous = app.Factory.CreateClient(); Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/donations", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.GetAsync("/api/admin/donations", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.GetAsync("/api/admin/donations/statistics", Ct)).StatusCode);
        foreach (var path in new[] { $"/api/donations/{programme.Id}", $"/api/donations/{programme.Id}/payments" })
        {
            var response = path.EndsWith("payments") ? await other.PostAsJsonAsync(path, Card(programme.Amount), Ct) : await other.GetAsync(path, Ct);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode); response.Dispose();
        }
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync($"/api/donations/{programme.Id}/reconcile", new {}, Ct)).StatusCode);
        Assert.Empty((await other.GetFromJsonAsync<PagedResponse<DonationResponse>>("/api/donations", Ct))!.Items);
        using var admin = app.Client(await app.Promote(stranger));
        var baseline = (await admin.GetFromJsonAsync<DonationStatisticsResponse>("/api/admin/donations/statistics?currency=VND", Ct))!;
        await client.PostAsJsonAsync($"/api/donations/{programme.Id}/payments", Card(programme.Amount), Ct);
        var general = await app.Donate(client, 5m, general: true); await client.PostAsJsonAsync($"/api/donations/{general.Id}/payments", Card(general.Amount), Ct);
        Assert.Equal(10m, (await client.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{app.ProgrammeSlug}", Ct))!.RaisedAmount);
        var statistics = (await admin.GetFromJsonAsync<DonationStatisticsResponse>("/api/admin/donations/statistics?currency=VND", Ct))!;
        Assert.Equal(baseline.PaidCount + 2, statistics.PaidCount); Assert.Equal(baseline.PaidAmount + 15m, statistics.PaidAmount); Assert.Equal(baseline.ProgrammePaidAmount + 10m, statistics.ProgrammePaidAmount);
        Assert.Equal(baseline.GeneralCausePaidAmount + 5m, statistics.GeneralCausePaidAmount); Assert.Equal(baseline.PaidDonorCount + 1, statistics.PaidDonorCount);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/admin/donations/{programme.Id}", Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task Funding_CountsPaidDistinctDonorsAndSettlesAnOpenAttemptAfterExpiry()
    {
        await using var app = await FinancialScenario.Open();
        var auth = await app.Register(); using var client = app.Client(auth);
        foreach (var amount in new[] { 100.25m, 50.50m })
        {
            var donation = await app.Donate(client, amount);
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", Card(amount), Ct)).StatusCode);
        }
        var general = await app.Donate(client, 25m, general: true);
        await client.PostAsJsonAsync($"/api/donations/{general.Id}/payments", Card(general.Amount), Ct);
        using var other = app.Client(await app.Register());
        var failed = await app.Donate(other, 10m);
        await other.PostAsJsonAsync($"/api/donations/{failed.Id}/payments", Card(failed.Amount, "4000000000000002"), Ct);
        var processing = await app.Donate(client, 5.25m);
        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync($"/api/donations/{processing.Id}/payments", Card(processing.Amount, "4000000000003220"), Ct)).StatusCode);
        var before = (await client.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{app.ProgrammeSlug}", Ct))!;
        Assert.Equal(150.75m, before.RaisedAmount); Assert.Equal(1, before.DonorCount);
        Assert.True(before.RaisedAmount > before.TargetAmount);

        // An already admitted attempt keeps its snapshot and can settle after both
        // the donation expiry and programme window; no replacement charge is allowed.
        app.Clock.Advance(TimeSpan.FromDays(2));
        var open = (await client.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{processing.Id}", Ct))!;
        Assert.Equal("Pending", open.Donation.Status); Assert.True(open.Donation.HasOpenAttempt); Assert.False(open.Donation.CanPay);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/donations/{processing.Id}/reconcile", new {}, Ct)).StatusCode);
        var after = (await client.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{app.ProgrammeSlug}", Ct))!;
        Assert.Equal(156m, after.RaisedAmount); Assert.Equal(1, after.DonorCount);
        var settled = (await client.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{processing.Id}", Ct))!;
        Assert.Equal("Paid", settled.Donation.Status); Assert.Single(settled.Payments);
        Assert.Equal(processing.Amount, settled.Donation.Amount); Assert.Equal(processing.ProgrammeId, settled.Donation.ProgrammeId);
    }

    [SqlServerFact]
    public async Task Validation_RejectsInvalidMoneyTargetsCardAndSnapshotWithoutStoringSensitiveFields()
    {
        await using var app = await FinancialScenario.Open(); var auth = await app.Register(); using var client = app.Client(auth);
        foreach (var payload in new object[] {
            new CreateDonationRequest { Currency = "VND", Amount = 10m, IdempotencyKey = Key() },
            new CreateDonationRequest { Currency = "VND", ProgrammeId = app.ProgrammeId, GeneralCauseId = app.CauseId, Amount = 10m, IdempotencyKey = Key() },
            new CreateDonationRequest { Currency = "VND", ProgrammeId = app.ProgrammeId, Amount = -1m, IdempotencyKey = Key() },
            new CreateDonationRequest { Currency = "VND", ProgrammeId = app.ProgrammeId, Amount = 1.001m, IdempotencyKey = Key() },
            new { programmeId = app.ProgrammeId, amount = "10", idempotencyKey = Key(), status = "Paid" } })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/donations", payload, Ct)).StatusCode);
        var donation = await app.Donate(client, 25m);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", Card(26m), Ct)).StatusCode);
        foreach (var change in new (string Field, JsonNode? Value)[] { ("currency", JsonValue.Create("USD")), ("cvv", JsonValue.Create("12")),
            ("number", JsonValue.Create("4242424242424241")), ("number", JsonValue.Create("4111111111111111")),
            ("expiryYear", JsonValue.Create(2020)), ("holder", JsonValue.Create("  ")) })
        {
            var invalid = Json(Card(donation.Amount)); invalid[change.Field] = change.Value;
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", invalid, Ct)).StatusCode);
        }
        await using var db = app.Context(); Assert.False(await db.PaymentTransactions.AnyAsync(x => x.DonationId == donation.Id, Ct));
        using var paid = await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", Card(donation.Amount), Ct);
        Assert.Equal(HttpStatusCode.OK, paid.StatusCode); var raw = await paid.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("4242424242424242", raw); Assert.DoesNotContain("TEST HOLDER", raw); Assert.DoesNotContain("cvv", raw, StringComparison.OrdinalIgnoreCase);
        var stored = await db.PaymentTransactions.SingleAsync(x => x.DonationId == donation.Id, Ct);
        Assert.Equal("Visa", stored.CardBrand); Assert.Equal("4242", stored.CardLast4);
    }

    [SqlServerTheory]
    [InlineData("amount")]
    [InlineData("currency")]
    [InlineData("donation")]
    [InlineData("reference")]
    [InlineData("code")]
    public async Task UnverifiedGatewayResult_StaysOpenWithoutIncreasingTotal(string fault)
    {
        await using var app = await FinancialScenario.Open(clock => new FaultyGateway(new MockPaymentGateway(clock), fault));
        var auth = await app.Register(); using var client = app.Client(auth); var donation = await app.Donate(client, 20m);
        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", Card(donation.Amount), Ct)).StatusCode);
        var detail = (await client.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{donation.Id}", Ct))!;
        Assert.Equal("Pending", detail.Donation.Status); Assert.False(detail.Donation.CanPay); Assert.True(detail.Donation.HasOpenAttempt);
        Assert.Equal("UNVERIFIED_RESULT", Assert.Single(detail.Payments).FailureCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", Card(donation.Amount), Ct)).StatusCode);
        Assert.Equal(0m, (await client.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{app.ProgrammeSlug}", Ct))!.RaisedAmount);
    }

    [SqlServerFact]
    public async Task GatewayTimeout_IsRecoverableByCheckWithoutAnotherSubmit()
    {
        TimeoutGateway? adapter = null;
        await using var app = await FinancialScenario.Open(clock => adapter = new TimeoutGateway(new MockPaymentGateway(clock)));
        var auth = await app.Register(); using var client = app.Client(auth); var donation = await app.Donate(client, 11m);
        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", Card(donation.Amount), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/donations/{donation.Id}/reconcile", new {}, Ct)).StatusCode);
        Assert.Equal(1, adapter!.Submits);
        Assert.Equal("Paid", (await client.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{donation.Id}", Ct))!.Donation.Status);
    }

    [SqlServerFact]
    public async Task AnotherServer_RecoversCommittedReservationWithoutRawCardOrProcessMutex()
    {
        PausingGateway? pause = null;
        await using var app = await FinancialScenario.Open(clock => pause = new PausingGateway(new MockPaymentGateway(clock)));
        var auth = await app.Register(); using var client = app.Client(auth); var donation = await app.Donate(client, 19m);
        var pending = client.PostAsJsonAsync($"/api/donations/{donation.Id}/payments", Card(donation.Amount), Ct);
        try
        {
            await pause!.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10), Ct);
            await using var secondServer = app.NewServer(new MockPaymentGateway(app.Clock));
            using var secondClient = secondServer.CreateClient(); secondClient.DefaultRequestHeaders.Authorization = new("Bearer", auth.AccessToken);
            Assert.Equal(HttpStatusCode.OK, (await secondClient.PostAsJsonAsync($"/api/donations/{donation.Id}/reconcile", new {}, Ct)).StatusCode);
        }
        finally { pause!.Release.TrySetResult(); }
        Assert.Equal(HttpStatusCode.OK, (await pending).StatusCode);
        var detail = (await client.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{donation.Id}", Ct))!;
        Assert.Equal("Paid", detail.Donation.Status); Assert.Single(detail.Payments);
    }

    [SqlServerFact]
    public async Task ExpiryClosedWindowCancellationAndMaximumPrecisionAreServerControlled()
    {
        await using var app = await FinancialScenario.Open(); var auth = await app.Register(); using var client = app.Client(auth);
        var large = await app.Donate(client, 9999999999999999.99m);
        using var largePaid = await client.PostAsJsonAsync($"/api/donations/{large.Id}/payments", Card(large.Amount), Ct);
        Assert.Equal(HttpStatusCode.OK, largePaid.StatusCode);
        Assert.Contains("9999999999999999.99", await largePaid.Content.ReadAsStringAsync(Ct));
        var cancel = await app.Donate(client, 1m); Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync($"/api/donations/{cancel.Id}/cancel", new {}, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/donations/{cancel.Id}/payments", Card(cancel.Amount), Ct)).StatusCode);
        var expiry = await app.Donate(client, 2m); app.Clock.Advance(TimeSpan.FromMinutes(31));
        var detail = (await client.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{expiry.Id}", Ct))!;
        Assert.Equal("Expired", detail.Donation.Status); Assert.False(detail.Donation.CanPay);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/donations/{expiry.Id}/payments", Card(expiry.Amount), Ct)).StatusCode);
        app.Clock.Advance(TimeSpan.FromDays(2));
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/donations", new CreateDonationRequest { Currency = "VND", ProgrammeId = app.ProgrammeId, Amount = 5m, IdempotencyKey = Key() }, Ct)).StatusCode);
    }
}

internal sealed class FinancialClock : TimeProvider
{
    private long ticks = DateTimeOffset.UtcNow.UtcTicks;
    public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref ticks), TimeSpan.Zero);
    public void Advance(TimeSpan elapsed) => Interlocked.Add(ref ticks, elapsed.Ticks);
}
internal sealed class PausingGateway(IMockPaymentGateway inner) : IMockPaymentGateway
{
    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int Submits;
    public async Task<GatewayResult> Submit(MockCharge charge, CancellationToken ct)
    { Interlocked.Increment(ref Submits); Entered.TrySetResult(); await Release.Task.WaitAsync(ct); return await inner.Submit(charge, ct); }
    public Task<GatewayResult> Check(MockCharge charge, CancellationToken ct) => inner.Check(charge, ct);
}
internal sealed class FaultyGateway(IMockPaymentGateway inner, string fault) : IMockPaymentGateway
{
    public async Task<GatewayResult> Submit(MockCharge charge, CancellationToken ct)
    {
        var result = await inner.Submit(charge, ct);
        return fault switch { "amount" => result with { Amount = result.Amount + 1 }, "currency" => result with { Currency = "USD" },
            "donation" => result with { DonationId = result.DonationId + 1 }, "reference" => result with { ProviderReference = "wrong" },
            _ => result with { TransactionCode = "wrong" } };
    }
    public Task<GatewayResult> Check(MockCharge charge, CancellationToken ct) => Submit(charge, ct);
}
internal sealed class TimeoutGateway(IMockPaymentGateway inner) : IMockPaymentGateway
{
    public int Submits;
    public Task<GatewayResult> Submit(MockCharge charge, CancellationToken ct) { Interlocked.Increment(ref Submits); throw new TimeoutException("Simulated provider timeout."); }
    public Task<GatewayResult> Check(MockCharge charge, CancellationToken ct) => inner.Check(charge, ct);
}

internal sealed class FinancialScenario : IAsyncDisposable
{
    private readonly string connectionString;
    private readonly string tag = "ft-" + Guid.NewGuid().ToString("N");
    private int userNumber;
    public FinancialClock Clock { get; } = new();
    public WebApplicationFactory<Program> Factory { get; }
    public int ProgrammeId { get; private set; }
    public int CauseId { get; private set; }
    public string ProgrammeSlug => tag + "-programme";
    private FinancialScenario(string connectionString, Func<TimeProvider, IMockPaymentGateway>? gateway)
    { this.connectionString = connectionString; Factory = NewServer(gateway?.Invoke(Clock) ?? new MockPaymentGateway(Clock)); }
    public WebApplicationFactory<Program> NewServer(IMockPaymentGateway gateway) => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        builder.UseEnvironment("Development").ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            { ["ConnectionStrings:GiveAid"] = connectionString, ["Jwt:SigningKey"] = AuthenticationBoundaryTests.TestKey, ["Payments:EnableLegacyMock"] = "true", ["Payments:ReportingCurrency"] = "VND" }))
        .ConfigureServices(services => { services.RemoveAll<TimeProvider>(); services.AddSingleton<TimeProvider>(Clock);
            services.RemoveAll<IMockPaymentGateway>(); services.AddSingleton(gateway); }));
    public GiveAidDbContext Context() => new(new DbContextOptionsBuilder<GiveAidDbContext>().UseSqlServer(connectionString).Options);
    public static async Task<FinancialScenario> Open(Func<TimeProvider, IMockPaymentGateway>? gateway = null)
    {
        var config = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("GIVEAID_SQLSERVER_TEST_CONNECTION"));
        if (!config.InitialCatalog.StartsWith("GiveAidDB_Tests_", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Financial tests require GiveAidDB_Tests_*.");
        var app = new FinancialScenario(config.ConnectionString, gateway);
        try
        {
            await using var db = app.Context(); var now = app.Clock.GetUtcNow().UtcDateTime;
            var ngo = new Ngo { Name = app.tag, Slug = app.tag + "-ngo" }; var cause = new Cause { Name = app.tag, Slug = app.tag + "-cause" };
            db.AddRange(ngo, cause); await db.SaveChangesAsync(TestContext.Current.CancellationToken); app.CauseId = cause.Id;
            var programme = new Programme { NgoId = ngo.Id, CauseId = cause.Id, Title = app.tag, Slug = app.ProgrammeSlug,
                Description = "Financial integration test", StartsAtUtc = now.AddDays(-1), EndsAtUtc = now.AddDays(1), Status = ProgrammeStatus.Ongoing,
                AcceptsDonations = true, DonationOpensAtUtc = now.AddHours(-1), DonationClosesAtUtc = now.AddDays(1), TargetAmount = 100m };
            db.Programmes.Add(programme); await db.SaveChangesAsync(TestContext.Current.CancellationToken); app.ProgrammeId = programme.Id;
            return app;
        }
        catch { await app.DisposeAsync(); throw; }
    }
    public async Task<AuthResponse> Register()
    {
        using var client = Factory.CreateClient(); using var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
            { FullName = "Financial test user", Email = $"{tag}-{Interlocked.Increment(ref userNumber)}@example.invalid", Password = ApiScenario.Password }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode); return (await response.Content.ReadFromJsonAsync<AuthResponse>(TestContext.Current.CancellationToken))!;
    }
    public HttpClient Client(AuthResponse auth) { var client = Factory.CreateClient(); client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken); return client; }
    public async Task<AuthResponse> Promote(AuthResponse auth)
    {
        await using var db = Context(); var user = await db.Users.SingleAsync(x => x.Id == auth.User.Id, TestContext.Current.CancellationToken);
        user.Role = UserRole.Admin; await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return Factory.Services.GetRequiredService<TokenService>().Issue(user);
    }
    public async Task<DonationResponse> Donate(HttpClient client, decimal amount, bool general = false)
    {
        using var response = await client.PostAsJsonAsync("/api/donations", new CreateDonationRequest { Currency = "VND", ProgrammeId = general ? null : ProgrammeId,
            GeneralCauseId = general ? CauseId : null, Amount = amount, IdempotencyKey = Guid.NewGuid().ToString("N") }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode); return (await response.Content.ReadFromJsonAsync<DonationResponse>(TestContext.Current.CancellationToken))!;
    }
    public async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync(); await using var db = Context();
        // Independent HTTP connections must commit for race tests. Delete only this
        // scenario's random-tagged users and their financial rows, never shared seeds.
        var userIds = db.Users.Where(x => x.Email.StartsWith(tag + "-")).Select(x => x.Id);
        var donations = db.Donations.Where(x => x.UserId != null && userIds.Contains(x.UserId.Value) || x.ProgrammeId == ProgrammeId || x.GeneralCauseId == CauseId).Select(x => x.Id);
        await db.PaymentTransactions.Where(x => donations.Contains(x.DonationId)).ExecuteDeleteAsync();
        await db.Donations.Where(x => donations.Contains(x.Id)).ExecuteDeleteAsync();
        await db.Programmes.Where(x => x.Slug == ProgrammeSlug).ExecuteDeleteAsync();
        await db.Causes.Where(x => x.Slug == tag + "-cause").ExecuteDeleteAsync();
        await db.Ngos.Where(x => x.Slug == tag + "-ngo").ExecuteDeleteAsync();
        await db.Users.Where(x => x.Email.StartsWith(tag + "-")).ExecuteDeleteAsync();
    }
}
