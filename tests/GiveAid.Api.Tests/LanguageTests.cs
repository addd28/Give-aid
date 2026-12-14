using System.Net;
using System.Net.Http.Json;
using GiveAid.Api.DTOs;
using GiveAid.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Tests;

public sealed class LanguageBoundaryTests
{
    [Fact]
    public async Task PublicValidation_UsesEnglishForTitleAndFieldErrors()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
        using var response = await client.PostAsJsonAsync("/api/auth/register", new { }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("Please check the information", body);
        Assert.Contains("Passwords must have", body);
        Assert.Contains("en-US", response.Content.Headers.ContentLanguage);
        Assert.DoesNotMatch("[À-ỹ]", System.Text.RegularExpressions.Regex.Unescape(body));
    }

    [Theory]
    [InlineData("/api/admin/pages", "en", "en-US")]
    [InlineData("/api/donations", "en", "en-US")]
    [InlineData("/api/donations", "vi", "en-US")]
    public async Task AuthenticationProblems_UseEnglishForAllRoutes(string path, string requested, string expected)
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(requested);
        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(expected, response.Content.Headers.ContentLanguage);
        Assert.Contains("Please sign in again", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void PaymentRecoveryMessages_HaveActionableEnglishTranslations()
    {
        Assert.Contains("Check the result", ApiMessages.ToEnglish("Đang có attempt chưa rõ kết quả. Hãy kiểm tra lại, không tạo attempt mới."));
        Assert.Contains("declined", ApiMessages.ToEnglish("Thẻ mẫu bị từ chối. Có thể thử lại bằng attempt mới."));
        Assert.Contains("4096 × 4096", ApiMessages.ToEnglish("Use a PNG image up to 4096 × 4096 pixels."));
        Assert.Contains("Email delivery is disabled", new LocalEmailOptions().InvitationConfigurationIssue());
    }
}

[Collection("SqlServerDatabase")]
public sealed class EnglishContentPersistenceTests
{
    [SqlServerFact]
    public async Task AdminEdit_IsReadBackFromSqlAndPublicApi_WhileDraftsStayPrivate()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = await ApiScenario.Open();
        await app.AsAdmin();
        var slug = $"english-review-{Guid.NewGuid():N}";
        var created = await app.Post<ContentPageResponse>("/api/admin/pages", new ContentPageRequest
        { Slug = slug, Title = "Participation FAQ", Body = "Initial English draft.", IsPublished = false });
        app.Client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
        var unpublished = await app.Client.GetAsync($"/api/pages/{slug}", ct);
        Assert.Equal(HttpStatusCode.NotFound, unpublished.StatusCode);
        Assert.Contains("has not been published", await unpublished.Content.ReadAsStringAsync(ct));

        const string content = "Select Share, then Invite via Gmail. Choose a recipient and send the invitation in Gmail. Tết is a proper name.";
        using var saved = await app.Client.PutAsJsonAsync($"/api/admin/pages/{created.Id}", new ContentPageRequest
        { Slug = slug, Title = created.Title, Body = content, IsPublished = true, RowVersion = created.RowVersion }, ct);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        await using (var db = app.Context())
            Assert.Equal(content, (await db.ContentPages.AsNoTracking().SingleAsync(x => x.Id == created.Id, ct)).Body);
        app.Client.DefaultRequestHeaders.Authorization = null;
        var first = await app.Client.GetFromJsonAsync<ContentPageResponse>($"/api/pages/{slug}", ct);
        var reloaded = await app.Client.GetFromJsonAsync<ContentPageResponse>($"/api/pages/{slug}", ct);
        Assert.Equal(content, first!.Body);
        Assert.Equal(content, reloaded!.Body);
    }
}
