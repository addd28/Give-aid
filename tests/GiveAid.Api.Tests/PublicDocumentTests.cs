using System.Net;
using System.Net.Http.Json;
using System.Xml.Linq;
using GiveAid.Api.DTOs;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class PublicDocumentTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static async Task<ProgrammeResponse> Campaign(ApiScenario app, string status = "Ongoing", string title = "A published community campaign")
    {
        await app.AsAdmin();
        await using var db = app.Context();
        var ngo = await db.Ngos.FirstAsync(n => n.IsActive, Ct);
        var cause = await db.Causes.FirstAsync(n => n.IsActive, Ct);
        return await app.Post<ProgrammeResponse>("/api/admin/programmes", new ProgrammeRequest { NgoId = ngo.Id, CauseId = cause.Id,
            Slug = "seo-" + Guid.NewGuid().ToString("N"), Title = title, Description = "A <script>alert('unsafe')</script> story & clear information.",
            Status = status, StartsAtUtc = DateTime.UtcNow.AddDays(1), EndsAtUtc = DateTime.UtcNow.AddDays(3) });
    }

    [SqlServerFact]
    public async Task InitialHtml_ContainsDatabaseContentAndMetadata_AndReflectsSavedDatabaseContent()
    {
        await using var app = await ApiScenario.Open();
        var campaign = await Campaign(app);
        using var first = await app.Client.GetAsync("/programmes/" + campaign.Slug, Ct);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal("text/html", first.Content.Headers.ContentType?.MediaType);
        var html = await first.Content.ReadAsStringAsync(Ct);
        Assert.Contains("<h1>A published community campaign</h1>", html);
        Assert.Contains("rel=\"canonical\"", html);
        Assert.Contains("property=\"og:title\"", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.DoesNotContain("<script>alert('unsafe')", html);
        Assert.Contains("noindex", first.Headers.GetValues("X-Robots-Tag").Single());

        await using (var db = app.Context())
        {
            var saved = await db.Programmes.SingleAsync(p => p.Id == campaign.Id, Ct);
            // A separate request must read current SQL, not a cached build-time snapshot.
            saved.Title = "Updated campaign after saving"; await db.SaveChangesAsync(Ct);
        }
        var updated = await app.Client.GetStringAsync("/programmes/" + campaign.Slug, Ct);
        Assert.Contains("<h1>Updated campaign after saving</h1>", updated);
        Assert.DoesNotContain("<h1>A published community campaign</h1>", updated);
    }

    [SqlServerFact]
    public async Task DraftsAndUnknownPages_HaveReal404_AndPrivateRoutesNeverRenderPrivateData()
    {
        await using var app = await ApiScenario.Open();
        var draft = await Campaign(app, "Draft");
        foreach (var path in new[] { "/programmes/" + draft.Slug, "/no-such-giveaid-page" })
        {
            using var response = await app.Client.GetAsync(path, Ct);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Contains("noindex", response.Headers.GetValues("X-Robots-Tag").Single());
            Assert.DoesNotContain("A published community campaign", await response.Content.ReadAsStringAsync(Ct));
        }
        var document = (await app.Client.GetFromJsonAsync<PublicDocument>("/api/site-document?path=" + Uri.EscapeDataString("/donations/123?access=private-token"), Ct))!;
        Assert.False(document.Indexable);
        Assert.DoesNotContain("private-token", document.Html + document.CanonicalUrl);
        Assert.DoesNotContain("DonorEmail", document.Html);
    }

    [SqlServerFact]
    public async Task PublicUpdatePermalinks_RejectDraftFutureWrongParentAndHiddenParent()
    {
        await using var app = await ApiScenario.Open(); var campaign = await Campaign(app);
        var published = await app.Post<ProgrammeUpdateResponse>($"/api/admin/programmes/{campaign.Id}/updates", new ProgrammeUpdateRequest { Title = "Published update", Content = "Verified content for this test.", IsPublished = true });
        var draft = await app.Post<ProgrammeUpdateResponse>($"/api/admin/programmes/{campaign.Id}/updates", new ProgrammeUpdateRequest { Title = "PRIVATE DRAFT", Content = "Not public.", IsPublished = false });
        var future = await app.Post<ProgrammeUpdateResponse>($"/api/admin/programmes/{campaign.Id}/updates", new ProgrammeUpdateRequest { Title = "FUTURE UPDATE", Content = "Not public yet.", IsPublished = true });
        await using (var db = app.Context()) { (await db.ProgrammeUpdates.SingleAsync(u => u.Id == future.Id, Ct)).PublishedAtUtc = DateTime.UtcNow.AddDays(1); await db.SaveChangesAsync(Ct); }
        app.Client.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.OK, (await app.Client.GetAsync($"/programmes/{campaign.Slug}/updates/{published.Id}", Ct)).StatusCode);
        foreach (var id in new[] { draft.Id, future.Id })
            Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/programmes/{campaign.Slug}/updates/{id}", Ct)).StatusCode);
        var other = await Campaign(app);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/programmes/{other.Slug}/updates/{published.Id}", Ct)).StatusCode);
        await using (var db = app.Context()) { (await db.Programmes.SingleAsync(p => p.Id == campaign.Id, Ct)).Status = GiveAid.Api.Entities.ProgrammeStatus.Draft; await db.SaveChangesAsync(Ct); }
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/programmes/{campaign.Slug}/updates/{published.Id}", Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task SitemapAndRobots_HaveCorrectTypes_ExcludePrivateDraftSimulationAndFutureContent()
    {
        await using var app = await ApiScenario.Open(); var campaign = await Campaign(app); var draft = await Campaign(app, "Draft");
        var simulation = await Campaign(app, title: "[Simulation] Fictional campaign");
        var future = await app.Post<ProgrammeUpdateResponse>($"/api/admin/programmes/{campaign.Id}/updates", new ProgrammeUpdateRequest { Title = "FUTURE SITEMAP UPDATE", Content = "Not published yet.", IsPublished = true });
        await using (var db = app.Context()) { (await db.ProgrammeUpdates.SingleAsync(u => u.Id == future.Id, Ct)).PublishedAtUtc = DateTime.UtcNow.AddDays(1); await db.SaveChangesAsync(Ct); }
        await using var configured = app.Factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
            new Dictionary<string, string?> { ["Website:AllowIndexing"] = "true", ["Website:PublicBaseUrl"] = "https://giveaid.example" })));
        using var client = configured.CreateClient();
        using var robots = await client.GetAsync("/robots.txt", Ct);
        Assert.Equal("text/plain", robots.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Sitemap: https://giveaid.example/sitemap.xml", await robots.Content.ReadAsStringAsync(Ct));
        using var response = await client.GetAsync("/sitemap.xml", Ct);
        Assert.Equal("application/xml", response.Content.Headers.ContentType?.MediaType);
        var xml = await response.Content.ReadAsStringAsync(Ct); _ = XDocument.Parse(xml);
        Assert.Contains("https://giveaid.example/programmes/" + campaign.Slug, xml);
        Assert.DoesNotContain(draft.Slug, xml); Assert.DoesNotContain("/admin", xml); Assert.DoesNotContain("/donations/", xml);
        Assert.DoesNotContain(simulation.Slug, xml); Assert.DoesNotContain($"/updates/{future.Id}<", xml);
        var simulationDocument = (await client.GetFromJsonAsync<PublicDocument>("/api/site-document?path=" + Uri.EscapeDataString("/programmes/" + simulation.Slug), Ct))!;
        Assert.False(simulationDocument.Indexable);
        var document = (await client.GetFromJsonAsync<PublicDocument>("/api/site-document?path=" + Uri.EscapeDataString("/programmes?page=2&sort=newest"), Ct))!;
        Assert.EndsWith("/programmes?page=2", document.CanonicalUrl); Assert.False(document.Indexable);
        var staging = await app.Client.GetStringAsync("/sitemap.xml", Ct);
        Assert.DoesNotContain("<url>", staging);
    }
}
