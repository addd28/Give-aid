using System.Net;
using System.Data.Common;
using System.Net.Http.Json;
using System.Text.Json;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace GiveAid.Api.Tests;

[Collection("SqlServerDatabase")]
public sealed class ProgrammeCoverTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [SqlServerFact]
    public async Task MultipartCreateKeepsDraftPrivateAndEditPublishesTheSameCover()
    {
        await using var app = await CoverScenario.Open(); using var admin = app.Inner.Client(await app.Inner.Admin());
        using var anonymous = app.Inner.Factory.CreateClient();
        var parent = await admin.GetFromJsonAsync<ProgrammeResponse>($"/api/admin/programmes/{app.Inner.ProgrammeId}", Ct);
        var input = Input(parent!, "cover-" + Guid.NewGuid().ToString("N"));
        using var form = Form(input, Phase06CommunityTests.Png);
        using var reply = await admin.PostAsync("/api/admin/programmes/with-cover", form, Ct);
        Assert.Equal(HttpStatusCode.Created, reply.StatusCode);
        var created = (await reply.Content.ReadFromJsonAsync<ProgrammeResponse>(Ct))!; app.Created.Add(created.Id);
        Assert.Matches(@"^/api/media/[a-f0-9]{32}\.png$", created.CoverImageUrl!);
        Assert.Equal(input.StartsAtUtc, created.StartsAtUtc);
        Assert.Equal(9999999999999999.99m, created.TargetAmount);
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync(created.CoverImageUrl, Ct)).StatusCode);
        using var preview = await admin.GetAsync(created.CoverImageUrl, Ct);
        Assert.Equal(Phase06CommunityTests.Png, await preview.Content.ReadAsByteArrayAsync(Ct));
        var edit = Input(created, created.Slug, "Upcoming", created.CoverImageUrl);
        using var editForm = Form(edit);
        using var edited = await admin.PutAsync($"/api/admin/programmes/{created.Id}/with-cover", editForm, Ct);
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        var published = (await edited.Content.ReadFromJsonAsync<ProgrammeResponse>(Ct))!;
        Assert.Equal(created.CoverImageUrl, published.CoverImageUrl); Assert.NotEqual(created.RowVersion, published.RowVersion);
        Assert.Single(Directory.GetFiles(app.Inner.StorageRoot));
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync(published.CoverImageUrl, Ct)).StatusCode);
        await using var db = app.Inner.Context();
        var gallery = await db.GalleryImages.SingleAsync(x => x.ProgrammeId == created.Id, Ct);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync($"/api/admin/gallery/{gallery.Id}", Ct)).StatusCode);
        // JSON edits retain support for a managed cover and can clear it explicitly.
        using var retained = await admin.PutAsJsonAsync($"/api/admin/programmes/{created.Id}", Input(published, published.Slug, "Upcoming", published.CoverImageUrl), Ct);
        Assert.Equal(HttpStatusCode.OK, retained.StatusCode);
        var current = (await retained.Content.ReadFromJsonAsync<ProgrammeResponse>(Ct))!;
        using var clearForm = Form(Input(current, current.Slug, "Upcoming", ""));
        using var cleared = await admin.PutAsync($"/api/admin/programmes/{created.Id}/with-cover", clearForm, Ct);
        Assert.Null((await cleared.Content.ReadFromJsonAsync<ProgrammeResponse>(Ct))!.CoverImageUrl);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/gallery/{gallery.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync(created.CoverImageUrl, Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task ReplacementUsesLatestVersionAndRejectsAnotherProgrammesManagedImage()
    {
        await using var app = await CoverScenario.Open(); using var admin = app.Inner.Client(await app.Inner.Admin());
        var original = (await admin.GetFromJsonAsync<ProgrammeResponse>($"/api/admin/programmes/{app.Inner.ProgrammeId}", Ct))!;
        using var form = Form(Input(original, original.Slug, "Ongoing"), Phase06CommunityTests.Png);
        using var response = await admin.PutAsync($"/api/admin/programmes/{original.Id}/with-cover", form, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var first = (await response.Content.ReadFromJsonAsync<ProgrammeResponse>(Ct))!;
        using var replacementForm = Form(Input(first, first.Slug, "Ongoing", first.CoverImageUrl), Phase06CommunityTests.Png);
        using var replacement = await admin.PutAsync($"/api/admin/programmes/{first.Id}/with-cover", replacementForm, Ct);
        var second = (await replacement.Content.ReadFromJsonAsync<ProgrammeResponse>(Ct))!;
        Assert.NotEqual(first.CoverImageUrl, second.CoverImageUrl);
        using var stale = Form(Input(first, first.Slug, "Ongoing", first.CoverImageUrl), Phase06CommunityTests.Png);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsync($"/api/admin/programmes/{first.Id}/with-cover", stale, Ct)).StatusCode);
        Assert.Equal(2, Directory.GetFiles(app.Inner.StorageRoot).Length);
        var slug = "cover-owner-" + Guid.NewGuid().ToString("N");
        using var foreign = Form(Input(second, slug, coverImageUrl: second.CoverImageUrl));
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/admin/programmes/with-cover", foreign, Ct)).StatusCode);
        await using var db = app.Inner.Context(); Assert.False(await db.Programmes.AnyAsync(x => x.Slug == slug, Ct));
        Assert.Equal(second.CoverImageUrl, (await admin.GetFromJsonAsync<ProgrammeResponse>($"/api/admin/programmes/{second.Id}", Ct))!.CoverImageUrl);
    }

    [SqlServerFact]
    public async Task InvalidCoverRollsBackTheProgrammeAndCreatesNoManagedFile()
    {
        await using var app = await CoverScenario.Open(); using var admin = app.Inner.Client(await app.Inner.Admin());
        var parent = (await admin.GetFromJsonAsync<ProgrammeResponse>($"/api/admin/programmes/{app.Inner.ProgrammeId}", Ct))!;
        foreach (var bytes in new[] { new byte[] { 1, 2, 3 }, Array.Empty<byte>(), new byte[5 * 1024 * 1024 + 1] })
        {
            var slug = "invalid-cover-" + Guid.NewGuid().ToString("N");
            using var form = Form(Input(parent, slug), bytes);
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/admin/programmes/with-cover", form, Ct)).StatusCode);
            await using var db = app.Inner.Context(); Assert.False(await db.Programmes.AnyAsync(x => x.Slug == slug, Ct));
        }
        Assert.False(Directory.Exists(app.Inner.StorageRoot));
    }

    [SqlServerFact]
    public async Task FailedFinalCoverWriteRollsBackGalleryProgrammeAndPhysicalFile()
    {
        await using var app = await CoverScenario.Open(); using var admin = app.Inner.Client(await app.Inner.Admin());
        var parent = (await admin.GetFromJsonAsync<ProgrammeResponse>($"/api/admin/programmes/{app.Inner.ProgrammeId}", Ct))!;
        await using var reference = app.Inner.Context();
        await using var broken = new GiveAidDbContext(new DbContextOptionsBuilder<GiveAidDbContext>()
            .UseSqlServer(reference.Database.GetConnectionString()).AddInterceptors(new RejectProgrammeCoverWrite()).Options);
        using var bytes = new MemoryStream(Phase06CommunityTests.Png);
        var file = new FormFile(bytes, 0, bytes.Length, "coverFile", "cover.png") { Headers = new HeaderDictionary(), ContentType = "image/png" };
        var slug = "rollback-cover-" + Guid.NewGuid().ToString("N");
        var gallery = new GalleryService(broken, app.Inner.Factory.Services.GetRequiredService<IWebHostEnvironment>(),
            app.Inner.Factory.Services.GetRequiredService<IConfiguration>(), app.Inner.Clock, NullLogger<GalleryService>.Instance);
        var service = new ProgrammeCoverService(broken, new ProgrammeService(broken, app.Inner.Clock), gallery);
        await Assert.ThrowsAsync<DbUpdateException>(() => service.Save(null, Input(parent, slug, file: file), Ct));
        Assert.False(await reference.Programmes.AnyAsync(x => x.Slug == slug, Ct));
        Assert.False(await reference.GalleryImages.AnyAsync(x => x.Programme!.Slug == slug, Ct));
        Assert.Empty(Directory.GetFiles(app.Inner.StorageRoot));
    }

    [SqlServerFact]
    public async Task CoverSaveRequiresAdminAndKeepsExistingProgrammeValidation()
    {
        await using var app = await CoverScenario.Open(); using var admin = app.Inner.Client(await app.Inner.Admin());
        using var anonymous = app.Inner.Factory.CreateClient(); using var user = app.Inner.Client(await app.Inner.Register());
        var parent = (await admin.GetFromJsonAsync<ProgrammeResponse>($"/api/admin/programmes/{app.Inner.ProgrammeId}", Ct))!;
        foreach (var client in new[] { anonymous, user })
        {
            using var form = Form(Input(parent, "auth-cover-" + Guid.NewGuid().ToString("N")), Phase06CommunityTests.Png);
            Assert.Equal(client == anonymous ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden,
                (await client.PostAsync("/api/admin/programmes/with-cover", form, Ct)).StatusCode);
        }
        using var invalid = Form(Input(parent, parent.Slug, coverImageUrl: "javascript:alert(1)"));
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync($"/api/admin/programmes/{parent.Id}/with-cover", invalid, Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task CommitOutcomeFailureNeverDeletesACommittedCover()
    {
        await using var app = await CoverScenario.Open(); using var admin = app.Inner.Client(await app.Inner.Admin());
        var parent = (await admin.GetFromJsonAsync<ProgrammeResponse>($"/api/admin/programmes/{app.Inner.ProgrammeId}", Ct))!;
        await using var reference = app.Inner.Context();
        await using var uncertain = new GiveAidDbContext(new DbContextOptionsBuilder<GiveAidDbContext>()
            .UseSqlServer(reference.Database.GetConnectionString()).AddInterceptors(new RejectCoverCommitAcknowledgement()).Options);
        using var bytes = new MemoryStream(Phase06CommunityTests.Png);
        var file = new FormFile(bytes, 0, bytes.Length, "coverFile", "cover.png") { Headers = new HeaderDictionary(), ContentType = "image/png" };
        var slug = "committed-cover-" + Guid.NewGuid().ToString("N");
        var gallery = new GalleryService(uncertain, app.Inner.Factory.Services.GetRequiredService<IWebHostEnvironment>(),
            app.Inner.Factory.Services.GetRequiredService<IConfiguration>(), app.Inner.Clock, NullLogger<GalleryService>.Instance);
        var service = new ProgrammeCoverService(uncertain, new ProgrammeService(uncertain, app.Inner.Clock), gallery);
        await Assert.ThrowsAnyAsync<Exception>(() => service.Save(null, Input(parent, slug, file: file), Ct));
        var committed = await reference.Programmes.AsNoTracking().SingleAsync(x => x.Slug == slug, Ct);
        app.Created.Add(committed.Id);
        Assert.NotNull(committed.CoverImageUrl);
        var path = Path.Combine(app.Inner.StorageRoot, Path.GetFileName(committed.CoverImageUrl));
        Assert.True(File.Exists(path));
        Assert.Equal(Phase06CommunityTests.Png, await File.ReadAllBytesAsync(path, Ct));
    }

    private static ProgrammeWithCoverRequest Input(ProgrammeResponse row, string slug, string status = "Draft", string? coverImageUrl = null, IFormFile? file = null) => new()
    {
        NgoId = row.NgoId, CauseId = row.CauseId, Title = "Cover upload test", Slug = slug, Description = "Cover upload integration test",
        CoverImageUrl = coverImageUrl, CoverFile = file, StartsAtUtc = DateTime.SpecifyKind(row.StartsAtUtc, DateTimeKind.Utc),
        EndsAtUtc = DateTime.SpecifyKind(row.EndsAtUtc, DateTimeKind.Utc), Status = status, TargetAmount = 9999999999999999.99m,
        RowVersion = row.RowVersion
    };

    private static MultipartFormDataContent Form(ProgrammeRequest input, byte[]? bytes = null)
    {
        var form = new MultipartFormDataContent();
        foreach (var field in JsonSerializer.SerializeToElement<ProgrammeRequest>(input, JsonOptions).EnumerateObject())
            if (field.Value.ValueKind != JsonValueKind.Null) form.Add(new StringContent(field.Value.ToString()), field.Name);
        if (bytes is not null)
        {
            var file = new ByteArrayContent(bytes); file.Headers.ContentType = new("image/png"); form.Add(file, "coverFile", "../../cover.png");
        }
        return form;
    }
}

internal sealed class RejectProgrammeCoverWrite : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context!.ChangeTracker.Entries<Programme>().Any(x => x.State == EntityState.Modified && x.Entity.CoverImageUrl?.StartsWith("/api/media/", StringComparison.Ordinal) == true))
            throw new DbUpdateException("Test final cover write compensation.");
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}

internal sealed class RejectCoverCommitAcknowledgement : DbTransactionInterceptor
{
    public override Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
        => throw new IOException("Test commit succeeded but its acknowledgement failed.");
}

internal sealed class CoverScenario(CommunityScenario inner) : IAsyncDisposable
{
    public CommunityScenario Inner { get; } = inner;
    public List<int> Created { get; } = [];
    public static async Task<CoverScenario> Open() => new(await CommunityScenario.Open());
    public async ValueTask DisposeAsync()
    {
        await using (var db = Inner.Context())
        {
            await db.GalleryImages.Where(x => x.ProgrammeId != null && Created.Contains(x.ProgrammeId.Value)).ExecuteDeleteAsync();
            await db.Programmes.Where(x => Created.Contains(x.Id)).ExecuteDeleteAsync();
        }
        await Inner.DisposeAsync();
    }
}
