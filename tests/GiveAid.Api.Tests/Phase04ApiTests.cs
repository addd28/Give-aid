using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Data;
using GiveAid.Api.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class Phase04ApiTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static ProgrammeRequest Input(int ngo, int cause, string status = "Upcoming", string? slug = null, string? version = null) => new()
    {
        NgoId = ngo, CauseId = cause, Title = "Chương trình kiểm thử", Slug = slug ?? $"test-{Guid.NewGuid():N}",
        Description = "Nội dung kiểm thử", StartsAtUtc = DateTime.UtcNow.AddDays(3), EndsAtUtc = DateTime.UtcNow.AddDays(4),
        Status = status, RowVersion = version, TargetAmount = 1000m
    };
    private static async Task<(int Ngo, int Cause)> Parents(ApiScenario app)
    {
        await using var db = app.Context();
        return (await db.Ngos.Where(x => x.IsActive).Select(x => x.Id).FirstAsync(Ct),
            await db.Causes.Where(x => x.IsActive).Select(x => x.Id).FirstAsync(Ct));
    }
    private static JsonObject Json(object value) => JsonSerializer.SerializeToNode(value,
        new JsonSerializerOptions(JsonSerializerDefaults.Web))!.AsObject();

    [SqlServerFact]
    public async Task ProgrammeSave_OwnTransactionCommitsAndReleasesConnection()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("GIVEAID_SQLSERVER_TEST_CONNECTION"));
        Assert.StartsWith("GiveAidDB_Tests_", connection.InitialCatalog, StringComparison.OrdinalIgnoreCase);
        var options = new DbContextOptionsBuilder<GiveAidDbContext>().UseSqlServer(connection.ConnectionString).Options;
        var slug = $"commit-test-{Guid.NewGuid():N}";
        await using var db = new GiveAidDbContext(options);
        try
        {
            var ngo = await db.Ngos.Where(x => x.IsActive).Select(x => x.Id).FirstAsync(Ct);
            var cause = await db.Causes.Where(x => x.IsActive).Select(x => x.Id).FirstAsync(Ct);
            var created = await new ProgrammeService(db, TimeProvider.System).Save(null, Input(ngo, cause, slug: slug), Ct);
            Assert.Null(db.Database.CurrentTransaction);
            await using var reader = new GiveAidDbContext(options);
            Assert.Equal(created.Id, (await reader.Programmes.AsNoTracking().SingleAsync(x => x.Slug == slug, Ct)).Id);
        }
        finally
        {
            // This one scenario verifies a real commit. Remove only its random, owned test row.
            await db.Programmes.Where(x => x.Slug == slug).ExecuteDeleteAsync(CancellationToken.None);
        }
    }

    [SqlServerFact]
    public async Task AllAdminWebsiteEndpoints_RequireAdminAtApiBoundary()
    {
        await using var app = await ApiScenario.Open();
        var paths = new[] { "programmes", "pages", "partners", "team", "settings", "programmes/1/updates" };
        foreach (var path in paths)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await app.Client.GetAsync($"/api/admin/{path}", Ct)).StatusCode);
            using var write = new HttpRequestMessage(path == "settings" ? HttpMethod.Put : HttpMethod.Post, $"/api/admin/{path}") { Content = JsonContent.Create(new {}) };
            Assert.Equal(HttpStatusCode.Unauthorized, (await app.Client.SendAsync(write, Ct)).StatusCode);
        }
        app.Authorize(await app.Register());
        foreach (var path in paths)
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await app.Client.GetAsync($"/api/admin/{path}", Ct)).StatusCode);
            using var write = new HttpRequestMessage(path == "settings" ? HttpMethod.Put : HttpMethod.Post, $"/api/admin/{path}") { Content = JsonContent.Create(new {}) };
            Assert.Equal(HttpStatusCode.Forbidden, (await app.Client.SendAsync(write, Ct)).StatusCode);
        }
    }

    [SqlServerFact]
    public async Task ProgrammeCrud_ValidatesDatesMoneyParentsFiltersAndStaleWrites()
    {
        await using var app = await ApiScenario.Open(); await app.AsAdmin(); var parent = await Parents(app);
        var draft = await app.Post<ProgrammeResponse>("/api/admin/programmes", Input(parent.Ngo, parent.Cause, "Draft"));
        var active = await app.Post<ProgrammeResponse>("/api/admin/programmes", Input(parent.Ngo, parent.Cause));
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/programmes/{draft.Slug}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await app.Client.GetAsync($"/api/admin/programmes/{draft.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await app.Client.PostAsJsonAsync("/api/admin/programmes", Input(parent.Ngo, parent.Cause, slug: active.Slug), Ct)).StatusCode);
        var list = (await app.Client.GetFromJsonAsync<PagedResponse<ProgrammeResponse>>($"/api/programmes?ngoId={parent.Ngo}&causeId={parent.Cause}&status=Upcoming&pageSize=1", Ct))!;
        Assert.Single(list.Items); Assert.All(list.Items, row => { Assert.Equal(parent.Ngo, row.NgoId); Assert.Equal("Upcoming", row.Status); });
        foreach (var invalid in new (string Field, JsonNode? Value)[] {
            ("endsAtUtc", JsonValue.Create(DateTime.UtcNow.AddDays(-1))), ("startsAtUtc", JsonValue.Create("2026-11-03T01:00:00")),
            ("targetAmount", JsonValue.Create(-1m)), ("targetAmount", JsonValue.Create(1.001m)), ("currency", JsonValue.Create("EUR")),
            ("ngoId", JsonValue.Create(2147483647)), ("status", JsonValue.Create("Unknown")), ("acceptsDonations", JsonValue.Create(true)),
            ("donationClosesAtUtc", JsonValue.Create(DateTime.UtcNow.AddDays(1))) })
        {
            var payload = Json(Input(parent.Ngo, parent.Cause)); payload[invalid.Field] = invalid.Value;
            Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.PostAsJsonAsync("/api/admin/programmes", payload, Ct)).StatusCode);
        }
        var validFunding = Json(Input(parent.Ngo, parent.Cause)); validFunding["acceptsDonations"] = true;
        validFunding["donationOpensAtUtc"] = JsonValue.Create(DateTime.UtcNow.AddDays(-1));
        validFunding["donationClosesAtUtc"] = JsonValue.Create(DateTime.UtcNow.AddDays(10)); validFunding["targetAmount"] = "1000.25";
        Assert.Equal(HttpStatusCode.Created, (await app.Client.PostAsJsonAsync("/api/admin/programmes", validFunding, Ct)).StatusCode);
        var tinyWindow = Json(Input(parent.Ngo, parent.Cause));
        var instant = new DateTime(2026, 11, 3, 0, 0, 0, DateTimeKind.Utc);
        tinyWindow["donationOpensAtUtc"] = JsonValue.Create(instant);
        tinyWindow["donationClosesAtUtc"] = JsonValue.Create(instant.AddTicks(1));
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.PostAsJsonAsync("/api/admin/programmes", tinyWindow, Ct)).StatusCode);
        var change = Json(Input(parent.Ngo, parent.Cause, slug: active.Slug, version: active.RowVersion)); change["title"] = "Đã sửa";
        Assert.Equal(HttpStatusCode.OK, (await app.Client.PutAsJsonAsync($"/api/admin/programmes/{active.Id}", change, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await app.Client.PutAsJsonAsync($"/api/admin/programmes/{active.Id}", change, Ct)).StatusCode);
        var current = (await app.Client.GetFromJsonAsync<ProgrammeResponse>($"/api/admin/programmes/{active.Id}", Ct))!;
        using var cancel = new HttpRequestMessage(HttpMethod.Delete, $"/api/admin/programmes/{active.Id}") { Content = JsonContent.Create(new VersionRequest { RowVersion = current.RowVersion }) };
        Assert.Equal(HttpStatusCode.NoContent, (await app.Client.SendAsync(cancel, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/programmes/{active.Slug}", Ct)).StatusCode);
        await using var db = app.Context(); Assert.True(await db.Programmes.AnyAsync(x => x.Id == active.Id, Ct));
    }

    [SqlServerFact]
    public async Task Funding_IsExactPaidOnlyDistinctAndNeverMovesExistingDonationDestination()
    {
        await using var app = await ApiScenario.Open(); await app.AsAdmin(); var parent = await Parents(app);
        var programme = await app.Post<ProgrammeResponse>("/api/admin/programmes", Input(parent.Ngo, parent.Cause));
        Assert.Equal(0m, programme.RaisedAmount); Assert.Equal(0, programme.DonorCount);
        var author = (await app.Client.GetFromJsonAsync<UserResponse>("/api/auth/me", Ct))!;
        await using var db = app.Context();
        foreach (var entry in new[] { (programme.Id as int?, 10.25m, DonationStatus.Paid), (programme.Id as int?, 20.50m, DonationStatus.Paid),
            (programme.Id as int?, 999m, DonationStatus.Pending), (null as int?, 500m, DonationStatus.Paid) })
            db.Donations.Add(new Donation { UserId = author.Id, DonorName = author.FullName, DonorEmail = author.Email, ProgrammeId = entry.Item1, GeneralCauseId = entry.Item1 is null ? parent.Cause : null,
                Currency = programme.Currency, Amount = entry.Item2, Status = entry.Item3, CreatedAtUtc = DateTime.UtcNow.AddMinutes(-1), PaidAtUtc = entry.Item3 == DonationStatus.Paid ? DateTime.UtcNow : null,
                IdempotencyKey = Guid.NewGuid().ToString("N"), RequestHash = new string('A', 64) });
        await db.SaveChangesAsync(Ct);
        var funded = (await app.Client.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{programme.Slug}", Ct))!;
        Assert.Equal(30.75m, funded.RaisedAmount); Assert.Equal(1, funded.DonorCount);
        var donor = await app.Register();
        db.Donations.Add(new Donation { UserId = donor.User.Id, DonorName = donor.User.FullName, DonorEmail = donor.User.Email, ProgrammeId = programme.Id, Currency = programme.Currency, Amount = 5m,
            Status = DonationStatus.Paid, CreatedAtUtc = DateTime.UtcNow.AddMinutes(-1), PaidAtUtc = DateTime.UtcNow,
            IdempotencyKey = Guid.NewGuid().ToString("N"), RequestHash = new string('C', 64) });
        await db.SaveChangesAsync(Ct);
        funded = (await app.Client.GetFromJsonAsync<ProgrammeResponse>($"/api/programmes/{programme.Slug}", Ct))!;
        Assert.Equal(35.75m, funded.RaisedAmount); Assert.Equal(2, funded.DonorCount);
        var otherNgo = await db.Ngos.Where(x => x.IsActive && x.Id != parent.Ngo).Select(x => x.Id).FirstAsync(Ct);
        var move = Json(Input(otherNgo, parent.Cause, slug: programme.Slug, version: programme.RowVersion));
        Assert.Equal(HttpStatusCode.Conflict, (await app.Client.PutAsJsonAsync($"/api/admin/programmes/{programme.Id}", move, Ct)).StatusCode);
        var otherCause = await db.Causes.Where(x => x.IsActive && x.Id != parent.Cause).Select(x => x.Id).FirstAsync(Ct);
        move["ngoId"] = parent.Ngo; move["causeId"] = otherCause;
        Assert.Equal(HttpStatusCode.Conflict, (await app.Client.PutAsJsonAsync($"/api/admin/programmes/{programme.Id}", move, Ct)).StatusCode);
        move["causeId"] = parent.Cause; move["title"] = "Sửa nội dung vẫn được phép";
        Assert.Equal(HttpStatusCode.OK, (await app.Client.PutAsJsonAsync($"/api/admin/programmes/{programme.Id}", move, Ct)).StatusCode);
        var pendingOnly = await app.Post<ProgrammeResponse>("/api/admin/programmes", Input(parent.Ngo, parent.Cause));
        db.Donations.Add(new Donation { UserId = author.Id, DonorName = author.FullName, DonorEmail = author.Email, ProgrammeId = pendingOnly.Id, Amount = 5m,
            IdempotencyKey = Guid.NewGuid().ToString("N"), RequestHash = new string('B', 64) });
        await db.SaveChangesAsync(Ct);
        Assert.Equal(HttpStatusCode.Conflict, (await app.Client.PutAsJsonAsync($"/api/admin/programmes/{pendingOnly.Id}",
            Input(otherNgo, parent.Cause, slug: pendingOnly.Slug, version: pendingOnly.RowVersion), Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task ContentPages_PublishUnpublishPreviewVersionAndFutureVisibility()
    {
        await using var app = await ApiScenario.Open(); await app.AsAdmin();
        var slug = $"page-{Guid.NewGuid():N}";
        var page = await app.Post<ContentPageResponse>("/api/admin/pages", new ContentPageRequest { Slug = slug, Title = "Bản nháp", Body = "<script>plain text</script>" });
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/pages/{slug}", Ct)).StatusCode);
        var edit = new ContentPageRequest { Slug = slug, Title = "Đã công bố", Body = page.Body, IsPublished = true, RowVersion = page.RowVersion };
        using var saved = await app.Client.PutAsJsonAsync($"/api/admin/pages/{page.Id}", edit, Ct);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var published = (await saved.Content.ReadFromJsonAsync<ContentPageResponse>(Ct))!;
        Assert.NotNull(published.PublishedAtUtc);
        Assert.Equal(page.Body, (await app.Client.GetFromJsonAsync<ContentPageResponse>($"/api/pages/{slug}", Ct))!.Body);
        Assert.Equal(HttpStatusCode.Conflict, (await app.Client.PutAsJsonAsync($"/api/admin/pages/{page.Id}", edit, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await app.Client.PostAsJsonAsync("/api/admin/pages", new ContentPageRequest { Slug = slug, Title = "Trùng", Body = "Nội dung" }, Ct)).StatusCode);
        using var hide = new HttpRequestMessage(HttpMethod.Delete, $"/api/admin/pages/{page.Id}") { Content = JsonContent.Create(new VersionRequest { RowVersion = published.RowVersion }) };
        Assert.Equal(HttpStatusCode.NoContent, (await app.Client.SendAsync(hide, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/pages/{slug}", Ct)).StatusCode);
        await using var db = app.Context(); var future = await db.ContentPages.SingleAsync(x => x.Id == page.Id, Ct);
        future.IsPublished = true; future.PublishedAtUtc = DateTime.UtcNow.AddDays(1); await db.SaveChangesAsync(Ct);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/pages/{slug}", Ct)).StatusCode);
        var list = (await app.Client.GetFromJsonAsync<PagedResponse<PageSummary>>($"/api/pages?search={slug}", Ct))!;
        Assert.Empty(list.Items);
        Assert.Equal(HttpStatusCode.OK, (await app.Client.GetAsync($"/api/admin/pages/{page.Id}", Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task Updates_FilterDraftFutureHiddenParentAndRejectCrossProgrammeEdit()
    {
        await using var app = await ApiScenario.Open(); await app.AsAdmin(); var parent = await Parents(app);
        var programme = await app.Post<ProgrammeResponse>("/api/admin/programmes", Input(parent.Ngo, parent.Cause));
        var other = await app.Post<ProgrammeResponse>("/api/admin/programmes", Input(parent.Ngo, parent.Cause));
        var root = $"/api/admin/programmes/{programme.Id}/updates";
        var update = await app.Post<ProgrammeUpdateResponse>(root, new ProgrammeUpdateRequest { Title = "Nháp", Content = "Chưa công bố" });
        Assert.Empty((await app.Client.GetFromJsonAsync<PagedResponse<ProgrammeUpdateResponse>>($"/api/programmes/{programme.Slug}/updates", Ct))!.Items);
        var edit = new ProgrammeUpdateRequest { Title = "Kết quả", Content = "Kết quả kiểm thử", UpdateType = "Result", IsPublished = true, RowVersion = update.RowVersion };
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.PutAsJsonAsync($"/api/admin/programmes/{other.Id}/updates/{update.Id}", edit, Ct)).StatusCode);
        using var saved = await app.Client.PutAsJsonAsync($"{root}/{update.Id}", edit, Ct);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var current = (await saved.Content.ReadFromJsonAsync<ProgrammeUpdateResponse>(Ct))!;
        Assert.Equal(HttpStatusCode.Conflict, (await app.Client.PutAsJsonAsync($"{root}/{update.Id}", edit, Ct)).StatusCode);
        var published = (await app.Client.GetFromJsonAsync<PagedResponse<ProgrammeUpdateResponse>>($"/api/programmes/{programme.Slug}/updates", Ct))!;
        Assert.Equal("Result", Assert.Single(published.Items).UpdateType);
        using var hide = new HttpRequestMessage(HttpMethod.Delete, $"{root}/{update.Id}") { Content = JsonContent.Create(new VersionRequest { RowVersion = current.RowVersion }) };
        Assert.Equal(HttpStatusCode.NoContent, (await app.Client.SendAsync(hide, Ct)).StatusCode);
        await using var db = app.Context(); var row = await db.ProgrammeUpdates.SingleAsync(x => x.Id == update.Id, Ct);
        row.IsPublished = true; row.PublishedAtUtc = DateTime.UtcNow.AddDays(1); await db.SaveChangesAsync(Ct);
        Assert.Empty((await app.Client.GetFromJsonAsync<PagedResponse<ProgrammeUpdateResponse>>($"/api/programmes/{programme.Slug}/updates", Ct))!.Items);
        var ngo = await db.Ngos.SingleAsync(x => x.Id == parent.Ngo, Ct); ngo.IsActive = false; await db.SaveChangesAsync(Ct);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/programmes/{programme.Slug}/updates", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/programmes/{programme.Slug}", Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task PartnersAndTeam_CrudOrderingValidationAndSoftHide()
    {
        await using var app = await ApiScenario.Open(); await app.AsAdmin();
        var partner = await app.Post<PartnerResponse>("/api/admin/partners", new PartnerRequest { Name = "Đối tác test", LogoUrl = "https://example.invalid/logo.png", DisplayOrder = 10 });
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.PostAsJsonAsync("/api/admin/partners", new PartnerRequest { Name = "Sai URL", WebsiteUrl = "javascript:alert(1)" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await app.Client.PutAsJsonAsync($"/api/admin/partners/{partner.Id}", new PartnerRequest { Name = "Đã sửa", IsActive = true, DisplayOrder = 1 }, Ct)).StatusCode);
        Assert.Contains((await app.Client.GetFromJsonAsync<PagedResponse<PartnerResponse>>("/api/partners", Ct))!.Items, x => x.Id == partner.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await app.Client.DeleteAsync($"/api/admin/partners/{partner.Id}", Ct)).StatusCode);
        Assert.DoesNotContain((await app.Client.GetFromJsonAsync<PagedResponse<PartnerResponse>>("/api/partners", Ct))!.Items, x => x.Id == partner.Id);
        var member = await app.Post<TeamMemberResponse>("/api/admin/team", new TeamMemberRequest { FullName = "Thành viên", Position = "Điều phối" });
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.PostAsJsonAsync("/api/admin/team", new TeamMemberRequest { FullName = "Thiếu chức vụ", Position = "" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await app.Client.PutAsJsonAsync($"/api/admin/team/{member.Id}", new TeamMemberRequest { FullName = "Đã sửa", Position = "Điều phối", DisplayOrder = 2 }, Ct)).StatusCode);
        Assert.Contains((await app.Client.GetFromJsonAsync<PagedResponse<TeamMemberResponse>>("/api/team", Ct))!.Items, x => x.Id == member.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await app.Client.DeleteAsync($"/api/admin/team/{member.Id}", Ct)).StatusCode);
        Assert.DoesNotContain((await app.Client.GetFromJsonAsync<PagedResponse<TeamMemberResponse>>("/api/team", Ct))!.Items, x => x.Id == member.Id);
        await using var db = app.Context(); Assert.True(await db.Partners.AnyAsync(x => x.Id == partner.Id, Ct)); Assert.True(await db.TeamMembers.AnyAsync(x => x.Id == member.Id, Ct));
    }

    [SqlServerFact]
    public async Task Settings_ReadUpdateValidateCurrencyAndRejectStaleWriter()
    {
        await using var app = await ApiScenario.Open(); await app.AsAdmin();
        var settings = (await app.Client.GetFromJsonAsync<SiteSettingsResponse>("/api/admin/settings", Ct))!;
        var edit = new SiteSettingsRequest { SiteName = "GIVE-AID kiểm thử", ContactEmail = "contact@example.invalid", ContactContent = "Liên hệ mới", RowVersion = settings.RowVersion };
        Assert.Equal(HttpStatusCode.OK, (await app.Client.PutAsJsonAsync("/api/admin/settings", edit, Ct)).StatusCode);
        Assert.Equal("Liên hệ mới", (await app.Client.GetFromJsonAsync<SiteSettingsResponse>("/api/settings", Ct))!.ContactContent);
        Assert.Equal(HttpStatusCode.Conflict, (await app.Client.PutAsJsonAsync("/api/admin/settings", edit, Ct)).StatusCode);
        var bad = Json(edit); bad["defaultCurrency"] = "EUR";
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.PutAsJsonAsync("/api/admin/settings", bad, Ct)).StatusCode);
    }
}
