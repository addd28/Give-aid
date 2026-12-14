using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class GuestDonationTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static CreateDonationRequest Input(FinancialScenario app, string? key = null, string email = "guest@example.invalid", decimal amount = 10.25m) => new()
    { Currency = "VND", ProgrammeId = app.ProgrammeId, Amount = amount, DonorName = "Khách tổng hợp", DonorEmail = email, IdempotencyKey = key ?? Guid.NewGuid().ToString("N") };
    private static StartPaymentRequest Card(decimal amount, string number = "4242424242424242", string? key = null) => new()
    { Amount = amount, Number = number, Holder = "SYNTHETIC DONOR", ExpiryMonth = 12, ExpiryYear = 2099, Cvv = "123", IdempotencyKey = key ?? Guid.NewGuid().ToString("N") };
    private static async Task<HttpClient> Guest(HttpClient client)
    {
        var scope = await client.PostAsJsonAsync("/api/guest-donations/checkout", new {}, Ct);
        Assert.Equal(HttpStatusCode.OK, scope.StatusCode);
        var checkout = (await scope.Content.ReadFromJsonAsync<GuestCheckoutResponse>(Ct))!;
        client.DefaultRequestHeaders.Add(GuestDonationAccess.CheckoutHeader, checkout.CheckoutToken);
        return client;
    }
    private static void Access(HttpClient client, string? token)
    { client.DefaultRequestHeaders.Remove(GuestDonationAccess.AccessHeader); if (token != null) client.DefaultRequestHeaders.Add(GuestDonationAccess.AccessHeader, token); }
    private static async Task<DonationResponse> Create(HttpClient client, CreateDonationRequest input)
    {
        var response = await client.PostAsJsonAsync("/api/guest-donations", input, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var row = (await response.Content.ReadFromJsonAsync<DonationResponse>(Ct))!;
        Assert.Null(row.UserId); Assert.NotNull(row.GuestAccessToken); Access(client, row.GuestAccessToken);
        return row;
    }
    [SqlServerFact]
    public async Task GuestDoubleClick_RecoversSameCapability_ConflictsOnDifferentPayload_AndSqlIndexEnforcesScope()
    {
        await using var app = await FinancialScenario.Open(); using var guest = await Guest(app.Factory.CreateClient());
        var input = Input(app); var replies = await Task.WhenAll(guest.PostAsJsonAsync("/api/guest-donations", input, Ct), guest.PostAsJsonAsync("/api/guest-donations", input, Ct));
        Assert.Single(replies, x => x.StatusCode == HttpStatusCode.Created); Assert.Single(replies, x => x.StatusCode == HttpStatusCode.OK);
        var first = (await replies[0].Content.ReadFromJsonAsync<DonationResponse>(Ct))!;
        var replay = (await replies[1].Content.ReadFromJsonAsync<DonationResponse>(Ct))!;
        Assert.Equal(first.Id, replay.Id); Assert.Equal(first.GuestAccessToken, replay.GuestAccessToken);
        var changed = JsonSerializer.SerializeToNode(input, new JsonSerializerOptions(JsonSerializerDefaults.Web))!; changed["amount"] = 20;
        Assert.Equal(HttpStatusCode.Conflict, (await guest.PostAsJsonAsync("/api/guest-donations", changed, Ct)).StatusCode);
        using var other = await Guest(app.Factory.CreateClient()); var separate = await Create(other, input);
        Assert.NotEqual(first.Id, separate.Id); Assert.NotEqual(first.GuestAccessToken, separate.GuestAccessToken);
        await using var db = app.Context(); var stored = await db.Donations.AsNoTracking().SingleAsync(x => x.Id == first.Id, Ct);
        Assert.Equal(GuestDonationAccess.Hash(first.GuestAccessToken!), stored.GuestAccessTokenHash);
        Assert.DoesNotContain(first.GuestAccessToken!, JsonSerializer.Serialize(stored));
        await using var transaction = await db.Database.BeginTransactionAsync(Ct);
        db.Donations.Add(new Donation { DonorName=stored.DonorName, DonorEmail=stored.DonorEmail, ProgrammeId=stored.ProgrammeId,
            Amount=stored.Amount, IdempotencyKey=stored.IdempotencyKey, RequestHash=stored.RequestHash,
            GuestCheckoutHash=stored.GuestCheckoutHash, GuestAccessTokenHash=stored.GuestAccessTokenHash,
            GuestAccessExpiresAtUtc=stored.GuestAccessExpiresAtUtc, CreatedAtUtc=stored.CreatedAtUtc });
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
        Assert.Contains("UX_Donations_GuestCheckout_IdempotencyKey", error.InnerException!.Message);
        await transaction.RollbackAsync(Ct);
    }
    [SqlServerFact]
    public async Task Capabilities_DenyMissingWrongExpiredOtherDonationAndForgedCheckout_WithoutLeakingEmail()
    {
        await using var app = await FinancialScenario.Open(); using var owner = await Guest(app.Factory.CreateClient()); using var other = await Guest(app.Factory.CreateClient());
        var first=await Create(owner,Input(app)); var second=await Create(other,Input(app));
        foreach(var token in new string?[]{null,new string('a',43),second.GuestAccessToken})
        {
            Access(other,token);
            var read=await other.GetAsync($"/api/guest-donations/{first.Id}",Ct);
            Assert.Equal(HttpStatusCode.NotFound,read.StatusCode); Assert.DoesNotContain(first.DonorEmail,await read.Content.ReadAsStringAsync(Ct));
            Assert.Equal(HttpStatusCode.NotFound,(await other.PostAsJsonAsync($"/api/guest-donations/{first.Id}/payments",Card(first.Amount),Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,(await other.PostAsJsonAsync($"/api/guest-donations/{first.Id}/reconcile",new{},Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,(await other.PostAsJsonAsync($"/api/guest-donations/{first.Id}/cancel",new{},Ct)).StatusCode);
        }
        using var forged=app.Factory.CreateClient();forged.DefaultRequestHeaders.Add(GuestDonationAccess.CheckoutHeader,"123."+new string('a',43)+"."+new string('a',43));
        Assert.Equal(HttpStatusCode.NotFound,(await forged.PostAsJsonAsync("/api/guest-donations",Input(app),Ct)).StatusCode);
        app.Clock.Advance(TimeSpan.FromDays(31));
        Assert.Equal(HttpStatusCode.NotFound,(await owner.GetAsync($"/api/guest-donations/{first.Id}",Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await owner.PostAsJsonAsync("/api/guest-donations",Input(app),Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await owner.GetAsync("/api/donations",Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await owner.GetAsync("/api/admin/donations",Ct)).StatusCode);
    }
    [SqlServerTheory]
    [InlineData("email")][InlineData("name")][InlineData("amount")][InlineData("target")][InlineData("userId")]
    public async Task AnonymousInput_IsValidatedAndCannotChooseAccount(string invalid)
    {
        await using var app=await FinancialScenario.Open();using var guest=await Guest(app.Factory.CreateClient());
        var input=JsonSerializer.SerializeToNode(Input(app),new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        if(invalid=="email")input["donorEmail"]="invalid";
        if(invalid=="name")input["donorName"]="   ";
        if(invalid=="amount")input["amount"]="0.001";
        if(invalid=="target")input["generalCauseId"]=app.CauseId;
        if(invalid=="userId")input["userId"]=1;
        Assert.Equal(HttpStatusCode.BadRequest,(await guest.PostAsJsonAsync("/api/guest-donations",input,Ct)).StatusCode);
        await using var db=app.Context();Assert.False(await db.Donations.AnyAsync(x=>x.ProgrammeId==app.ProgrammeId,Ct));
    }
    [SqlServerFact]
    public async Task GuestEmailNeverClaimsAccount_UserGetsSnapshot_AndPaidAggregatesIncludeGuestsOnlyInSuccessfulCount()
    {
        await using var app=await FinancialScenario.Open();var auth=await app.Register();using var user=app.Client(auth);using var guest=await Guest(app.Factory.CreateClient());
        var accountDonation=await app.Donate(user,20m);
        var visitor=await Create(guest,Input(app,email:auth.User.Email));
        Assert.Empty((await user.GetFromJsonAsync<PagedResponse<DonationResponse>>("/api/donations?status=Paid",Ct))!.Items);
        Assert.Equal(HttpStatusCode.NotFound,(await user.GetAsync($"/api/donations/{visitor.Id}",Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await guest.GetAsync($"/api/guest-donations/{accountDonation.Id}",Ct)).StatusCode);
        await user.PostAsJsonAsync($"/api/donations/{accountDonation.Id}/payments",Card(20m),Ct);
        await guest.PostAsJsonAsync($"/api/guest-donations/{visitor.Id}/payments",Card(visitor.Amount),Ct);
        var general=await Create(guest,new CreateDonationRequest { Currency = "VND",GeneralCauseId=app.CauseId,Amount=5,DonorName="Guest general",DonorEmail=auth.User.Email,IdempotencyKey=Guid.NewGuid().ToString("N")});
        await guest.PostAsJsonAsync($"/api/guest-donations/{general.Id}/payments",Card(5m),Ct);
        var programme=(await guest.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{app.ProgrammeSlug}",Ct))!;
        Assert.Equal(30.25m,programme.RaisedAmount);Assert.Equal(2,programme.SuccessfulDonationCount);Assert.Equal(1,programme.DonorCount);
        Assert.Single((await user.GetFromJsonAsync<PagedResponse<DonationResponse>>("/api/donations",Ct))!.Items);
        await using var db=app.Context();await db.Users.Where(x=>x.Id==auth.User.Id).ExecuteUpdateAsync(u=>u.SetProperty(x=>x.FullName,"Changed profile"),Ct);
        var snapshot=(await user.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{accountDonation.Id}",Ct))!.Donation;
        Assert.Equal(auth.User.FullName,snapshot.DonorName);Assert.Equal(auth.User.Id,snapshot.UserId);
        Assert.Equal(HttpStatusCode.Forbidden,(await user.GetAsync("/api/admin/donations",Ct)).StatusCode);
    }
    [SqlServerFact]
    public async Task GuestFailedRetryProcessingAndReplays_PreserveOneSuccessAndOneOpenAttempt()
    {
        await using var app=await FinancialScenario.Open();using var guest=await Guest(app.Factory.CreateClient());var donation=await Create(guest,Input(app));
        var failed=await guest.PostAsJsonAsync($"/api/guest-donations/{donation.Id}/payments",Card(donation.Amount,"4000000000000002"),Ct);
        Assert.Equal("Failed",(await failed.Content.ReadFromJsonAsync<PaymentResponse>(Ct))!.Status);
        Assert.Equal("Pending",(await guest.GetFromJsonAsync<DonationDetailResponse>($"/api/guest-donations/{donation.Id}",Ct))!.Donation.Status);
        var processing=Card(donation.Amount,"4000000000003220");
        Assert.Equal(HttpStatusCode.Accepted,(await guest.PostAsJsonAsync($"/api/guest-donations/{donation.Id}/payments",processing,Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await guest.PostAsJsonAsync($"/api/guest-donations/{donation.Id}/payments",Card(donation.Amount),Ct)).StatusCode);
        app.Clock.Advance(TimeSpan.FromSeconds(6));
        await Task.WhenAll(guest.PostAsJsonAsync($"/api/guest-donations/{donation.Id}/reconcile",new{},Ct),guest.PostAsJsonAsync($"/api/guest-donations/{donation.Id}/reconcile",new{},Ct));
        var detail=(await guest.GetFromJsonAsync<DonationDetailResponse>($"/api/guest-donations/{donation.Id}",Ct))!;
        Assert.Equal("Paid",detail.Donation.Status);Assert.Equal(2,detail.Payments.Count);Assert.Single(detail.Payments,x=>x.Status=="Succeeded");
        var replay=await guest.PostAsJsonAsync($"/api/guest-donations/{donation.Id}/payments",processing,Ct);
        Assert.Equal("Succeeded",(await replay.Content.ReadFromJsonAsync<PaymentResponse>(Ct))!.Status);
    }
    [SqlServerTheory]
    [InlineData(true)][InlineData(false)]
    public async Task LocalSmtp_SendsSecureFragmentAfterPaid_RecordsAcceptanceOrFailure_WithoutRollingBackPaid(bool accepted)
    {
        await using var app=await FinancialScenario.Open();await using var capture=new LocalSmtpCapture(accepted);
        await using var server=app.Factory.WithWebHostBuilder(builder=>builder.ConfigureAppConfiguration((_,config)=>config.AddInMemoryCollection(new Dictionary<string,string?>
        {["Email:Enabled"]="true",["Email:Host"]="127.0.0.1",["Email:Port"]=capture.Port.ToString(),["Email:PublicBaseUrl"]="http://localhost:5173"})));
        using var guest=await Guest(server.CreateClient());var donation=await Create(guest,Input(app));
        var payment=guest.PostAsJsonAsync($"/api/guest-donations/{donation.Id}/payments",Card(donation.Amount),Ct);
        await capture.Received.Task.WaitAsync(TimeSpan.FromSeconds(10),Ct);
        await using(var db=app.Context()){
            var stored=await db.Donations.AsNoTracking().SingleAsync(x=>x.Id==donation.Id,Ct);
            Assert.Equal(DonationStatus.Paid,stored.Status);Assert.Equal("Sending",stored.ReceiptEmailStatus);Assert.Null(stored.ReceiptEmailSentAtUtc);
        }
        capture.Accept.TrySetResult();Assert.Equal(HttpStatusCode.OK,(await payment).StatusCode);
        var result=(await guest.GetFromJsonAsync<DonationDetailResponse>($"/api/guest-donations/{donation.Id}",Ct))!.Donation;
        Assert.Equal("Paid",result.Status);Assert.Equal(accepted?"Sent":"Failed",result.ReceiptEmailStatus);
        var body=new Regex(@"\r?\n\r?\n").Split(capture.Message,2)[1];
        if(capture.Message.Contains("base64",StringComparison.OrdinalIgnoreCase))body=Encoding.UTF8.GetString(Convert.FromBase64String(body.Trim()));
        Assert.Contains($"/donations/{donation.Id}#access={donation.GuestAccessToken}",body);
        Assert.DoesNotContain("?access=",body);
    }
}
