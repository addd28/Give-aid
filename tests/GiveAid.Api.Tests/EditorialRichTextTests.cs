using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GiveAid.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class EditorialRichTextTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [SqlServerFact]
    public async Task EmptyEditorMarkupCannotPublishOrReplaceAnExistingPublishedArticle()
    {
        await using var scenario = await RichPostScenario.Open();
        using var admin = scenario.Inner.Client(await scenario.Inner.Admin());
        using var guest = scenario.Inner.Factory.CreateClient();
        var valid = Input(scenario.Inner.ProgrammeId, "<h2>Our plan</h2><p>Deliver school supplies.</p>", true);
        using var created = (await admin.PostAsJsonAsync("/api/admin/posts", valid, Ct)).EnsureSuccessStatusCode();
        var published = (await created.Content.ReadFromJsonAsync<PostResponse>(Ct))!;
        var emptyBodies = new[] { "", "   ", "<p></p>", "<p><br></p>", "<blockquote><p>&nbsp;\u200b\ufeff</p></blockquote>", "<script>alert('removed')</script><style>body{display:none}</style>" };
        foreach (var body in emptyBodies)
        {
            var input = Input(scenario.Inner.ProgrammeId, body, true, published.RowVersion);
            using var rejectedCreate = await admin.PostAsJsonAsync("/api/admin/posts", input, Ct);
            Assert.Equal(HttpStatusCode.BadRequest, rejectedCreate.StatusCode);
            using var rejectedEdit = await admin.PutAsJsonAsync($"/api/admin/posts/{published.Id}", input, Ct);
            Assert.Equal(HttpStatusCode.BadRequest, rejectedEdit.StatusCode);
        }
        var publicPost = (await guest.GetFromJsonAsync<PostResponse>($"/api/posts/{published.Id}", Ct))!;
        Assert.Equal(published.Content.BodyHtml, publicPost.Content.BodyHtml);
        var current = (await admin.GetFromJsonAsync<PostResponse>($"/api/admin/posts/{published.Id}", Ct))!;
        Assert.Equal(published.RowVersion, current.RowVersion);
        await using var db = scenario.Inner.Context();
        Assert.Equal(1, await db.EditorialPosts.CountAsync(post => post.ProgrammeId == scenario.Inner.ProgrammeId, Ct));
    }

    [SqlServerFact]
    public async Task DraftCanSaveAnEmptyBodyButPublishingRequiresATrimmedTitleAndSummary()
    {
        await using var scenario = await RichPostScenario.Open();
        using var admin = scenario.Inner.Client(await scenario.Inner.Admin());
        using var guest = scenario.Inner.Factory.CreateClient();
        using var created = (await admin.PostAsJsonAsync("/api/admin/posts", Input(scenario.Inner.ProgrammeId, "<p></p>", false), Ct)).EnsureSuccessStatusCode();
        var draft = (await created.Content.ReadFromJsonAsync<PostResponse>(Ct))!;
        Assert.Null(draft.PublishedAtUtc);
        Assert.Equal(HttpStatusCode.NotFound, (await guest.GetAsync($"/api/posts/{draft.Id}", Ct)).StatusCode);
        foreach (var blankTitle in new[] { true, false })
        {
            var invalid = new PostRequest
            {
                ProgrammeId = scenario.Inner.ProgrammeId, Kind = "Article", Title = blankTitle ? " \t " : "A valid title",
                Summary = blankTitle ? "A valid summary" : " \t\u00a0 ", BodyHtml = "<p>Actual article content.</p>", Publish = true, RowVersion = draft.RowVersion
            };
            using var rejected = await admin.PutAsJsonAsync($"/api/admin/posts/{draft.Id}", invalid, Ct);
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        }
        using var publishedResponse = (await admin.PutAsJsonAsync($"/api/admin/posts/{draft.Id}", Input(scenario.Inner.ProgrammeId, "<h2>Support</h2><p><strong>Supplies</strong> for local schools.</p>", true, draft.RowVersion), Ct)).EnsureSuccessStatusCode();
        var published = (await publishedResponse.Content.ReadFromJsonAsync<PostResponse>(Ct))!;
        Assert.Equal("Rich article", published.Content.Title);
        Assert.Equal("A short summary", published.Content.Summary);
        Assert.Contains("<strong>Supplies</strong>", published.Content.BodyHtml);
    }

    [SqlServerFact]
    public async Task OwnedInlinePhotoCanPublishWithoutTextButACoverAloneCannotReplaceTheBody()
    {
        await using var scenario = await RichPostScenario.Open();
        using var admin = scenario.Inner.Client(await scenario.Inner.Admin());
        using var guest = scenario.Inner.Factory.CreateClient();
        using var form = new MultipartFormDataContent();
        var image = new ByteArrayContent(Phase06CommunityTests.Png);
        image.Headers.ContentType = new("image/png");
        form.Add(image, "file", "article.png");
        using var uploaded = (await admin.PostAsync("/api/admin/article-images", form, Ct)).EnsureSuccessStatusCode();
        var url = (await uploaded.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("imageUrl").GetString()!;
        scenario.Uploaded.Add(url);
        Assert.Equal(HttpStatusCode.NotFound, (await guest.GetAsync(url, Ct)).StatusCode);
        var coverOnly = new PostRequest { ProgrammeId = scenario.Inner.ProgrammeId, Title = "Cover only", Summary = "Summary", BodyHtml = "<p></p>", CoverImageUrl = url, Publish = true };
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/posts", coverOnly, Ct)).StatusCode);
        using var created = (await admin.PostAsJsonAsync("/api/admin/posts", Input(scenario.Inner.ProgrammeId, $"<figure><img src=\"{url}\" alt=\"Prepared school supplies\"></figure>", true), Ct)).EnsureSuccessStatusCode();
        var post = (await created.Content.ReadFromJsonAsync<PostResponse>(Ct))!;
        Assert.Contains(url, post.Content.BodyHtml);
        Assert.Equal(HttpStatusCode.OK, (await guest.GetAsync(url, Ct)).StatusCode);
        var formatted = $"<h2>Our delivery plan</h2><p><strong>School supplies</strong> prepared by volunteers.</p><figure><img src=\"{url}\" alt=\"Prepared school supplies\"><figcaption>Supplies ready for delivery.</figcaption></figure><ul><li>Pack supplies</li><li>Deliver supplies</li></ul>";
        using var savedResponse = (await admin.PutAsJsonAsync($"/api/admin/posts/{post.Id}", Input(scenario.Inner.ProgrammeId, formatted, true, post.RowVersion), Ct)).EnsureSuccessStatusCode();
        var saved = (await savedResponse.Content.ReadFromJsonAsync<PostResponse>(Ct))!;
        var published = (await guest.GetFromJsonAsync<PostResponse>($"/api/posts/{post.Id}", Ct))!;
        Assert.Equal(saved.Content.BodyHtml, published.Content.BodyHtml);
        Assert.Contains("<h2>Our delivery plan</h2>", published.Content.BodyHtml);
        Assert.Contains("<strong>School supplies</strong>", published.Content.BodyHtml);
        Assert.Contains("<figcaption>Supplies ready for delivery.</figcaption>", published.Content.BodyHtml);
        Assert.Contains("<li>Deliver supplies</li>", published.Content.BodyHtml);
        Assert.Contains(url, published.Content.BodyHtml);
    }

    private static PostRequest Input(int programmeId, string body, bool publish, string? version = null) => new()
    {
        ProgrammeId = programmeId, Kind = "Article", Title = "  Rich article  ", Summary = "  A short summary  ", BodyHtml = body, Publish = publish, RowVersion = version
    };
}

internal sealed class RichPostScenario : IAsyncDisposable
{
    public CommunityScenario Inner { get; private init; } = null!;
    public List<string> Uploaded { get; } = [];
    public static async Task<RichPostScenario> Open() => new() { Inner = await CommunityScenario.Open(settings: new() { ["InterviewEmail:BackgroundEnabled"] = "false" }) };
    public async ValueTask DisposeAsync()
    {
        await using (var db = Inner.Context())
        {
            await db.ArticleImages.Where(image => Uploaded.Contains(image.ImageUrl)).ExecuteDeleteAsync();
            await db.EditorialPosts.Where(post => post.ProgrammeId == Inner.ProgrammeId).ExecuteDeleteAsync();
        }
        await Inner.DisposeAsync();
    }
}
