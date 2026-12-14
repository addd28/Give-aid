using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using GiveAid.Api.Controllers;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class CompletionWorkflowTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [SqlServerTheory]
    [InlineData("VND")]
    [InlineData("USD")]
    public async Task ClosedCampaignSandboxPaymentKeepsHistoricalFundsSeparate(string currency)
    {
        await using var s = await CompletionScenario.Open(campaignSandboxTesting: true);
        var now = s.Inner.Clock.GetUtcNow().UtcDateTime;
        int ngoId;
        await using (var db = s.Inner.Context())
        {
            var campaign = await db.Programmes.SingleAsync(p => p.Id == s.Inner.ProgrammeId, Ct);
            ngoId = campaign.NgoId;
            campaign.Currency = currency;
            campaign.Status = ProgrammeStatus.Completed;
            campaign.AcceptsDonations = false;
            campaign.TargetAmount = null;
            campaign.DonationOpensAtUtc = null;
            campaign.DonationClosesAtUtc = null;
            campaign.PaymentRecipientId = null;
            db.Donations.Add(new Donation
            {
                ProgrammeId = campaign.Id, UserId = s.Member.User.Id,
                DonorName = "Historical donor", DonorEmail = s.Member.User.Email,
                Currency = currency, Amount = 25m, Status = DonationStatus.Paid,
                CreatedAtUtc = now.AddHours(-1), PaidAtUtc = now.AddMinutes(-30),
                IdempotencyKey = Guid.NewGuid().ToString("N"), RequestHash = new string('A', 64)
            });
            await db.SaveChangesAsync(Ct);
        }

        using var donor = s.Client(s.Member);
        var checkoutPath = $"/api/checkout?programmeId={s.Inner.ProgrammeId}";
        var campaignPath = $"/api/programmes/{s.Inner.ProgrammeSlug}";
        var checkout = (await donor.GetFromJsonAsync<CheckoutInfo>(checkoutPath, Ct))!;
        Assert.True(checkout.CanPay);
        Assert.True(checkout.IsCampaignSandboxTest);
        Assert.Equal("USD", checkout.Currency);
        Assert.False(checkout.CollectOnBehalf);
        Assert.Equal("Give-AID test recipient", checkout.RecipientName);
        var givingPath = $"/api/programmes?ngoId={ngoId}&acceptsDonations=true";
        Assert.Empty((await donor.GetFromJsonAsync<PagedResponse<ProgrammeResponse>>(givingPath, Ct))!.Items);
        Assert.Single((await donor.GetFromJsonAsync<PagedResponse<ProgrammeResponse>>(givingPath + "&includeCampaignSandboxTests=true", Ct))!.Items);
        var before = (await donor.GetFromJsonAsync<PublicStatisticsResponse>("/api/statistics", Ct))!.TotalDonations;

        using var blocked = await donor.PostAsJsonAsync("/api/donations", s.DonationInput(10m), Ct);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        var input = new CreateDonationRequest
        {
            ProgrammeId = s.Inner.ProgrammeId, IsCampaignSandboxTest = true,
            Currency = "USD", Amount = 10m, IdempotencyKey = Guid.NewGuid().ToString("N")
        };
        using var production = s.Factory.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using var productionDonor = production.CreateClient();
        productionDonor.DefaultRequestHeaders.Authorization = new("Bearer", s.Member.AccessToken);
        Assert.False((await productionDonor.GetFromJsonAsync<CheckoutInfo>(checkoutPath, Ct))!.CanPay);
        using var denied = await productionDonor.PostAsJsonAsync("/api/donations", input, Ct);
        Assert.Equal(HttpStatusCode.Conflict, denied.StatusCode);

        using var created = (await donor.PostAsJsonAsync("/api/donations", input, Ct)).EnsureSuccessStatusCode();
        var donation = (await created.Content.ReadFromJsonAsync<DonationResponse>(Ct))!;
        Assert.True(donation.IsCampaignSandboxTest);
        Assert.True(donation.CanPay);
        Assert.Equal(s.Inner.ProgrammeId, donation.ProgrammeId);
        using var repeated = (await donor.PostAsJsonAsync("/api/donations", input, Ct)).EnsureSuccessStatusCode();
        Assert.Equal(donation.Id, (await repeated.Content.ReadFromJsonAsync<DonationResponse>(Ct))!.Id);

        var payPalPath = $"/api/paypal/donations/{donation.Id}";
        s.Gateway.AwaitApproval = true;
        using var order = (await donor.PostAsJsonAsync(payPalPath + "/mobile-order", new { }, Ct)).EnsureSuccessStatusCode();
        var approval = (await order.Content.ReadFromJsonAsync<PayPalResult>(Ct))!;
        Assert.NotNull(approval.ApprovalUrl);
        s.Gateway.Approve(approval.OrderId!);
        using var captured = (await donor.PostAsJsonAsync(payPalPath + "/capture", new { }, Ct)).EnsureSuccessStatusCode();
        Assert.Equal("Succeeded", (await captured.Content.ReadFromJsonAsync<PayPalResult>(Ct))!.Status);
        var receipt = (await donor.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{donation.Id}", Ct))!.Donation;
        Assert.True(receipt.IsCampaignSandboxTest);
        Assert.Equal("Paid", receipt.Status);

        var after = (await donor.GetFromJsonAsync<ProgrammeResponse>(campaignPath, Ct))!;
        Assert.Equal(currency, after.Currency);
        Assert.Equal("Completed", after.Status);
        Assert.False(after.AcceptsDonations);
        Assert.Equal(25m, after.RaisedAmount);
        Assert.Equal(1, after.SuccessfulDonationCount);
        var publicHistory = (await donor.GetFromJsonAsync<PagedResponse<PublicDonationResponse>>(campaignPath + "/donations", Ct))!;
        if (currency == "USD")
        {
            var oldDonation = Assert.Single(publicHistory.Items);
            Assert.Equal("USD", oldDonation.Currency);
            Assert.Equal(25m, oldDonation.Amount);
        }
        else Assert.Empty(publicHistory.Items);
        var report = (await donor.GetFromJsonAsync<FundReport>($"/api/accountability/funds?programmeId={s.Inner.ProgrammeId}", Ct))!;
        Assert.Equal("25.00", report.Received);
        Assert.Equal(before, (await donor.GetFromJsonAsync<PublicStatisticsResponse>("/api/statistics", Ct))!.TotalDonations);
    }

    [SqlServerFact]
    public async Task MobileWalletReturnsSandboxApprovalAndSettlesOnlyAfterProviderApproval()
    {
        await using var s = await CompletionScenario.Open();
        s.Gateway.AwaitApproval = true;
        using var donor = s.Client(s.Member);
        using var anonymous = s.Factory.CreateClient();
        var donation = await s.Donate(donor, 10m);
        var path = $"/api/paypal/donations/{donation.Id}";
        using var denied = await anonymous.PostAsJsonAsync(path + "/mobile-order", new { }, Ct);
        Assert.Contains(denied.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.Unauthorized });
        using var started = (await donor.PostAsJsonAsync(path + "/mobile-order", new { }, Ct)).EnsureSuccessStatusCode();
        var first = (await started.Content.ReadFromJsonAsync<PayPalResult>(Ct))!;
        Assert.Equal("https://www.sandbox.paypal.com/checkoutnow?token=" + first.OrderId, first.ApprovalUrl);
        using var retry = (await donor.PostAsJsonAsync(path + "/mobile-order", new { }, Ct)).EnsureSuccessStatusCode();
        Assert.Equal(first, await retry.Content.ReadFromJsonAsync<PayPalResult>(Ct));
        using var pending = (await donor.PostAsJsonAsync(path + "/capture", new { }, Ct)).EnsureSuccessStatusCode();
        Assert.Equal("Created", (await pending.Content.ReadFromJsonAsync<PayPalResult>(Ct))!.Status);
        Assert.Equal(0, s.Gateway.CaptureCalls);
        s.Gateway.Approve(first.OrderId!);
        using var captured = (await donor.PostAsJsonAsync(path + "/capture", new { }, Ct)).EnsureSuccessStatusCode();
        Assert.Equal("Succeeded", (await captured.Content.ReadFromJsonAsync<PayPalResult>(Ct))!.Status);
        Assert.Equal(1, s.Gateway.Captures);
    }

    [SqlServerFact]
    public async Task SignedWebhookAndCaptureShareOneCredit_AndRefundIsAppliedOnce()
    {
        await using var s = await CompletionScenario.Open();
        using var donor = s.Client(s.Member);
        using var webhook = s.Factory.CreateClient();
        var donation = await s.Donate(donor, 30m);
        var orderPath = $"/api/paypal/donations/{donation.Id}";
        using var created = (await donor.PostAsJsonAsync(orderPath + "/order", new { }, Ct)).EnsureSuccessStatusCode();
        var order = (await created.Content.ReadFromJsonAsync<PayPalResult>(Ct))!.OrderId!;
        var capture = "CAPTURE-" + order;
        using var providerCapture = await s.Gateway.Capture(new(), order, "provider-" + order, Ct);
        var webhookPath = "/api/paypal/webhooks/" + s.Tag + "G";
        var captured = new { event_type = "PAYMENT.CAPTURE.COMPLETED", resource = new { id = capture,
            supplementary_data = new { related_ids = new { order_id = order } } } };
        Assert.Equal(HttpStatusCode.BadRequest, (await webhook.PostAsJsonAsync(webhookPath, captured, Ct)).StatusCode);
        foreach (var header in new[] { "PAYPAL-AUTH-ALGO", "PAYPAL-CERT-URL", "PAYPAL-TRANSMISSION-ID", "PAYPAL-TRANSMISSION-SIG", "PAYPAL-TRANSMISSION-TIME" })
            webhook.DefaultRequestHeaders.Add(header, "test-signature");
        Assert.Equal(HttpStatusCode.Unauthorized, (await webhook.PostAsJsonAsync(webhookPath, captured, Ct)).StatusCode);
        s.Gateway.AcceptWebhook = true;
        var confirmations = await Task.WhenAll(
            donor.PostAsJsonAsync(orderPath + "/capture", new { }, Ct),
            webhook.PostAsJsonAsync(webhookPath, captured, Ct),
            webhook.PostAsJsonAsync(webhookPath, captured, Ct));
        Assert.All(confirmations, response => response.EnsureSuccessStatusCode());
        Assert.Equal(1, s.Gateway.Captures);
        await using (var db = s.Inner.Context())
            Assert.Single(await db.PaymentTransactions.Where(x => x.DonationId == donation.Id && x.ProviderReference == capture).ToListAsync(Ct));
        var refund = new { id = "REFUND-123", status = "COMPLETED", amount = new { currency_code = "USD", value = "8.25" },
            links = new[] { new { rel = "up", href = "https://api-m.sandbox.paypal.com/v2/payments/captures/" + capture } } };
        s.Gateway.Refund = JsonSerializer.Serialize(refund);
        var refunded = new { event_type = "PAYMENT.CAPTURE.REFUNDED", resource = refund };
        for (var i = 0; i < 2; i++) Assert.Equal(HttpStatusCode.NoContent, (await webhook.PostAsJsonAsync(webhookPath, refunded, Ct)).StatusCode);
        var report = (await donor.GetFromJsonAsync<FundReport>("/api/accountability/funds?programmeId=" + s.Inner.ProgrammeId, Ct))!;
        Assert.Equal("30.00", report.Received);
        Assert.Equal("8.25", report.Refunds);
        Assert.Equal("20.75", report.Remaining);
    }

    [SqlServerFact]
    public async Task VolunteerOpeningKeepsPublishedRevisionAndClosesAtOnePublicUrl()
    {
        await using var s = await CompletionScenario.Open();
        using var admin = s.Client(s.Admin);
        using var applicant = s.Client(s.Member);
        using var guest = s.Factory.CreateClient();
        PostRequest Draft(string title, bool publish, string? version = null) => new()
        {
            ProgrammeId = s.Inner.ProgrammeId, Kind = "VolunteerOpening", Title = title, Summary = "Help coordinate community visits",
            BodyHtml = "<h2>Responsibilities</h2><p>Coordinate visits</p><script>testMarker()</script>", Openings = 2,
            Requirements = "Community experience", Location = "Remote", TimeCommitment = "Two hours a week",
            Deadline = DateTimeOffset.UtcNow.AddDays(3).ToOffset(TimeSpan.FromHours(7)), Publish = publish, RowVersion = version
        };
        using var created = (await admin.PostAsJsonAsync("/api/admin/posts", Draft("Community coordinator", true), Ct)).EnsureSuccessStatusCode();
        var published = (await created.Content.ReadFromJsonAsync<PostResponse>(Ct))!;
        Assert.Equal("/volunteers/" + published.OpeningId, published.PublicPath);
        using var edited = (await admin.PutAsJsonAsync("/api/admin/posts/" + published.Id, Draft("New private title", false, published.RowVersion), Ct)).EnsureSuccessStatusCode();
        var draft = (await edited.Content.ReadFromJsonAsync<PostResponse>(Ct))!;
        Assert.True(draft.HasUnpublishedChanges);
        var publicPost = (await guest.GetFromJsonAsync<PostResponse>("/api/posts/opening/" + published.OpeningId, Ct))!;
        Assert.Equal("Community coordinator", publicPost.Content.Title);
        Assert.DoesNotContain("testMarker", publicPost.Content.BodyHtml);
        var entries = (await guest.GetFromJsonAsync<PagedResponse<PostResponse>>($"/api/posts?programmeId={s.Inner.ProgrammeId}&kind=VolunteerOpening", Ct))!;
        Assert.Equal(published.PublicPath, Assert.Single(entries.Items).PublicPath);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/admin/posts/" + published.Id, Ct)).StatusCode);
        var permitted = await s.Inner.Promote(await s.Inner.Register());
        using var scoped = s.Client(permitted);
        var restricted = new ProjectAccessRequest { Grants = new() { [s.Inner.ProgrammeId] = ProjectPermission.Finance } };
        (await admin.PutAsJsonAsync("/api/admin/project-workspaces/access/" + permitted.User.Id, restricted, Ct)).EnsureSuccessStatusCode();
        var application = await s.Apply(applicant, published.OpeningId!.Value);
        Assert.Equal(HttpStatusCode.Forbidden, (await scoped.GetAsync($"/api/admin/volunteers/applications/{application.Id}/cv", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await scoped.GetAsync("/api/admin/posts/" + published.Id, Ct)).StatusCode);
        (await admin.PutAsJsonAsync("/api/admin/posts/" + published.Id + "/close", new { draft.RowVersion }, Ct)).EnsureSuccessStatusCode();
        var closed = (await guest.GetFromJsonAsync<PostResponse>("/api/posts/opening/" + published.OpeningId, Ct))!;
        Assert.False(closed.CanApply);
        using var late = s.ApplicationForm();
        Assert.Equal(HttpStatusCode.Conflict, (await applicant.PostAsync($"/api/volunteer-opportunities/{published.OpeningId}/applications", late, Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task SingleGiveAidRecipient_GuestAndMember_CaptureDuplicatesAndReportsStaySeparate()
    {
        await using var s = await CompletionScenario.Open(giveAidCardFields: false); using var owner = s.Client(s.Member); using var admin = s.Client(s.Admin); using var guest = s.Factory.CreateClient();
        var platformConfig = (await guest.GetFromJsonAsync<CheckoutInfo>("/api/checkout", Ct))!;
        var campaignConfig = (await guest.GetFromJsonAsync<CheckoutInfo>($"/api/checkout?programmeId={s.Inner.ProgrammeId}", Ct))!;
        Assert.True(platformConfig.CanPay);
        Assert.False(platformConfig.CardFieldsEnabled);
        Assert.False(platformConfig.CollectOnBehalf);
        Assert.Equal("MERCHANTGIVEAID", platformConfig.MerchantId);
        Assert.True(campaignConfig.CanPay);
        Assert.False(campaignConfig.CardFieldsEnabled);
        Assert.True(campaignConfig.CollectOnBehalf);
        Assert.Equal("MERCHANTGIVEAID", campaignConfig.MerchantId);
        var checkout = (await guest.PostAsJsonAsync("/api/guest-donations/checkout",new {},Ct)).EnsureSuccessStatusCode();
        guest.DefaultRequestHeaders.Add("X-Guest-Checkout", (await checkout.Content.ReadFromJsonAsync<GuestCheckoutResponse>(Ct))!.CheckoutToken);
        var supportReply = await guest.PostAsJsonAsync("/api/guest-donations",new CreateDonationRequest { IsGiveAidSupport=true,Amount=12.25m,Currency="USD",DonorName="Sandbox guest",DonorEmail="guest@example.invalid",IdempotencyKey=Guid.NewGuid().ToString("N") },Ct);
        Assert.Equal(HttpStatusCode.Created,supportReply.StatusCode); var support=(await supportReply.Content.ReadFromJsonAsync<DonationResponse>(Ct))!;
        guest.DefaultRequestHeaders.Add("X-Donation-Access",support.GuestAccessToken);
        var campaign=await s.Donate(owner,23.75m);
        Assert.Equal("Give-AID test recipient", support.RecipientName); Assert.Equal("Give-AID test recipient",campaign.RecipientName);
        foreach (var (client,d) in new[] { (guest,support), (owner,campaign) })
        {
            (await client.PostAsJsonAsync($"/api/paypal/donations/{d.Id}/order",new {},Ct)).EnsureSuccessStatusCode();
            var results=await Task.WhenAll(client.PostAsJsonAsync($"/api/paypal/donations/{d.Id}/capture",new {},Ct),client.PostAsJsonAsync($"/api/paypal/donations/{d.Id}/capture",new {},Ct));
            foreach(var response in results) { response.EnsureSuccessStatusCode(); Assert.Equal("Succeeded",(await response.Content.ReadFromJsonAsync<PayPalResult>(Ct))!.Status); }
        }
        Assert.Equal(2,s.Gateway.Captures);
        var p=(await owner.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{s.Inner.ProgrammeSlug}",Ct))!;
        Assert.Equal(23.75m,p.RaisedAmount); Assert.Equal(1,p.SuccessfulDonationCount);
        var a=(await admin.GetFromJsonAsync<DonationStatisticsResponse>("/api/admin/donations/statistics?currency=USD&targetType=GiveAid",Ct))!;
        var b=(await admin.GetFromJsonAsync<DonationStatisticsResponse>($"/api/admin/donations/statistics?currency=USD&targetType=Programme&programmeId={p.Id}",Ct))!;
        Assert.Equal(12.25m,a.PaidAmount); Assert.Equal(23.75m,b.PaidAmount);
        var history=(await owner.GetFromJsonAsync<PagedResponse<DonationResponse>>("/api/donations",Ct))!; Assert.Single(history.Items); Assert.Equal(campaign.Id,history.Items[0].Id);
        await using var db=s.Inner.Context(); Assert.Equal(2,await db.PaymentTransactions.CountAsync(x=>x.Provider=="PayPalSandbox",Ct));
        Assert.Equal("MERCHANTGIVEAID",(await db.Donations.SingleAsync(x=>x.Id==campaign.Id,Ct)).RecipientMerchantId);
    }
    [SqlServerFact]
    public async Task AdminChecksAuthenticationAndWaitsForPayerApprovalBeforeCapturing()
    {
        await using var s = await CompletionScenario.Open();
        using var admin = s.Client(s.Admin);
        using var owner = s.Client(s.Member);
        var connectionPath = $"/api/admin/recipients/{s.GiveAidRecipient}/connection-check";
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsync(connectionPath, null, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync(connectionPath, null, Ct)).StatusCode);
        Assert.Equal("local-test-giveaid", s.Gateway.CheckedClientId);

        await using var db = s.Inner.Context();
        var programme = await db.Programmes.SingleAsync(x => x.Id == s.Inner.ProgrammeId, Ct);
        var assignmentPath = $"/api/admin/programmes/{programme.Id}/recipient";
        var differentRecipient = new RecipientAssignment { RecipientId = int.MaxValue, RowVersion = Convert.ToBase64String(programme.RowVersion) };
        var otherNgoId = await db.Ngos.Where(x => x.Id != programme.NgoId && x.IsActive).Select(x => x.Id).FirstAsync(Ct);
        var orgRecipient = new RecipientRequest { Name = "Separate Org", ConfigurationKey = s.Tag + "Org", MerchantId = "MERCHANTORG", NgoId = otherNgoId, IsGiveAid = false };
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/recipients", orgRecipient, Ct)).StatusCode);

        var donation = await s.Donate(owner, 5m);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync(assignmentPath, differentRecipient, Ct)).StatusCode);
        var path = $"/api/paypal/donations/{donation.Id}";
        s.Gateway.AwaitApproval = true;
        var order = (await (await owner.PostAsJsonAsync(path + "/order", new { }, Ct)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<PayPalResult>(Ct))!;
        var pending = (await (await admin.PostAsJsonAsync(path + "/capture", new { }, Ct)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<PayPalResult>(Ct))!;
        Assert.Equal("Created", pending.Status);
        Assert.Equal(order.OrderId, pending.OrderId);
        Assert.Equal(0, s.Gateway.CaptureCalls);
        s.Gateway.Approve(order.OrderId!);
        var paid = (await (await admin.PostAsJsonAsync(path + "/capture", new { }, Ct)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<PayPalResult>(Ct))!;
        Assert.Equal("Succeeded", paid.Status);
        Assert.Equal(1, s.Gateway.CaptureCalls);
    }
    [SqlServerFact]
    public async Task MissingConfiguration_ClosedCampaign_OtherAccountAndClientPaidAreRejected()
    {
        await using var s=await CompletionScenario.Open(); using var owner=s.Client(s.Member); using var other=s.Client(await s.Inner.Register());
        await using(var db=s.Inner.Context()) { var r=await db.PaymentRecipients.SingleAsync(x=>x.Id==s.GiveAidRecipient,Ct);r.IsApproved=false;await db.SaveChangesAsync(Ct); }
        Assert.Equal(HttpStatusCode.ServiceUnavailable,(await owner.PostAsJsonAsync("/api/donations",s.DonationInput(),Ct)).StatusCode);
        var info=(await owner.GetFromJsonAsync<CheckoutInfo>("/api/checkout?programmeId="+s.Inner.ProgrammeId,Ct))!;Assert.False(info.CanPay);Assert.Null(info.ClientId);
        await using(var db=s.Inner.Context()) { var r=await db.PaymentRecipients.SingleAsync(x=>x.Id==s.GiveAidRecipient,Ct);r.IsApproved=true;await db.SaveChangesAsync(Ct); }
        var donation=await s.Donate(owner,5m);
        Assert.Equal(HttpStatusCode.NotFound,(await other.PostAsJsonAsync($"/api/paypal/donations/{donation.Id}/order",new {},Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await owner.PostAsJsonAsync("/api/donations", new { programmeId=s.Inner.ProgrammeId,amount="5",currency="USD",idempotencyKey=Guid.NewGuid().ToString("N"),status="Paid",recipientName="attacker" },Ct)).StatusCode);
        await using(var db=s.Inner.Context()) { var p=await db.Programmes.SingleAsync(x=>x.Id==s.Inner.ProgrammeId,Ct);p.AcceptsDonations=false;await db.SaveChangesAsync(Ct); }
        Assert.Equal(HttpStatusCode.Conflict,(await owner.PostAsJsonAsync($"/api/paypal/donations/{donation.Id}/order",new {},Ct)).StatusCode);
    }
    [SqlServerFact]
    public async Task RecipientSnapshotSurvivesConfigurationChange_DeclineTimeoutAndCancellationRecover()
    {
        await using var s=await CompletionScenario.Open();using var owner=s.Client(s.Member);
        var d=await s.Donate(owner,8m);
        await using(var db=s.Inner.Context()) { var r=await db.PaymentRecipients.SingleAsync(x=>x.Id==s.GiveAidRecipient,Ct);r.Name="Changed display name";r.IsApproved=false;await db.SaveChangesAsync(Ct); }
        (await owner.PostAsJsonAsync($"/api/paypal/donations/{d.Id}/order",new {},Ct)).EnsureSuccessStatusCode();
        s.Gateway.Decline=true; var declined=(await owner.PostAsJsonAsync($"/api/paypal/donations/{d.Id}/capture",new {},Ct)).EnsureSuccessStatusCode();
        Assert.Equal("Failed",(await declined.Content.ReadFromJsonAsync<PayPalResult>(Ct))!.Status);
        s.Gateway.Decline=false; (await owner.PostAsJsonAsync($"/api/paypal/donations/{d.Id}/order",new {},Ct)).EnsureSuccessStatusCode();
        s.Gateway.LoseCaptureResponse=true; var unknown=await owner.PostAsJsonAsync($"/api/paypal/donations/{d.Id}/capture",new {},Ct);
        Assert.Equal("Processing",(await unknown.Content.ReadFromJsonAsync<PayPalResult>(Ct))!.Status);
        var recovered=await owner.PostAsJsonAsync($"/api/paypal/donations/{d.Id}/capture",new {},Ct);Assert.Equal("Succeeded",(await recovered.Content.ReadFromJsonAsync<PayPalResult>(Ct))!.Status);
        var detail=(await owner.GetFromJsonAsync<DonationDetailResponse>($"/api/donations/{d.Id}",Ct))!;Assert.Equal("Paid",detail.Donation.Status);Assert.Equal("Give-AID test recipient",detail.Donation.RecipientName);Assert.Equal(1,s.Gateway.Captures);
        await using(var db=s.Inner.Context()) { var r=await db.PaymentRecipients.SingleAsync(x=>x.Id==s.GiveAidRecipient,Ct);r.IsApproved=true;await db.SaveChangesAsync(Ct); }
        var cancel=await s.Donate(owner,3m);(await owner.PostAsJsonAsync($"/api/paypal/donations/{cancel.Id}/order",new {},Ct)).EnsureSuccessStatusCode();
        Assert.Equal("Cancelled",(await (await owner.PostAsJsonAsync($"/api/paypal/donations/{cancel.Id}/cancel",new {},Ct)).Content.ReadFromJsonAsync<PayPalResult>(Ct))!.Status);
    }
    [SqlServerFact]
    public async Task SponsorsEvidenceAndExpensePublication_HidePrivateOriginal_KeepUpdatesOutOfSpent()
    {
        await using var s=await CompletionScenario.Open(); using var admin=s.Client(s.Admin);using var owner=s.Client(s.Member);
        await using(var db=s.Inner.Context()) { db.Partners.AddRange(new Partner{Name=s.Tag+" one"},new Partner{Name=s.Tag+" two"});await db.SaveChangesAsync(Ct); }
        List<int> partners;await using(var db=s.Inner.Context()) partners=await db.Partners.Where(x=>x.Name.StartsWith(s.Tag)).Select(x=>x.Id).ToListAsync(Ct);
        foreach(var partner in partners) (await admin.PutAsJsonAsync($"/api/admin/accountability/campaigns/{s.Inner.ProgrammeId}/sponsors",new SponsorRequest{PartnerId=partner,Role="Supporting organization",IsConfirmed=true,Evidence="Written confirmation for local test",DisplayOrder=partners.IndexOf(partner)},Ct)).EnsureSuccessStatusCode();
        var sponsors=(await owner.GetFromJsonAsync<List<SponsorResponse>>($"/api/accountability/campaigns/{s.Inner.ProgrammeId}/sponsors",Ct))!;Assert.Equal(2,sponsors.Count);Assert.All(sponsors,x=>Assert.Null(x.Evidence));
        var d=await s.Donate(owner,30m);(await owner.PostAsJsonAsync($"/api/paypal/donations/{d.Id}/order",new {},Ct)).EnsureSuccessStatusCode();(await owner.PostAsJsonAsync($"/api/paypal/donations/{d.Id}/capture",new {},Ct)).EnsureSuccessStatusCode();
        var draft=(await (await admin.PostAsJsonAsync("/api/admin/accountability/funds",s.Expense(),Ct)).Content.ReadFromJsonAsync<FundEntryResponse>(Ct))!;
        var report=(await owner.GetFromJsonAsync<FundReport>("/api/accountability/funds?programmeId="+s.Inner.ProgrammeId,Ct))!;Assert.Empty(report.Timeline);Assert.Equal("0.00",report.Spent);
        using(var form=new MultipartFormDataContent()) { form.Add(s.Pdf(),"file","private.pdf");form.Add(new StringContent(draft.RowVersion!),"rowVersion");(await admin.PostAsync($"/api/admin/accountability/funds/{draft.Id}/document",form,Ct)).EnsureSuccessStatusCode(); }
        Assert.Equal(HttpStatusCode.NotFound,(await owner.GetAsync($"/api/accountability/documents/{draft.Id}",Ct)).StatusCode);
        var fresh=(await admin.GetFromJsonAsync<PagedResponse<FundEntryResponse>>("/api/admin/accountability/funds?programmeId="+s.Inner.ProgrammeId,Ct))!.Items.Single();
        fresh = await Transition(admin, fresh, "Submit");
        fresh = await Transition(admin, fresh, "Reconcile");
        report = (await owner.GetFromJsonAsync<FundReport>("/api/accountability/funds?programmeId=" + s.Inner.ProgrammeId, Ct))!;
        Assert.Empty(report.Timeline);
        Assert.Equal("0.00", report.Spent);
        fresh = await Transition(admin, fresh, "Publish");
        (await admin.PostAsJsonAsync("/api/admin/accountability/funds",new FundEntryRequest {ProgrammeId=s.Inner.ProgrammeId,Kind="CampaignUpdate",Amount=0,Title="Supplies delivered",Description="Outcome update",ReportedBy="Local test organization",OccurredAtUtc=DateTime.UtcNow.AddHours(-1),IsReconciled=true,IsPublished=true},Ct)).EnsureSuccessStatusCode();
        report=(await owner.GetFromJsonAsync<FundReport>("/api/accountability/funds?programmeId="+s.Inner.ProgrammeId,Ct))!;
        Assert.Equal("5.00",report.Spent);Assert.Equal("24.00",report.Remaining);Assert.Equal(2,report.Timeline.Count);Assert.False(report.Timeline.Single(x=>x.Kind=="Expense").HasDocument);
        Assert.Equal("1.00", report.Fees);
        Assert.False(report.FeesIncomplete);
        Assert.True(report.ContainsSandboxPayments);
        Assert.Equal("CampaignUpdate", report.Timeline[0].Kind);
        var documentPath = $"/api/site-document?path=%2Fprogrammes%2F{s.Inner.ProgrammeSlug}%3Ftab%3Dfunds";
        var publicHtml = (await owner.GetFromJsonAsync<PublicDocument>(documentPath, Ct))!.Html;
        Assert.Contains("Supplies delivered", publicHtml);
        Assert.DoesNotContain($"/api/accountability/documents/{draft.Id}", publicHtml);
        Assert.Equal(HttpStatusCode.Forbidden,(await owner.GetAsync($"/api/admin/accountability/documents/{draft.Id}?original=true",Ct)).StatusCode);
        fresh=(await admin.GetFromJsonAsync<PagedResponse<FundEntryResponse>>("/api/admin/accountability/funds?programmeId="+s.Inner.ProgrammeId,Ct))!.Items.Single(x=>x.Id==draft.Id);
        using(var form=new MultipartFormDataContent()) {
            form.Add(s.Pdf("%PDF-1.4\nPUBLIC REDACTED COPY\n%%EOF"),"file","redacted.pdf");form.Add(new StringContent(fresh.RowVersion!),"rowVersion");form.Add(new StringContent("true"),"publicCopy");
            (await admin.PostAsync($"/api/admin/accountability/funds/{draft.Id}/document",form,Ct)).EnsureSuccessStatusCode();
        }
        Assert.Equal(HttpStatusCode.NotFound,(await owner.GetAsync($"/api/accountability/documents/{draft.Id}",Ct)).StatusCode);
        fresh=(await admin.GetFromJsonAsync<PagedResponse<FundEntryResponse>>("/api/admin/accountability/funds?programmeId="+s.Inner.ProgrammeId,Ct))!.Items.Single(x=>x.Id==draft.Id);
        await Transition(admin, fresh, "ApproveEvidence");
        Assert.Contains("PUBLIC REDACTED COPY",await owner.GetStringAsync($"/api/accountability/documents/{draft.Id}",Ct));
        using (var receipt = await owner.GetAsync($"/api/accountability/documents/{draft.Id}", Ct))
        {
            Assert.Equal("application/pdf", receipt.Content.Headers.ContentType!.MediaType);
            Assert.Null(receipt.Content.Headers.ContentDisposition);
            Assert.Equal("nosniff", receipt.Headers.GetValues("X-Content-Type-Options").Single());
        }
        Assert.DoesNotContain("PUBLIC REDACTED COPY",await admin.GetStringAsync($"/api/admin/accountability/documents/{draft.Id}?original=true",Ct));
        publicHtml = (await owner.GetFromJsonAsync<PublicDocument>(documentPath, Ct))!.Html;
        Assert.Contains($"/api/accountability/documents/{draft.Id}", publicHtml);
        await using (var db = s.Inner.Context())
        {
            var payment = await db.PaymentTransactions.SingleAsync(x => x.Donation.ProgrammeId == s.Inner.ProgrammeId, Ct);
            payment.ProviderFee = null;
            await db.SaveChangesAsync(Ct);
        }
        report = (await owner.GetFromJsonAsync<FundReport>($"/api/accountability/funds?programmeId={s.Inner.ProgrammeId}", Ct))!;
        Assert.Null(report.Fees);
        Assert.True(report.FeesIncomplete);
        Assert.Equal("25.00", report.Remaining);
    }
    private static async Task<FundEntryResponse> Transition(HttpClient admin, FundEntryResponse entry, string action)
    {
        using var response = await admin.PostAsJsonAsync($"/api/admin/accountability/funds/{entry.Id}/transition",
            new FundTransitionRequest { Action = action, RowVersion = entry.RowVersion! }, Ct);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<FundEntryResponse>(Ct))!;
    }
    [SqlServerFact]
    public async Task VolunteerCvOwnership_DuplicateDeadlineAndReviewTransitions_AreEnforced()
    {
        await using var s=await CompletionScenario.Open();using var admin=s.Client(s.Admin);using var owner=s.Client(s.Member);using var other=s.Client(await s.Inner.Register());
        var o=await s.Opportunity(admin);var a=await s.Apply(owner,o.Id);
        Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync($"/api/applications/{a.Id}/cv",Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await owner.GetAsync($"/api/applications/{a.Id}/cv",Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await admin.GetAsync($"/api/admin/volunteers/applications/{a.Id}/cv",Ct)).StatusCode);
        using var duplicate=s.ApplicationForm();Assert.Equal(HttpStatusCode.Conflict,(await owner.PostAsync($"/api/volunteer-opportunities/{o.Id}/applications",duplicate,Ct)).StatusCode);
        using var fake=s.ApplicationForm("not a pdf");Assert.Equal(HttpStatusCode.BadRequest,(await other.PostAsync($"/api/volunteer-opportunities/{o.Id}/applications",fake,Ct)).StatusCode);
        using var oversized=s.ApplicationForm("%PDF-1.4\n"+new string('a',5*1024*1024)+"\n%%EOF");Assert.Equal(HttpStatusCode.BadRequest,(await other.PostAsync($"/api/volunteer-opportunities/{o.Id}/applications",oversized,Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync($"/api/admin/volunteers/applications/{a.Id}/review",new ApplicationReviewRequest{Status="Accepted",RowVersion=a.RowVersion},Ct)).StatusCode);
        (await admin.PutAsJsonAsync($"/api/admin/volunteers/applications/{a.Id}/review",new ApplicationReviewRequest{Status="Screened",RowVersion=a.RowVersion,InternalNotes="Private screening note"},Ct)).EnsureSuccessStatusCode();
        var mine=(await owner.GetFromJsonAsync<ApplicationResponse>($"/api/applications/{a.Id}",Ct))!;Assert.Equal("Screened",mine.Status);Assert.Null(mine.InternalNotes);
        await using(var db=s.Inner.Context()) { var row=await db.VolunteerOpportunities.SingleAsync(x=>x.Id==o.Id,Ct);row.DeadlineUtc=DateTime.UtcNow.AddMinutes(-1);await db.SaveChangesAsync(Ct); }
        using var late=s.ApplicationForm();Assert.Equal(HttpStatusCode.Conflict,(await other.PostAsync($"/api/volunteer-opportunities/{o.Id}/applications",late,Ct)).StatusCode);
    }
    [SqlServerFact]
    public async Task InterviewFailureRetryAndReschedule_PersistOneScheduleAndCurrentEmailContent()
    {
        await using var s=await CompletionScenario.Open();using var admin=s.Client(s.Admin);using var owner=s.Client(s.Member);
        var o=await s.Opportunity(admin);var a=await s.Apply(owner,o.Id);
        (await admin.PutAsJsonAsync($"/api/admin/volunteers/applications/{a.Id}/review",new ApplicationReviewRequest{Status="Screened",RowVersion=a.RowVersion},Ct)).EnsureSuccessStatusCode();
        a=(await admin.GetFromJsonAsync<ApplicationResponse>($"/api/admin/volunteers/applications/{a.Id}",Ct))!;
        s.Mailer.Fail=true;
        var schedulePath = $"/api/admin/volunteers/applications/{a.Id}/interview";
        var initial = s.Interview(a);
        (await admin.PutAsJsonAsync(schedulePath, initial, Ct)).EnsureSuccessStatusCode();
        (await admin.PutAsJsonAsync(schedulePath, initial, Ct)).EnsureSuccessStatusCode();
        var pending = (await owner.GetFromJsonAsync<ApplicationResponse>($"/api/applications/{a.Id}", Ct))!;
        Assert.Equal("InterviewScheduled", pending.Status);
        Assert.NotNull(pending.Interview);
        await using (var db = s.Inner.Context()) Assert.Single(await db.InterviewNotifications.Where(x => x.ApplicationId == a.Id).ToListAsync(Ct));
        await s.DispatchEmail(Ct);
        a=(await admin.GetFromJsonAsync<ApplicationResponse>($"/api/admin/volunteers/applications/{a.Id}",Ct))!;Assert.Equal("InterviewScheduled",a.Status);Assert.Equal("Failed",a.Interview!.EmailStatus);
        s.Mailer.Fail=false;(await admin.PostAsJsonAsync($"/api/admin/volunteers/applications/{a.Id}/interview/resend",new {},Ct)).EnsureSuccessStatusCode();
        await s.DispatchEmail(Ct);
        a=(await admin.GetFromJsonAsync<ApplicationResponse>($"/api/admin/volunteers/applications/{a.Id}",Ct))!;Assert.Equal("Sent",a.Interview!.EmailStatus);var scheduleId=a.Interview.Id;
        (await admin.PutAsJsonAsync(schedulePath,s.Interview(a,2),Ct)).EnsureSuccessStatusCode();
        a = (await admin.GetFromJsonAsync<ApplicationResponse>($"/api/admin/volunteers/applications/{a.Id}",Ct))!;
        (await admin.PutAsJsonAsync(schedulePath,s.Interview(a,3),Ct)).EnsureSuccessStatusCode();
        await s.DispatchEmail(Ct);
        await s.DispatchEmail(Ct);
        var mine=(await owner.GetFromJsonAsync<ApplicationResponse>($"/api/applications/{a.Id}",Ct))!;Assert.Equal(scheduleId,mine.Interview!.Id);Assert.Equal(3,mine.Interview.Revision);
        await using (var db = s.Inner.Context()) Assert.Equal(["Sent", "Skipped", "Sent"], await db.InterviewNotifications
            .Where(x => x.ApplicationId == a.Id).OrderBy(x => x.Revision).Select(x => x.Status).ToListAsync(Ct));
        var composed=InterviewMailer.Compose(s.Mailer.Messages.Last(),"http://localhost:5173");Assert.StartsWith("Updated interview invitation",composed.Subject);Assert.Contains("UTC+07:00",composed.Body);Assert.Contains("/user/applications/"+a.Id,composed.Body);
    }
    [SqlServerFact]
    public async Task InterviewInvitation_IsAcceptedByLocalSmtpCapture()
    {
        await using var catcher=new LocalSmtpCapture(true);catcher.Accept.TrySetResult();
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Email:Enabled"]="true",["Email:Host"]="127.0.0.1",["Email:Port"]=catcher.Port.ToString(),["Email:FromAddress"]="giveaid@example.invalid",["Email:PublicBaseUrl"]="http://localhost:5173" }).Build();
        await new InterviewMailer(config).Send(new("candidate@example.invalid","Community coordinator",DateTime.UtcNow.AddDays(1),"Online","https://meet.example.invalid/room","contact@example.invalid","Prepare your CV",123,1),Ct);
        Assert.True(catcher.Received.Task.IsCompleted);Assert.Contains("candidate@example.invalid",catcher.Message);var subjectLine = catcher.Message.Split("\r\n").Single(x=>x.StartsWith("Subject:")); Assert.Contains("Subject:",subjectLine); var body=catcher.Message.Split("\r\n\r\n",2)[1]; if(catcher.Message.Contains("base64",StringComparison.OrdinalIgnoreCase)) body=Encoding.UTF8.GetString(Convert.FromBase64String(body.Trim())); Assert.Contains("UTC+07:00",body); Assert.Contains("/user/applications/123",body);
    }
    [Theory]
    [InlineData("Submitted","Accepted",false)][InlineData("Submitted","Rejected",true)][InlineData("Submitted","Screened",true)][InlineData("Screened","Accepted",false)][InlineData("InterviewScheduled","Accepted",true)][InlineData("Rejected","Screened",false)]
    public void ApplicationTransitionsDistinguishScreeningAndSelection(string from,string to,bool expected)=>Assert.Equal(expected,VolunteerService.CanTransition(from,to));
    [Theory]
    [InlineData("merchant")][InlineData("amount")][InlineData("currency")][InlineData("invoice")][InlineData("pending")]
    public async Task CaptureVerificationRejectsMismatchedProviderData(string fault)
    {
        var gateway=new TestPayPalGateway();var d=new Donation{Id=1,DonationCode="donation-code",Amount=20,Currency="USD",RecipientMerchantId="RIGHTMERCHANT"};var p=new PaymentTransaction{Id=1,TransactionCode="TX-ONE",Amount=20,Currency="USD"};
        using var order=await gateway.Create(new(),d,p,Ct);p.PayPalOrderId=order.RootElement.GetProperty("id").GetString();using var capture=await gateway.Capture(new(),p.PayPalOrderId!,"capture-TX-ONE",Ct);using var valid=await gateway.Get(new(),p.PayPalOrderId!,Ct);Assert.NotNull(PayPalService.Match(valid.RootElement,d,p));
        var node=JsonNode.Parse(valid.RootElement.GetRawText())!;var unit=node["purchase_units"]![0]!;
        if(fault=="merchant")unit["payee"]!["merchant_id"]="WRONG";
        if(fault=="amount")unit["payments"]!["captures"]![0]!["amount"]!["value"]="21.00";
        if(fault=="currency")unit["payments"]!["captures"]![0]!["amount"]!["currency_code"]="EUR";
        if(fault=="invoice")unit["invoice_id"]="TX-OTHER";
        if(fault=="pending")unit["payments"]!["captures"]![0]!["status"]="PENDING";
        using var invalid=JsonDocument.Parse(node.ToJsonString());Assert.Null(PayPalService.Match(invalid.RootElement,d,p));
    }
}

internal sealed class TestPayPalGateway : IPayPalGateway
{
    private readonly ConcurrentDictionary<string,JsonObject> orders=new();private readonly HashSet<string> captured=[];
    public int Captures;public bool Decline;public bool LoseCaptureResponse;
    public int CaptureCalls;
    public bool AwaitApproval;
    public bool AcceptWebhook;
    public string? Refund;
    public string? CheckedClientId;
    public Task<bool> VerifyWebhook(PayPalAccount account, IReadOnlyDictionary<string, string> headers, JsonElement payload, CancellationToken ct)
        => Task.FromResult(AcceptWebhook && headers["PAYPAL-TRANSMISSION-SIG"] == "test-signature");
    public Task<JsonDocument> GetRefund(PayPalAccount account, string refundId, CancellationToken ct) => Task.FromResult(JsonDocument.Parse(Refund!));
    public Task CheckConnection(PayPalAccount account, CancellationToken ct)
    {
        CheckedClientId = account.ClientId;
        return Task.CompletedTask;
    }
    public void Approve(string id) => orders[id]["status"] = "APPROVED";
    public async Task<JsonDocument> CreateWallet(PayPalAccount account, Donation donation, PaymentTransaction payment, Uri returnBase, CancellationToken ct)
    {
        using var order = await Create(account, donation, payment, ct);
        var id = order.RootElement.GetProperty("id").GetString()!;
        orders[id]["links"] = JsonSerializer.SerializeToNode(new[] {
            new { rel = "approve", href = "https://example.invalid/not-paypal" },
            new { rel = "approve", href = "https://www.sandbox.paypal.com/checkoutnow?token=" + id }
        });
        return await Get(account, id, ct);
    }

    public Task<JsonDocument> Create(PayPalAccount a,Donation d,PaymentTransaction p,CancellationToken ct)
    {
        var id="ORDER-"+p.Id;orders.TryAdd(id,JsonSerializer.SerializeToNode(new {id,intent="CAPTURE",status=AwaitApproval ? "CREATED" : "APPROVED",purchase_units=new[]{new{reference_id=d.DonationCode,custom_id=d.DonationCode,invoice_id=p.TransactionCode,payee=new{merchant_id=d.RecipientMerchantId},amount=new{currency_code=d.Currency,value=d.Amount.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)}}}})!.AsObject());
        return Task.FromResult(JsonDocument.Parse(orders[id].ToJsonString()));
    }
    public Task<JsonDocument> Capture(PayPalAccount a,string id,string key,CancellationToken ct)
    {
        CaptureCalls++;
        if(Decline)return Task.FromResult(JsonDocument.Parse("{\"details\":[{\"issue\":\"INSTRUMENT_DECLINED\"}]}"));
        lock(captured) if(captured.Add(key)) {Captures++;var order=orders[id];order["status"]="COMPLETED";var unit=order["purchase_units"]![0]!;unit["payments"]=JsonSerializer.SerializeToNode(new{captures=new[]{new{id="CAPTURE-"+id,status="COMPLETED",final_capture=true,amount=unit["amount"]!.DeepClone(),seller_receivable_breakdown=new{paypal_fee=new{currency_code="USD",value="1.00"}}}}});}
        if(LoseCaptureResponse){LoseCaptureResponse=false;throw new HttpRequestException("Local test: provider response lost after capture");}
        return Get(a,id,ct);
    }
    public Task<JsonDocument> Get(PayPalAccount a,string id,CancellationToken ct)=>Task.FromResult(JsonDocument.Parse(orders[id].ToJsonString()));
}
internal sealed class TestInterviewMailer : IInterviewMailer
{
    public bool Fail;public List<InterviewMail> Messages {get;}=[];
    public Task Send(InterviewMail input,CancellationToken ct){if(Fail)throw new InvalidOperationException("Local test mail failure");Messages.Add(input);return Task.CompletedTask;}
}
internal sealed class CompletionScenario : IAsyncDisposable
{
    public FinancialScenario Inner {get;private set;}=null!;public WebApplicationFactory<Program> Factory {get;private set;}=null!;
    public TestPayPalGateway Gateway {get;}=new();public TestInterviewMailer Mailer {get;}=new();
    public AuthResponse Member {get;private set;}=null!;public AuthResponse Admin {get;private set;}=null!;
    public string Tag {get;}="completion-"+Guid.NewGuid().ToString("N");public int GiveAidRecipient;private int supportPage;
    public static async Task<CompletionScenario> Open(bool giveAidCardFields = true, bool campaignSandboxTesting = false)
    {
        var s=new CompletionScenario {Inner=await FinancialScenario.Open()};
        s.Member=await s.Inner.Register();s.Admin=await s.Inner.Promote(await s.Inner.Register());
        await using(var db=s.Inner.Context()) {
            var p=await db.Programmes.SingleAsync(x=>x.Id==s.Inner.ProgrammeId);p.Currency="USD";
            var g=new PaymentRecipient{Name="Give-AID test recipient",ConfigurationKey=s.Tag+"G",MerchantId="MERCHANTGIVEAID",IsGiveAid=true,IsApproved=true};
            db.Add(g);
            var page=new ContentPage{Slug="support-giveaid",Title="Support Give-AID",Body="Approved purpose for local tests only.",IsPublished=true,PublishedAtUtc=DateTime.UtcNow.AddMinutes(-1)};db.Add(page);await db.SaveChangesAsync();
            s.GiveAidRecipient=g.Id;s.supportPage=page.Id;p.PaymentRecipientId=g.Id;p.CollectOnBehalf=true;await db.SaveChangesAsync();
        }
        s.Factory=s.Inner.Factory.WithWebHostBuilder(b=>b.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?> {
            [$"PayPal:Accounts:{s.Tag}G:ClientId"]="local-test-giveaid",[$"PayPal:Accounts:{s.Tag}G:ClientSecret"]="local-test-secret",[$"PayPal:Accounts:{s.Tag}G:MerchantId"]="MERCHANTGIVEAID",[$"PayPal:Accounts:{s.Tag}G:CardFieldsEnabled"]=giveAidCardFields.ToString(),[$"PayPal:Accounts:{s.Tag}G:WebhookId"]="local-test-webhook",
            ["Storage:PrivateRoot"]=Path.Combine(Path.GetTempPath(),"GiveAidCompletionTests",s.Tag),["Email:Enabled"]="false",
            ["PayPal:MobileReturnBaseUrl"]="https://giveaid.example.invalid",
            ["Payments:CampaignSandboxTestRecipientId"]=campaignSandboxTesting ? s.GiveAidRecipient.ToString(System.Globalization.CultureInfo.InvariantCulture) : null
        })).ConfigureServices(services=>{services.RemoveAll<IPayPalGateway>();services.AddSingleton<IPayPalGateway>(s.Gateway);services.RemoveAll<IInterviewMailer>();services.AddSingleton<IInterviewMailer>(s.Mailer);}));return s;
    }
    public HttpClient Client(AuthResponse auth){var c=Factory.CreateClient();c.DefaultRequestHeaders.Authorization=new("Bearer",auth.AccessToken);return c;}
    public CreateDonationRequest DonationInput(decimal amount=5)=>new(){ProgrammeId=Inner.ProgrammeId,Amount=amount,Currency="USD",IdempotencyKey=Guid.NewGuid().ToString("N")};
    public async Task<DonationResponse> Donate(HttpClient c,decimal amount){var r=await c.PostAsJsonAsync("/api/donations",DonationInput(amount));r.EnsureSuccessStatusCode();return(await r.Content.ReadFromJsonAsync<DonationResponse>())!;}
    public FundEntryRequest Expense()=>new(){ProgrammeId=Inner.ProgrammeId,Kind="Expense",Amount=5,Currency="USD",Title="Local test expense",Description="Supplies reported by the organization",Outcome="Supplies distributed",ReportedBy="Local test organization",OccurredAtUtc=DateTime.UtcNow.AddHours(-2)};
    public async Task DispatchEmail(CancellationToken ct)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        Assert.True(await scope.ServiceProvider.GetRequiredService<InterviewNotifications>().DispatchOne(ct));
    }
    public ByteArrayContent Pdf(string? content=null){var b=new ByteArrayContent(Encoding.ASCII.GetBytes(content??"%PDF-1.4\n1 0 obj<</Type/Catalog>>endobj\n%%EOF"));b.Headers.ContentType=new("application/pdf");return b;}
    public MultipartFormDataContent ApplicationForm(string? content=null){var f=new MultipartFormDataContent();f.Add(new StringContent("Local candidate"),"fullName");f.Add(new StringContent("candidate@example.invalid"),"email");f.Add(new StringContent("0900000000"),"phone");f.Add(new StringContent("Help with community logistics"),"motivation");f.Add(Pdf(content),"cv","cv.pdf");return f;}
    public async Task<OpportunityResponse> Opportunity(HttpClient admin){var r=await admin.PostAsJsonAsync("/api/admin/volunteers/opportunities",new OpportunityRequest{Title="Community coordinator",Description="Coordinate local activities",Requirements="Communication skills",Location="Remote",TimeCommitment="Two hours weekly",Status="Published",ProgrammeId=Inner.ProgrammeId,DeadlineUtc=DateTime.UtcNow.AddDays(10)});r.EnsureSuccessStatusCode();return(await r.Content.ReadFromJsonAsync<OpportunityResponse>())!;}
    public async Task<ApplicationResponse> Apply(HttpClient c,int id){using var f=ApplicationForm();var r=await c.PostAsync($"/api/volunteer-opportunities/{id}/applications",f);r.EnsureSuccessStatusCode();return(await r.Content.ReadFromJsonAsync<ApplicationResponse>())!;}
    public InterviewRequest Interview(ApplicationResponse a,int days=1)=>new(){StartsAt=new DateTimeOffset(DateTime.UtcNow.AddDays(days),TimeSpan.Zero).ToOffset(TimeSpan.FromHours(7)),Mode="Online",Location="https://meet.example.invalid/room",Contact="coordinator@example.invalid",Instructions="Prepare your CV",ApplicationRowVersion=a.RowVersion,RowVersion=a.Interview?.RowVersion};
    public async ValueTask DisposeAsync(){await Factory.DisposeAsync();await using(var db=Inner.Context()){
        await db.EditorialPosts.Where(x=>x.ProgrammeId==Inner.ProgrammeId).ExecuteDeleteAsync();
        var ids=db.VolunteerApplications.Where(x=>x.Opportunity.ProgrammeId==Inner.ProgrammeId).Select(x=>x.Id);await db.InterviewSchedules.Where(x=>ids.Contains(x.ApplicationId)).ExecuteDeleteAsync();await db.VolunteerApplications.Where(x=>x.Opportunity.ProgrammeId==Inner.ProgrammeId).ExecuteDeleteAsync();await db.VolunteerOpportunities.Where(x=>x.ProgrammeId==Inner.ProgrammeId).ExecuteDeleteAsync();
        await db.FundEntries.Where(x=>x.ProgrammeId==Inner.ProgrammeId).ExecuteDeleteAsync();await db.CampaignPartners.Where(x=>x.ProgrammeId==Inner.ProgrammeId).ExecuteDeleteAsync();await db.Partners.Where(x=>x.Name.StartsWith(Tag)).ExecuteDeleteAsync();
        await db.Programmes.Where(x=>x.Id==Inner.ProgrammeId).ExecuteUpdateAsync(u=>u.SetProperty(x=>x.PaymentRecipientId,(int?)null));await db.PaymentRecipients.Where(x=>x.Id==GiveAidRecipient).ExecuteDeleteAsync();await db.ContentPages.Where(x=>x.Id==supportPage).ExecuteDeleteAsync();
        var guestIds=db.Donations.Where(x=>x.IsGiveAidSupport&&x.RecipientConfigurationKey==Tag+"G").Select(x=>x.Id);await db.PaymentTransactions.Where(x=>guestIds.Contains(x.DonationId)).ExecuteDeleteAsync();await db.Donations.Where(x=>guestIds.Contains(x.Id)).ExecuteDeleteAsync();
    }await Inner.DisposeAsync();}
}
