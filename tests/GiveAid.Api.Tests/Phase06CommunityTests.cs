using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class Phase06CommunityTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    internal static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGNQaHD4DwADhAHgG0PjMwAAAABJRU5ErkJggg==");
    private static readonly byte[] Jpeg = Convert.FromBase64String("/9j/4AAQSkZJRgABAQEAYABgAAD/2wBDAAMCAgMCAgMDAwMEAwMEBQgFBQQEBQoHBwYIDAoMDAsKCwsNDhIQDQ4RDgsLEBYQERMUFRUVDA8XGBYUGBIUFRT/2wBDAQMEBAUEBQkFBQkUDQsNFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBT/wAARCAABAAEDASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwDx+iiivlD8MP/Z");

    [SqlServerFact]
    public async Task CommunityEndpoints_RequireAuthenticationAndAdminRolesAtTheApiBoundary()
    {
        await using var app = await CommunityScenario.Open(); using var anonymous = app.Factory.CreateClient();
        using var user = app.Client(await app.Register());
        foreach (var section in new[] { "registrations", "queries", "invitations" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/" + section, Ct)).StatusCode);
        foreach (var section in new[] { "registrations", "queries", "invitations", "gallery" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/admin/" + section, Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/admin/" + section, Ct)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await user.PutAsJsonAsync("/api/admin/registrations/1", new { status = "Approved", rowVersion = "AAAAAAAAAAE=" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.PostAsJsonAsync("/api/admin/queries/1/replies", new { content = "x", rowVersion = "AAAAAAAAAAE=" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.PostAsJsonAsync("/api/admin/invitations/1/retry", new {}, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.GetAsync("/api/queries?pageSize=51", Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task Registration_DoubleClickOwnershipReviewCancelAndReapplyReuseOneRow()
    {
        await using var app = await CommunityScenario.Open(); var owner = await app.Register(); using var client = app.Client(owner);
        var input = new RegistrationRequest { ProgrammeId = app.ProgrammeId, Message = "Tôi muốn tham gia" };
        var responses = await Task.WhenAll(client.PostAsJsonAsync("/api/registrations", input, Ct), client.PostAsJsonAsync("/api/registrations", input, Ct));
        Assert.Contains(responses, x => x.StatusCode == HttpStatusCode.Created); Assert.Contains(responses, x => x.StatusCode == HttpStatusCode.OK);
        var row = (await responses[0].Content.ReadFromJsonAsync<RegistrationResponse>(Ct))!;
        Assert.Equal(row.Id, (await responses[1].Content.ReadFromJsonAsync<RegistrationResponse>(Ct))!.Id);
        foreach (var response in responses) response.Dispose();
        using var other = app.Client(await app.Register());
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/registrations/{row.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync($"/api/registrations/{row.Id}/cancel", new { row.RowVersion }, Ct)).StatusCode);
        Assert.Empty((await other.GetFromJsonAsync<PagedResponse<RegistrationResponse>>("/api/registrations", Ct))!.Items);
        using var admin = app.Client(await app.Admin());
        using var approved = await admin.PutAsJsonAsync($"/api/admin/registrations/{row.Id}", new { status = "Approved", row.RowVersion }, Ct);
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode); var reviewed = (await approved.Content.ReadFromJsonAsync<RegistrationResponse>(Ct))!;
        Assert.Equal("Approved", reviewed.Status); Assert.NotNull(reviewed.ReviewedAtUtc); Assert.NotNull(reviewed.ReviewerName);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync($"/api/admin/registrations/{row.Id}", new { status = "Rejected", row.RowVersion }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/registrations", input, Ct)).StatusCode);
        using var cancellation = await client.PostAsJsonAsync($"/api/registrations/{row.Id}/cancel", new { reviewed.RowVersion }, Ct);
        var cancelled = (await cancellation.Content.ReadFromJsonAsync<RegistrationResponse>(Ct))!; Assert.Equal("Cancelled", cancelled.Status);
        using var replay = await client.PostAsJsonAsync("/api/registrations", new { programmeId = app.ProgrammeId, message = "Tham gia lại", cancelled.RowVersion }, Ct);
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode); var reopened = (await replay.Content.ReadFromJsonAsync<RegistrationResponse>(Ct))!;
        Assert.Equal(row.Id, reopened.Id); Assert.Equal("Pending", reopened.Status); Assert.Null(reopened.ReviewedAtUtc);
        await using var db = app.Context(); Assert.Equal(1, await db.ProgrammeRegistrations.CountAsync(x => x.ProgrammeId == app.ProgrammeId, Ct));
    }

    [SqlServerFact]
    public async Task Registration_ClosedHiddenOrCompletedProgrammesCannotReceiveInterest()
    {
        await using var app = await CommunityScenario.Open(); using var client = app.Client(await app.Register());
        foreach (var status in new[] { ProgrammeStatus.Draft, ProgrammeStatus.Completed, ProgrammeStatus.Cancelled, ProgrammeStatus.Ongoing })
        {
            await using var db = app.Context(); var programme = await db.Programmes.SingleAsync(x => x.Id == app.ProgrammeId, Ct);
            programme.Status = status; if (status == ProgrammeStatus.Cancelled) programme.AcceptsDonations = false;
            if (status == ProgrammeStatus.Ongoing) programme.EndsAtUtc = app.Clock.GetUtcNow().UtcDateTime.AddSeconds(-1);
            await db.SaveChangesAsync(Ct);
            Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/registrations", new { programmeId = app.ProgrammeId }, Ct)).StatusCode);
        }
        foreach (var hideNgo in new[] { true, false })
        {
            await using var db = app.Context(); var programme = await db.Programmes.SingleAsync(x => x.Id == app.ProgrammeId, Ct);
            programme.EndsAtUtc = app.Clock.GetUtcNow().UtcDateTime.AddDays(1);
            var ngo = await db.Ngos.SingleAsync(x => x.Id == programme.NgoId, Ct); ngo.IsActive = !hideNgo;
            var cause = await db.Causes.SingleAsync(x => x.Id == programme.CauseId, Ct); cause.IsActive = hideNgo;
            await db.SaveChangesAsync(Ct);
            Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/registrations", new { programmeId = app.ProgrammeId }, Ct)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/registrations", new { programmeId = app.ProgrammeId, status = "Approved" }, Ct)).StatusCode);
        await using var observer = app.Context(); Assert.False(await observer.ProgrammeRegistrations.AnyAsync(x => x.ProgrammeId == app.ProgrammeId, Ct));
    }

    [SqlServerFact]
    public async Task Queries_PreserveConversationEnforceOwnerAndProtectClosedOrStaleThreads()
    {
        await using var app = await CommunityScenario.Open(); using var owner = app.Client(await app.Register());
        using var created = await owner.PostAsJsonAsync("/api/queries", new { subject = "Cần hỗ trợ", content = "<script>Nội dung thuần</script>" }, Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode); var query = (await created.Content.ReadFromJsonAsync<QueryResponse>(Ct))!;
        using var other = app.Client(await app.Register());
        foreach (var path in new[] { $"/api/queries/{query.Id}", $"/api/queries/{query.Id}/replies" }) Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(path, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync($"/api/queries/{query.Id}/replies", new { content = "x", query.RowVersion }, Ct)).StatusCode);
        using var admin = app.Client(await app.Admin());
        using var replied = await admin.PostAsJsonAsync($"/api/admin/queries/{query.Id}/replies", new { content = "Đã tiếp nhận", query.RowVersion }, Ct);
        Assert.Equal(HttpStatusCode.OK, replied.StatusCode); var current = (await replied.Content.ReadFromJsonAsync<QueryResponse>(Ct))!;
        Assert.Equal(query.Content, current.Content); Assert.Equal("InProgress", current.Status);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync($"/api/queries/{query.Id}/replies", new { content = "Stale", query.RowVersion }, Ct)).StatusCode);
        using var closed = await admin.PutAsJsonAsync($"/api/admin/queries/{query.Id}/status", new { status = "Closed", current.RowVersion }, Ct);
        current = (await closed.Content.ReadFromJsonAsync<QueryResponse>(Ct))!;
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync($"/api/queries/{query.Id}/replies", new { content = "Không thêm", current.RowVersion }, Ct)).StatusCode);
        var history = (await owner.GetFromJsonAsync<PagedResponse<ReplyResponse>>($"/api/queries/{query.Id}/replies?pageSize=1", Ct))!;
        Assert.Equal(1, history.TotalCount); Assert.True(Assert.Single(history.Items).IsAdmin);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync("/api/queries", new { subject = "", content = "", userId = 999 }, Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task Replies_TwoWritersWithOneVersionCommitOnlyOneReplyEvenAtTheSameClockTime()
    {
        await using var app = await CommunityScenario.Open(); using var owner = app.Client(await app.Register());
        using var created = await owner.PostAsJsonAsync("/api/queries", new { subject = "Hỗ trợ", content = "Nội dung" }, Ct);
        var query = (await created.Content.ReadFromJsonAsync<QueryResponse>(Ct))!;
        // First user reply sets UpdatedAtUtc; the next two use the same frozen clock.
        using var first = await owner.PostAsJsonAsync($"/api/queries/{query.Id}/replies", new { content = "Đầu tiên", query.RowVersion }, Ct);
        query = (await first.Content.ReadFromJsonAsync<QueryResponse>(Ct))!;
        var replies = await Task.WhenAll(owner.PostAsJsonAsync($"/api/queries/{query.Id}/replies", new { content = "Một", query.RowVersion }, Ct),
            owner.PostAsJsonAsync($"/api/queries/{query.Id}/replies", new { content = "Hai", query.RowVersion }, Ct));
        Assert.Single(replies, x => x.StatusCode == HttpStatusCode.OK); Assert.Single(replies, x => x.StatusCode == HttpStatusCode.Conflict);
        foreach (var response in replies) response.Dispose();
        Assert.Equal(2, (await owner.GetFromJsonAsync<PagedResponse<ReplyResponse>>($"/api/queries/{query.Id}/replies", Ct))!.TotalCount);
    }

    [SqlServerFact]
    public async Task Invitations_DurableQuotaDuplicateProtectionAndOwnership()
    {
        await using var app = await CommunityScenario.Open(); using var owner = app.Client(await app.Register());
        var input = new { recipientEmail = "friend@example.invalid", programmeId = app.ProgrammeId, message = "Mời bạn" };
        var responses = await Task.WhenAll(owner.PostAsJsonAsync("/api/invitations", input, Ct), owner.PostAsJsonAsync("/api/invitations", input, Ct));
        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.Created); Assert.Single(responses, x => x.StatusCode == HttpStatusCode.Conflict);
        var row = (await responses.Single(x => x.StatusCode == HttpStatusCode.Created).Content.ReadFromJsonAsync<InvitationResponse>(Ct))!;
        foreach (var response in responses) response.Dispose(); Assert.Equal("Pending", row.SendStatus); Assert.Null(row.SentAtUtc);
        using var other = app.Client(await app.Register());
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/invitations/{row.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync($"/api/invitations/{row.Id}/retry", new {}, Ct)).StatusCode);
        for (var index = 1; index < 5; index++) Assert.Equal(HttpStatusCode.Created, (await owner.PostAsJsonAsync("/api/invitations", new { recipientEmail = $"friend{index}@example.invalid" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await owner.PostAsJsonAsync("/api/invitations", new { recipientEmail = "six@example.invalid" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await other.PostAsJsonAsync("/api/invitations", new { recipientEmail = "bad\r\nBcc: x@example.invalid", sendStatus = "Sent" }, Ct)).StatusCode);
    }

    [SqlServerTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Invitations_LocalSmtpCaptureReservesOutsideTransactionAndMarksSentOnlyAfterAcceptance(bool accepted)
    {
        await using var capture = new LocalSmtpCapture(accepted);
        var smtp = new SmtpInvitationMailer(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["Email:Enabled"] = "true", ["Email:Host"] = "127.0.0.1", ["Email:Port"] = capture.Port.ToString(), ["Email:PublicBaseUrl"] = "http://localhost:5173" }).Build());
        await using var app = await CommunityScenario.Open(smtp); using var owner = app.Client(await app.Register());
        var invitation = await app.Invite(owner);
        var dispatch = app.Dispatch();
        try
        {
            await capture.Received.Task.WaitAsync(TimeSpan.FromSeconds(10), Ct);
            var sending = (await owner.GetFromJsonAsync<InvitationResponse>($"/api/invitations/{invitation.Id}", Ct))!;
            Assert.Equal("Sending", sending.SendStatus); Assert.Null(sending.SentAtUtc); Assert.Equal(1, sending.AttemptCount);
            Assert.False(await app.Dispatch()); // A second worker sees the committed lease, not another Pending item.
        }
        finally { capture.Accept.TrySetResult(); }
        Assert.True(await dispatch);
        var sent = (await owner.GetFromJsonAsync<InvitationResponse>($"/api/invitations/{invitation.Id}", Ct))!;
        Assert.Equal(accepted ? "Sent" : "Failed", sent.SendStatus); Assert.Equal(accepted, sent.SentAtUtc is not null); Assert.Equal(1, sent.AttemptCount);
        Assert.Contains("friend@example.invalid", capture.Message);
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "GiveAid.slnx"))) directory = directory.Parent;
        if (directory is not null)
        { var artifact = Path.Combine(directory.FullName, "artifacts", "phase06"); Directory.CreateDirectory(artifact); await File.WriteAllTextAsync(Path.Combine(artifact, accepted ? "smtp-capture-accepted.eml" : "smtp-capture-rejected.eml"), capture.Message, Ct); }
    }

    [SqlServerFact]
    public async Task Invitations_FailuresBackoffAndStopAfterThreeAttemptsWithoutLeakingProviderErrors()
    {
        var mailer = new TestInvitationMailer { Fail = true };
        await using var app = await CommunityScenario.Open(mailer); using var owner = app.Client(await app.Register()); var invitation = await app.Invite(owner);
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            Assert.True(await app.Dispatch());
            var row = (await owner.GetFromJsonAsync<InvitationResponse>($"/api/invitations/{invitation.Id}", Ct))!;
            Assert.Equal("Failed", row.SendStatus); Assert.Equal(attempt, row.AttemptCount); Assert.Null(row.SentAtUtc);
            Assert.DoesNotContain("provider-secret", row.LastError!); Assert.False(await app.Dispatch());
            if (attempt < 3) { Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync($"/api/invitations/{row.Id}/retry", new {}, Ct)).StatusCode); app.Clock.Advance(TimeSpan.FromMinutes(attempt == 1 ? 1 : 5)); }
            else { Assert.Null(row.NextAttemptAtUtc); Assert.False(row.CanRetry); }
        }
        Assert.Equal(3, mailer.Sends);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync($"/api/invitations/{invitation.Id}/retry", new {}, Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task Invitations_RecheckProgrammeVisibilityBeforeSendingAndKeepTheRealAttemptCount()
    {
        var mailer = new TestInvitationMailer(); await using var app = await CommunityScenario.Open(mailer);
        using var owner = app.Client(await app.Register()); var invitation = await app.Invite(owner);
        await using (var db = app.Context()) { var programme = await db.Programmes.SingleAsync(x => x.Id == app.ProgrammeId, Ct); programme.Status = ProgrammeStatus.Draft; await db.SaveChangesAsync(Ct); }
        Assert.True(await app.Dispatch()); Assert.Equal(0, mailer.Sends);
        var blocked = (await owner.GetFromJsonAsync<InvitationResponse>($"/api/invitations/{invitation.Id}", Ct))!;
        Assert.Equal("Failed", blocked.SendStatus); Assert.Equal(1, blocked.AttemptCount); Assert.Null(blocked.NextAttemptAtUtc); Assert.Null(blocked.SentAtUtc);
        await using (var db = app.Context()) { var programme = await db.Programmes.SingleAsync(x => x.Id == app.ProgrammeId, Ct); programme.Status = ProgrammeStatus.Ongoing; await db.SaveChangesAsync(Ct); }
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsJsonAsync($"/api/invitations/{invitation.Id}/retry", new {}, Ct)).StatusCode);
        Assert.True(await app.Dispatch()); Assert.Equal(1, mailer.Sends);
        var sent = (await owner.GetFromJsonAsync<InvitationResponse>($"/api/invitations/{invitation.Id}", Ct))!;
        Assert.Equal("Sent", sent.SendStatus); Assert.Equal(2, sent.AttemptCount);
    }

    [SqlServerFact]
    public async Task Invitations_RecoverLostLeaseWithoutAutomaticResendAndAllowExplicitBoundedRetry()
    {
        var mailer = new TestInvitationMailer(); await using var app = await CommunityScenario.Open(mailer);
        using var owner = app.Client(await app.Register()); var invitation = await app.Invite(owner);
        await using (var db = app.Context())
        { var row = await db.Invitations.SingleAsync(x => x.Id == invitation.Id, Ct); row.SendStatus = InvitationSendStatus.Sending; row.AttemptCount = 1; row.NextAttemptAtUtc = app.Clock.GetUtcNow().UtcDateTime.AddMinutes(-1); await db.SaveChangesAsync(Ct); }
        Assert.False(await app.Dispatch()); Assert.Equal(0, mailer.Sends);
        var uncertain = (await owner.GetFromJsonAsync<InvitationResponse>($"/api/invitations/{invitation.Id}", Ct))!;
        Assert.Equal("Failed", uncertain.SendStatus); Assert.True(uncertain.CanRetry); Assert.Null(uncertain.NextAttemptAtUtc);
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsJsonAsync($"/api/invitations/{invitation.Id}/retry", new {}, Ct)).StatusCode);
        Assert.True(await app.Dispatch()); var sent = (await owner.GetFromJsonAsync<InvitationResponse>($"/api/invitations/{invitation.Id}", Ct))!;
        Assert.Equal("Sent", sent.SendStatus); Assert.Equal(2, sent.AttemptCount); Assert.Equal(1, mailer.Sends);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync($"/api/invitations/{invitation.Id}/retry", new {}, Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task Gallery_UploadUsesManagedNamesValidatesOwnerAndRoundTripsPngAndJpegBytes()
    {
        await using var app = await CommunityScenario.Open(); using var admin = app.Client(await app.Admin());
        foreach (var format in new[] { (Bytes: Png, Mime: "image/png", Name: "../../unsafe.png"), (Bytes: Jpeg, Mime: "image/jpeg", Name: "photo.jpeg") })
        {
            using var form = Upload(format.Bytes, format.Mime, format.Name, app.ProgrammeId);
            using var reply = await admin.PostAsync("/api/admin/gallery", form, Ct); Assert.Equal(HttpStatusCode.Created, reply.StatusCode);
            var image = (await reply.Content.ReadFromJsonAsync<GalleryResponse>(Ct))!;
            Assert.Matches(@"^/api/media/[a-f0-9]{32}\.(png|jpg)$", image.ImageUrl);
            using var anonymous = app.Factory.CreateClient(); using var file = await anonymous.GetAsync(image.ImageUrl, Ct);
            Assert.Equal(HttpStatusCode.OK, file.StatusCode); Assert.Equal(format.Bytes, await file.Content.ReadAsByteArrayAsync(Ct));
            Assert.Equal("nosniff", Assert.Single(file.Headers.GetValues("X-Content-Type-Options")));
            Assert.True(file.Headers.CacheControl!.NoStore);
            Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/admin/gallery/{image.Id}", new { caption = "<script>Plain text</script>", displayOrder = 3 }, Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/gallery/{image.Id}", Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync(image.ImageUrl, Ct)).StatusCode);
        }
        Assert.Empty(Directory.GetFiles(app.StorageRoot));
    }

    [SqlServerFact]
    public async Task Gallery_RejectsAnonymousUserInvalidOwnerSpoofedTruncatedOrOversizedFiles()
    {
        await using var app = await CommunityScenario.Open(); using var admin = app.Client(await app.Admin());
        using var anonymous = app.Factory.CreateClient(); using var user = app.Client(await app.Register());
        foreach (var client in new[] { anonymous, user })
        { using var input = Upload(Png, "image/png", "a.png", app.ProgrammeId); Assert.Equal(client == anonymous ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden, (await client.PostAsync("/api/admin/gallery", input, Ct)).StatusCode); }
        var updateId = await app.CreateUpdate();
        foreach (var owner in new[] { (Programme: (int?)null, Update: (int?)null), (Programme: (int?)app.ProgrammeId, Update: (int?)updateId) })
        { using var input = Upload(Png, "image/png", "a.png", owner.Programme, owner.Update); Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/admin/gallery", input, Ct)).StatusCode); }
        foreach (var invalid in new[] { Encoding.UTF8.GetBytes("<svg onload='alert(1)'/>"), Png[..20], Png.Concat(new byte[] { 1 }).ToArray(), new byte[ImageUpload.MaxBytes + 1] })
        { using var input = Upload(invalid, "image/png", "a.png", app.ProgrammeId); Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/admin/gallery", input, Ct)).StatusCode); }
        using (var mismatch = Upload(Png, "image/jpeg", "a.jpg", app.ProgrammeId)) Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/admin/gallery", mismatch, Ct)).StatusCode);
        using (var missingComponents = Upload(new byte[] { 255,216,255,192,0,8,8,0,1,0,1,1,255,218,0,2,1,1,255,217 }, "image/jpeg", "a.jpg", app.ProgrammeId))
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/admin/gallery", missingComponents, Ct)).StatusCode);
        Assert.False(Directory.Exists(app.StorageRoot));
    }

    [SqlServerFact]
    public async Task Gallery_DraftFutureHiddenParentAndUnpublishProtectBothListingAndDirectBytes()
    {
        await using var app = await CommunityScenario.Open(); using var admin = app.Client(await app.Admin()); using var anonymous = app.Factory.CreateClient();
        var update = await app.CreateUpdate(); using var input = Upload(Png, "image/png", "draft.png", null, update);
        using var reply = await admin.PostAsync("/api/admin/gallery", input, Ct); var image = (await reply.Content.ReadFromJsonAsync<GalleryResponse>(Ct))!;
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(image.ImageUrl, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync(image.ImageUrl, Ct)).StatusCode);
        Assert.Empty((await anonymous.GetFromJsonAsync<PagedResponse<GalleryResponse>>($"/api/gallery?programmeId={app.ProgrammeId}", Ct))!.Items);
        foreach (var future in new[] { true, false })
        {
            await using var db = app.Context(); var row = await db.ProgrammeUpdates.SingleAsync(x => x.Id == update, Ct);
            row.IsPublished = true; row.PublishedAtUtc = app.Clock.GetUtcNow().UtcDateTime.AddMinutes(future ? 1 : -1); await db.SaveChangesAsync(Ct);
            Assert.Equal(future ? HttpStatusCode.NotFound : HttpStatusCode.OK, (await anonymous.GetAsync(image.ImageUrl, Ct)).StatusCode);
        }
        Assert.Single((await anonymous.GetFromJsonAsync<PagedResponse<GalleryResponse>>($"/api/gallery?programmeId={app.ProgrammeId}", Ct))!.Items);
        await using (var db = app.Context()) { var row = await db.ProgrammeUpdates.SingleAsync(x => x.Id == update, Ct); row.IsPublished = false; await db.SaveChangesAsync(Ct); }
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync(image.ImageUrl, Ct)).StatusCode);
        Assert.Empty((await anonymous.GetFromJsonAsync<PagedResponse<GalleryResponse>>($"/api/gallery?programmeId={app.ProgrammeId}", Ct))!.Items);
        await using (var db = app.Context()) { var row = await db.ProgrammeUpdates.SingleAsync(x => x.Id == update, Ct); row.IsPublished = true; await db.SaveChangesAsync(Ct); }
        await using (var db = app.Context()) { var ngo = await db.Ngos.SingleAsync(x => x.Id == db.Programmes.Where(p => p.Id == app.ProgrammeId).Select(p => p.NgoId).Single(), Ct); ngo.IsActive = false; await db.SaveChangesAsync(Ct); }
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync(image.ImageUrl, Ct)).StatusCode);
        Assert.Empty((await anonymous.GetFromJsonAsync<PagedResponse<GalleryResponse>>("/api/gallery", Ct))!.Items);
        Assert.Single((await admin.GetFromJsonAsync<PagedResponse<GalleryResponse>>($"/api/admin/gallery?programmeUpdateId={update}", Ct))!.Items);
    }

    [SqlServerFact]
    public async Task Gallery_FailedMetadataSaveRemovesOnlyItsNewFile()
    {
        await using var app = await CommunityScenario.Open();
        await using var reference = app.Context();
        await using var broken = new GiveAidDbContext(new DbContextOptionsBuilder<GiveAidDbContext>().UseSqlServer(reference.Database.GetConnectionString()).AddInterceptors(new RejectGallerySave()).Options);
        using var bytes = new MemoryStream(Png); var file = new FormFile(bytes, 0, Png.Length, "file", "sample.png") { Headers = new HeaderDictionary(), ContentType = "image/png" };
        var service = new GalleryService(broken, app.Factory.Services.GetRequiredService<IWebHostEnvironment>(), app.Factory.Services.GetRequiredService<IConfiguration>(), app.Clock, NullLogger<GalleryService>.Instance);
        await Assert.ThrowsAsync<DbUpdateException>(() => service.Upload(new GalleryUploadRequest { ProgrammeId = app.ProgrammeId, File = file }, Ct));
        Assert.Empty(Directory.GetFiles(app.StorageRoot)); Assert.False(await reference.GalleryImages.AnyAsync(x => x.ProgrammeId == app.ProgrammeId, Ct));
    }

    [Theory]
    [InlineData(false, "127.0.0.1")]
    [InlineData(true, "smtp.example.invalid")]
    public async Task EmailAdapter_RejectsDisabledOrExternalDeliveryBeforeOpeningNetwork(bool enabled, string host)
    {
        var mailer = new SmtpInvitationMailer(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["Email:Enabled"] = enabled.ToString(), ["Email:Host"] = host }).Build());
        await Assert.ThrowsAsync<InvalidOperationException>(() => mailer.Send(new("friend@example.invalid", "Sender", null, null, "Test"), Ct));
    }

    internal static MultipartFormDataContent Upload(byte[] bytes, string type, string fileName, int? programme = null, int? update = null)
    {
        var content = new MultipartFormDataContent(); var file = new ByteArrayContent(bytes); file.Headers.ContentType = new(type);
        content.Add(file, "file", fileName);
        if (programme is {} id) content.Add(new StringContent(id.ToString()), "programmeId");
        if (update is {} updateId) content.Add(new StringContent(updateId.ToString()), "programmeUpdateId");
        content.Add(new StringContent("Ảnh kiểm thử"), "caption"); return content;
    }
}

internal sealed class TestInvitationMailer : IInvitationMailer
{
    public bool Fail; public int Sends;
    public Task Send(InvitationMail message, CancellationToken ct)
    { Interlocked.Increment(ref Sends); if (Fail) throw new IOException("provider-secret must never be stored"); return Task.CompletedTask; }
}
internal sealed class RejectGallerySave : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    { if (eventData.Context!.ChangeTracker.Entries<GalleryImage>().Any()) throw new DbUpdateException("Test storage compensation."); return base.SavingChangesAsync(eventData, result, cancellationToken); }
}
internal sealed class CommunityScenario : IAsyncDisposable
{
    private readonly FinancialScenario financial;
    private readonly List<int> userIds = [];
    public string StorageRoot { get; } = Path.Combine(Path.GetTempPath(), "GiveAid-Phase06", Guid.NewGuid().ToString("N"));
    public WebApplicationFactory<Program> Factory { get; }
    public int ProgrammeId => financial.ProgrammeId;
    public FinancialClock Clock => financial.Clock;
    private CommunityScenario(FinancialScenario financial, IInvitationMailer mailer, Dictionary<string, string?>? settings)
    {
        this.financial = financial;
        Factory = financial.Factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
            new Dictionary<string, string?> { ["Storage:RootPath"] = StorageRoot, ["Email:Enabled"] = "false" })).ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(settings ?? []))
            .ConfigureServices(services => { services.RemoveAll<IInvitationMailer>(); services.AddSingleton(mailer); }));
    }
    public static async Task<CommunityScenario> Open(IInvitationMailer? mailer = null, Dictionary<string, string?>? settings = null) => new(await FinancialScenario.Open(), mailer ?? new TestInvitationMailer(), settings);
    public GiveAidDbContext Context() => financial.Context();
    public async Task<AuthResponse> Register() { var user = await financial.Register(); userIds.Add(user.User.Id); return user; }
    public async Task<AuthResponse> Admin() => await financial.Promote(await Register());
    public HttpClient Client(AuthResponse auth) { var client = Factory.CreateClient(); client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken); return client; }
    public async Task<bool> Dispatch() { await using var scope = Factory.Services.CreateAsyncScope(); return await scope.ServiceProvider.GetRequiredService<InvitationService>().DispatchNext(TestContext.Current.CancellationToken); }
    public async Task<InvitationResponse> Invite(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/invitations", new { recipientEmail = "friend@example.invalid", programmeId = ProgrammeId, message = "Mời bạn đồng hành" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode); return (await response.Content.ReadFromJsonAsync<InvitationResponse>(TestContext.Current.CancellationToken))!;
    }
    public async Task<int> CreateUpdate()
    {
        var admin = await Admin(); await using var db = Context();
        var row = new ProgrammeUpdate { ProgrammeId = ProgrammeId, Title = "Bản nháp", Content = "Nội dung", CreatedByUserId = admin.User.Id };
        db.ProgrammeUpdates.Add(row); await db.SaveChangesAsync(TestContext.Current.CancellationToken); return row.Id;
    }
    public async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync();
        await using (var db = Context())
        {
            var updates = db.ProgrammeUpdates.Where(x => x.ProgrammeId == ProgrammeId).Select(x => x.Id);
            await db.GalleryImages.Where(x => x.ProgrammeId == ProgrammeId || x.ProgrammeUpdateId != null && updates.Contains(x.ProgrammeUpdateId.Value)).ExecuteDeleteAsync();
            await db.ProgrammeUpdates.Where(x => x.ProgrammeId == ProgrammeId).ExecuteDeleteAsync();
            await db.ProgrammeRegistrations.Where(x => x.ProgrammeId == ProgrammeId).ExecuteDeleteAsync();
            var queries = db.SupportQueries.Where(x => userIds.Contains(x.UserId)).Select(x => x.Id);
            await db.QueryReplies.Where(x => queries.Contains(x.QueryId)).ExecuteDeleteAsync();
            await db.SupportQueries.Where(x => userIds.Contains(x.UserId)).ExecuteDeleteAsync();
            await db.Invitations.Where(x => userIds.Contains(x.SenderUserId)).ExecuteDeleteAsync();
        }
        await financial.DisposeAsync();
        var tempRoot = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "GiveAid-Phase06")) + Path.DirectorySeparatorChar;
        if (!Path.GetFullPath(StorageRoot).StartsWith(tempRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Unsafe test storage path.");
        if (Directory.Exists(StorageRoot)) { foreach (var file in Directory.GetFiles(StorageRoot)) File.Delete(file); Directory.Delete(StorageRoot); }
    }
}
internal sealed class LocalSmtpCapture : IAsyncDisposable
{
    private readonly bool accepted;
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource stop = new(TimeSpan.FromSeconds(20));
    private readonly Task server;
    public TaskCompletionSource Received { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Accept { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public string Message { get; private set; } = "";
    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;
    public LocalSmtpCapture(bool accepted = true) { this.accepted = accepted; listener.Start(); server = Serve(); }
    private async Task Serve()
    {
        using var client = await listener.AcceptTcpClientAsync(stop.Token); using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, false, 4096, true);
        using var writer = new StreamWriter(stream, Encoding.ASCII, 4096, true) { NewLine = "\r\n", AutoFlush = true };
        await writer.WriteLineAsync("220 local test capture");
        while (await reader.ReadLineAsync(stop.Token) is {} line)
        {
            if (line.StartsWith("EHLO", StringComparison.Ordinal)) await writer.WriteLineAsync("250 local capture");
            else if (line.StartsWith("MAIL FROM:", StringComparison.Ordinal) || line.StartsWith("RCPT TO:", StringComparison.Ordinal)) await writer.WriteLineAsync("250 OK");
            else if (line == "DATA")
            {
                await writer.WriteLineAsync("354 Send message"); var data = new StringBuilder();
                while (await reader.ReadLineAsync(stop.Token) is {} part && part != ".") data.AppendLine(part);
                Message = data.ToString(); Received.TrySetResult(); await Accept.Task.WaitAsync(stop.Token); await writer.WriteLineAsync(accepted ? "250 Accepted locally" : "550 Rejected by local capture");
            }
            else if (line == "QUIT") { await writer.WriteLineAsync("221 Bye"); return; }
            else await writer.WriteLineAsync("250 OK");
        }
    }
    public async ValueTask DisposeAsync()
    {
        Accept.TrySetResult(); await stop.CancelAsync(); listener.Stop();
        try { await server; } catch (Exception error) when (error is OperationCanceledException or IOException or SocketException) { }
        stop.Dispose();
    }
}
