using System.Net;
using System.Net.Http.Json;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class SupportInboxTests
{
    [SqlServerFact]
    public async Task Inbox_SearchesMemberNamesOrdersActivityAndProjectsLatestReplyWithoutLeakingOtherOwners()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = await ApiScenario.Open();
        var owner = await app.Register(); var other = await app.Register();
        await app.AsAdmin();
        var tag = Guid.NewGuid().ToString("N");
        var start = new DateTime(2026, 11, 1, 1, 0, 0, DateTimeKind.Utc);
        var memberName = "Thành viên " + tag;
        var preview = new string('x', 200);
        await using var db = app.Context();
        (await db.Users.SingleAsync(x => x.Id == owner.User.Id, ct)).FullName = memberName;
        var adminId = (await app.Client.GetFromJsonAsync<UserResponse>("/api/auth/me", ct))!.Id;
        var active = new SupportQuery { UserId = owner.User.Id, Subject = "Hỗ trợ " + tag, Content = "Yêu cầu ban đầu", CreatedAtUtc = start, UpdatedAtUtc = start.AddDays(2) };
        var recent = new SupportQuery { UserId = other.User.Id, Subject = "Hỗ trợ " + tag, Content = "Nội dung riêng", CreatedAtUtc = start.AddDays(1) };
        db.SupportQueries.AddRange(active, recent); await db.SaveChangesAsync(ct);
        db.QueryReplies.AddRange(
            new QueryReply { QueryId = active.Id, SenderUserId = owner.User.Id, Content = "Tin trước", CreatedAtUtc = start.AddDays(2) },
            new QueryReply { QueryId = active.Id, SenderUserId = adminId, Content = preview, CreatedAtUtc = start.AddDays(2) });
        await db.SaveChangesAsync(ct);
        var inbox = (await app.Client.GetFromJsonAsync<PagedResponse<QueryResponse>>($"/api/admin/queries?search={tag}", ct))!;
        Assert.Equal(new[] { active.Id, recent.Id }, inbox.Items.Select(x => x.Id));
        var first = inbox.Items[0];
        Assert.Equal(preview[..160], first.LastReplyPreview); Assert.True(first.LastReplyIsAdmin);
        Assert.Equal(start.AddDays(2), first.LastReplyAtUtc);
        Assert.Null(inbox.Items[1].LastReplyPreview); Assert.Null(inbox.Items[1].LastReplyIsAdmin);
        var byName = (await app.Client.GetFromJsonAsync<PagedResponse<QueryResponse>>($"/api/admin/queries?search={Uri.EscapeDataString(memberName)}", ct))!;
        Assert.Equal(active.Id, Assert.Single(byName.Items).Id);
        app.Authorize(other);
        Assert.Equal(HttpStatusCode.Forbidden, (await app.Client.GetAsync("/api/admin/queries", ct)).StatusCode);
        var ownInbox = (await app.Client.GetFromJsonAsync<PagedResponse<QueryResponse>>($"/api/queries?search={tag}", ct))!;
        Assert.Equal(recent.Id, Assert.Single(ownInbox.Items).Id); Assert.Null(ownInbox.Items[0].LastReplyPreview);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/queries/{active.Id}/replies", ct)).StatusCode);
    }
}
