using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.RegularExpressions;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class InvitationCompletionTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [SqlServerFact]
    public async Task ValidationAuthenticationAndOwnerPagingUseExistingInvitationRows()
    {
        await using var app = await CommunityScenario.Open();
        using var guest = app.Factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.PostAsJsonAsync("/api/invitations", new { recipientEmail = "friend@example.invalid" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/invitations/settings", Ct)).StatusCode);
        var auth = await app.Register(); using var owner = app.Client(auth);
        using var other = app.Client(await app.Register());
        foreach (var email in new[] { "invalid", "a@example.invalid,b@example.invalid", "a@example.invalid\r\nBcc: b@example.invalid" })
            Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync("/api/invitations", new { recipientEmail = email }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync("/api/invitations", new { recipientEmail = "a@example.invalid", message = new string('a', 1001) }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync("/api/invitations", new { recipientEmail = auth.User.Email }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync("/api/invitations", new { recipientEmail = "a@example.invalid", senderUserId = 999 }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync("/api/invitations", new { recipientEmail = "a@example.invalid", url = "https://untrusted.invalid" }, Ct)).StatusCode);
        await using (var db = app.Context()) { var p = await db.Programmes.SingleAsync(x => x.Id == app.ProgrammeId, Ct); p.Status = ProgrammeStatus.Draft; await db.SaveChangesAsync(Ct); }
        Assert.Equal(HttpStatusCode.NotFound, (await owner.PostAsJsonAsync("/api/invitations", new { recipientEmail = "a@example.invalid", programmeId = app.ProgrammeId }, Ct)).StatusCode);
        await using (var db = app.Context()) { var p = await db.Programmes.SingleAsync(x => x.Id == app.ProgrammeId, Ct); p.Status = ProgrammeStatus.Ongoing; await db.SaveChangesAsync(Ct); }
        var first = await app.Invite(owner);
        Assert.Equal(auth.User.Id, first.SenderUserId); Assert.Equal(auth.User.FullName, first.SenderName);
        Assert.Equal(HttpStatusCode.Created, (await owner.PostAsJsonAsync("/api/invitations", new { recipientEmail = "another@example.invalid" }, Ct)).StatusCode);
        var page = (await owner.GetFromJsonAsync<PagedResponse<InvitationResponse>>("/api/invitations?page=2&pageSize=1", Ct))!;
        Assert.Equal(2, page.TotalCount); Assert.Equal(first.Id, Assert.Single(page.Items).Id);
        Assert.Empty((await other.GetFromJsonAsync<PagedResponse<InvitationResponse>>("/api/invitations", Ct))!.Items);
        var settings = (await owner.GetFromJsonAsync<InvitationSettingsResponse>("/api/invitations/settings", Ct))!;
        Assert.False(settings.DeliveryAvailable); Assert.Contains("has not been emailed", settings.DeliveryNotice);
    }

    [SqlServerFact]
    public async Task ConfiguredQuotaAndCooldownSurviveNewRequestScopesAndExpire()
    {
        await using var app = await CommunityScenario.Open(settings: new() { ["Invitations:MaxPerHour"] = "2", ["Invitations:ResendCooldownMinutes"] = "2" });
        using var owner = app.Client(await app.Register());
        var settings = (await owner.GetFromJsonAsync<InvitationSettingsResponse>("/api/invitations/settings", Ct))!;
        Assert.Equal(2, settings.MaxPerHour); Assert.Equal(2, settings.ResendCooldownMinutes);
        await app.Invite(owner);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync("/api/invitations", new { recipientEmail = "FRIEND@example.invalid", programmeId = app.ProgrammeId }, Ct)).StatusCode);
        app.Clock.Advance(TimeSpan.FromMinutes(2).Add(TimeSpan.FromSeconds(1)));
        await app.Invite(owner);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await owner.PostAsJsonAsync("/api/invitations", new { recipientEmail = "another@example.invalid" }, Ct)).StatusCode);
        app.Clock.Advance(TimeSpan.FromHours(1).Add(TimeSpan.FromSeconds(1)));
        Assert.Equal(HttpStatusCode.Created, (await owner.PostAsJsonAsync("/api/invitations", new { recipientEmail = "another@example.invalid" }, Ct)).StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("den-truong")]
    public async Task LocalCaptureContainsPlatformFromAndEscapedHtmlAlongsideReadablePlainText(string? slug)
    {
        await using var capture = new LocalSmtpCapture();
        var mailer = new SmtpInvitationMailer(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> {
            ["Email:Enabled"] = "true", ["Email:Host"] = "127.0.0.1", ["Email:Port"] = capture.Port.ToString(),
            ["Email:FromAddress"] = "platform@example.invalid", ["Email:PublicBaseUrl"] = "http://127.0.0.1:5173"
        }).Build());
        const string sender = "Bạn <script>alert(1)</script>";
        const string message = "Xin chào & cùng giúp đỡ\n<img src=x onerror=alert(1)>";
        var send = mailer.Send(new("friend@example.invalid", sender, slug is null ? null : "Chương trình <b>mẫu</b>", slug, message), Ct);
        try { await capture.Received.Task.WaitAsync(TimeSpan.FromSeconds(10), Ct); }
        finally { capture.Accept.TrySetResult(); }
        await send;
        Assert.Contains("multipart/alternative", capture.Message); Assert.Contains("text/plain", capture.Message); Assert.Contains("text/html", capture.Message);
        Assert.Contains("platform@example.invalid", capture.Message);
        var alternatives = Regex.Matches(capture.Message, @"Content-Transfer-Encoding: base64\r?\n\r?\n(?<encoded>[A-Za-z0-9+/=\r\n]+)")
            .Select(x => Encoding.UTF8.GetString(Convert.FromBase64String(x.Groups["encoded"].Value))).ToArray();
        Assert.Equal(2, alternatives.Length);
        var plain = Assert.Single(alternatives, x => !x.StartsWith("<!doctype"));
        var html = Assert.Single(alternatives, x => x.StartsWith("<!doctype"));
        Assert.Contains(sender, plain); Assert.Contains(message, plain.Replace("\r\n", "\n"));
        Assert.Contains("&lt;script&gt;", html); Assert.Contains("&lt;img", html); Assert.DoesNotContain("<script>", html); Assert.DoesNotContain("<img", html);
        var target = "http://127.0.0.1:5173" + (slug is null ? "/" : "/programmes/den-truong");
        Assert.Contains($"href=\"{target}\"", html); Assert.Contains(target, plain);
        var artifact = Path.Combine(AppContext.BaseDirectory, $"invitation-multipart-{slug ?? "general"}.eml");
        await File.WriteAllTextAsync(artifact, capture.Message, Ct);
    }

    [SqlServerFact]
    public async Task HostedWorkerDeliversQueuedInvitationThroughLocalSmtpAndPersistsAcceptance()
    {
        await using var capture = new LocalSmtpCapture();
        var settings = new Dictionary<string, string?> {
            ["Email:Enabled"] = "true", ["Email:Host"] = "127.0.0.1", ["Email:Port"] = capture.Port.ToString(),
            ["Email:PublicBaseUrl"] = "http://127.0.0.1:5173"
        };
        var smtp = new SmtpInvitationMailer(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
        await using var app = await CommunityScenario.Open(smtp, settings);
        using var owner = app.Client(await app.Register());
        var pending = await app.Invite(owner); Assert.Equal("Pending", pending.SendStatus);
        try
        {
            await capture.Received.Task.WaitAsync(TimeSpan.FromSeconds(12), Ct);
            var sending = (await owner.GetFromJsonAsync<InvitationResponse>($"/api/invitations/{pending.Id}", Ct))!;
            Assert.Equal("Sending", sending.SendStatus); Assert.Null(sending.SentAtUtc);
        }
        finally { capture.Accept.TrySetResult(); }
        InvitationResponse? final = null;
        for (var i = 0; i < 40; i++)
        {
            final = await owner.GetFromJsonAsync<InvitationResponse>($"/api/invitations/{pending.Id}", Ct);
            if (final!.SendStatus == "Sent") break;
            await Task.Delay(100, Ct);
        }
        Assert.Equal("Sent", final!.SendStatus); Assert.NotNull(final.SentAtUtc); Assert.Equal(1, final.AttemptCount);
        await using var db = app.Context();
        Assert.Equal(InvitationSendStatus.Sent, (await db.Invitations.AsNoTracking().SingleAsync(x => x.Id == pending.Id, Ct)).SendStatus);
    }

    [Theory]
    [InlineData(false, true, "https://giveaid.example.invalid", false)]
    [InlineData(true, false, "https://giveaid.example.invalid", false)]
    [InlineData(true, true, "http://giveaid.example.invalid", false)]
    [InlineData(true, true, "https://user:secret@giveaid.example.invalid", false)]
    [InlineData(true, true, "https://giveaid.example.invalid/redirect?url=x", false)]
    [InlineData(true, true, "https://giveaid.example.invalid", true)]
    public void ExternalSmtpNeedsExplicitOptInTlsAndPublicOrigin(bool optIn, bool ssl, string website, bool valid)
    {
        var options = new LocalEmailOptions { Enabled = true, Host = "smtp.example.invalid", Port = 587, AllowExternalDelivery = optIn, UseSsl = ssl, PublicBaseUrl = website };
        Assert.Equal(valid, options.InvitationConfigurationIssue() is null); // Configuration only; never contacts an external server.
    }
}
