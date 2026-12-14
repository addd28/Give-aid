using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class RegistrationManagementTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<Programme> Campaign(ApiScenario app)
    {
        await using var db = app.Context();
        var row = new Programme
        {
            Title = "Registration management " + Guid.NewGuid().ToString("N"), Slug = Guid.NewGuid().ToString("N"),
            Description = "Test campaign", NgoId = await db.Ngos.Where(x => x.IsActive).Select(x => x.Id).FirstAsync(Ct),
            CauseId = await db.Causes.Where(x => x.IsActive).Select(x => x.Id).FirstAsync(Ct),
            StartsAtUtc = DateTime.UtcNow.AddDays(1), EndsAtUtc = DateTime.UtcNow.AddDays(2), Status = ProgrammeStatus.Upcoming
        };
        db.Programmes.Add(row); await db.SaveChangesAsync(Ct); return row;
    }

    [SqlServerFact]
    public async Task AdminCounts_AllStatusesAcrossPagesWithinCampaignAndSearch_AndReadsCurrentContact()
    {
        await using var app = await ApiScenario.Open();
        var campaign = await Campaign(app); var otherCampaign = await Campaign(app);
        var owners = new List<AuthResponse>();
        for (var i = 0; i < 5; i++) owners.Add(await app.Register());
        await app.AsAdmin();
        var admin = (await app.Client.GetFromJsonAsync<UserResponse>("/api/auth/me", Ct))!;
        await using var db = app.Context();
        var statuses = new[] { RegistrationStatus.Pending, RegistrationStatus.Pending, RegistrationStatus.Approved,
            RegistrationStatus.Rejected, RegistrationStatus.Cancelled };
        for (var i = 0; i < owners.Count; i++)
            db.ProgrammeRegistrations.Add(new ProgrammeRegistration { ProgrammeId = campaign.Id, UserId = owners[i].User.Id,
                Status = statuses[i], RegisteredAtUtc = DateTime.UtcNow.AddMinutes(i),
                ReviewedByUserId = statuses[i] is RegistrationStatus.Approved or RegistrationStatus.Rejected ? admin.Id : null,
                ReviewedAtUtc = statuses[i] is RegistrationStatus.Approved or RegistrationStatus.Rejected ? DateTime.UtcNow.AddMinutes(i + 1) : null });
        db.ProgrammeRegistrations.Add(new ProgrammeRegistration { ProgrammeId = otherCampaign.Id, UserId = owners[0].User.Id,
            Status = RegistrationStatus.Pending, RegisteredAtUtc = DateTime.UtcNow });
        var member = await db.Users.SingleAsync(x => x.Id == owners[2].User.Id, Ct);
        member.Phone = "+84 900 123 456"; await db.SaveChangesAsync(Ct);

        var path = $"/api/admin/registrations?programmeId={campaign.Id}";
        var page = (await app.Client.GetFromJsonAsync<AdminRegistrationPageResponse>(path + "&status=Approved&pageSize=1", Ct))!;
        Assert.Equal(new RegistrationSummary(5, 2, 1, 1, 1), page.Summary);
        Assert.Equal(1, page.TotalCount); var approved = Assert.Single(page.Items);
        Assert.Equal(owners[2].User.Email, approved.UserEmail); Assert.Equal(member.Phone, approved.UserPhone);
        var second = (await app.Client.GetFromJsonAsync<AdminRegistrationPageResponse>(path + "&page=2&pageSize=1", Ct))!;
        Assert.Equal(5, second.TotalCount); Assert.Equal(page.Summary, second.Summary); Assert.Single(second.Items);
        Assert.All(second.Items, x => Assert.Equal(campaign.Id, x.ProgrammeId));
        var email = Uri.EscapeDataString(owners[2].User.Email);
        var byEmail = (await app.Client.GetFromJsonAsync<AdminRegistrationPageResponse>(path + $"&search={email}", Ct))!;
        Assert.Equal(new RegistrationSummary(1, 0, 1, 0, 0), byEmail.Summary); Assert.Equal(approved.Id, Assert.Single(byEmail.Items).Id);
        var byPhone = (await app.Client.GetFromJsonAsync<AdminRegistrationPageResponse>(path + "&search=123%20456", Ct))!;
        Assert.Equal(approved.Id, Assert.Single(byPhone.Items).Id);

        var pending = (await app.Client.GetFromJsonAsync<AdminRegistrationPageResponse>(path + "&status=Pending", Ct))!.Items[0];
        using var review = await app.Client.PutAsJsonAsync($"/api/admin/registrations/{pending.Id}",
            new { status = "Approved", pending.RowVersion }, Ct);
        Assert.Equal(HttpStatusCode.OK, review.StatusCode);
        var afterReview = (await app.Client.GetFromJsonAsync<AdminRegistrationPageResponse>(path, Ct))!;
        Assert.Equal(new RegistrationSummary(5, 1, 2, 1, 1), afterReview.Summary);

        member.Phone = null; await db.SaveChangesAsync(Ct);
        var refreshed = (await app.Client.GetFromJsonAsync<RegistrationResponse>($"/api/admin/registrations/{approved.Id}", Ct))!;
        Assert.Null(refreshed.UserPhone);
        var empty = (await app.Client.GetFromJsonAsync<AdminRegistrationPageResponse>(path + "&search=not-a-real-person-xyz", Ct))!;
        Assert.Empty(empty.Items); Assert.Equal(new RegistrationSummary(0, 0, 0, 0, 0), empty.Summary);
    }

    [SqlServerFact]
    public async Task ContactAndCounts_RemainAdminOnly_MemberCannotReadOtherRegistration()
    {
        await using var app = await ApiScenario.Open(); var campaign = await Campaign(app);
        var owner = await app.Register(); var other = await app.Register();
        await using var db = app.Context();
        (await db.Users.SingleAsync(x => x.Id == owner.User.Id, Ct)).Phone = "0900123456";
        var row = new ProgrammeRegistration { ProgrammeId = campaign.Id, UserId = owner.User.Id, RegisteredAtUtc = DateTime.UtcNow };
        db.ProgrammeRegistrations.Add(row); await db.SaveChangesAsync(Ct);
        using var guest = app.Factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/admin/registrations", Ct)).StatusCode);
        app.Authorize(owner);
        Assert.Equal(HttpStatusCode.Forbidden, (await app.Client.GetAsync("/api/admin/registrations", Ct)).StatusCode);
        using var own = JsonDocument.Parse(await app.Client.GetStringAsync($"/api/registrations/{row.Id}", Ct));
        Assert.False(own.RootElement.TryGetProperty("userPhone", out _));
        Assert.DoesNotContain("0900123456", own.RootElement.GetRawText());
        var list = (await app.Client.GetFromJsonAsync<PagedResponse<RegistrationResponse>>("/api/registrations", Ct))!;
        Assert.Equal(row.Id, Assert.Single(list.Items).Id); Assert.Null(list.Items[0].UserPhone);
        app.Authorize(other);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/registrations/{row.Id}", Ct)).StatusCode);
        Assert.Empty((await app.Client.GetFromJsonAsync<PagedResponse<RegistrationResponse>>("/api/registrations", Ct))!.Items);
    }
}
