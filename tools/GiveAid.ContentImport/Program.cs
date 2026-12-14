using System.Security.Cryptography;
using System.Text.Json;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// Explicit local content import, never called at API startup and never migrates/seeds.
var root = Directory.GetCurrentDirectory();
if (!File.Exists(Path.Combine(root, "GiveAid.slnx"))) throw new InvalidOperationException("Run from the GiveAid project root.");
var manifestRoot = Path.Combine(root, "data", "showcase");
var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, WriteIndented = true };
var catalogue = JsonSerializer.Deserialize<Catalogue>(await File.ReadAllTextAsync(Path.Combine(manifestRoot, "catalogue.json")), jsonOptions)!;
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = Path.Combine(root, "backend", "GiveAid.Api"), EnvironmentName = Environments.Development });
builder.Configuration.AddUserSecrets<GiveAidDbContext>(optional: true).AddEnvironmentVariables();
builder.Configuration["Database:SeedReferenceData"] = "false";
builder.Logging.ClearProviders();
var connection = new SqlConnectionStringBuilder(builder.Configuration.GetConnectionString("GiveAid"));
if (connection.InitialCatalog != "GiveAidDB_Development" || connection.DataSource is not ("localhost" or "." or "(local)" or "127.0.0.1"))
    throw new InvalidOperationException("Import is restricted to the existing local GiveAidDB_Development database.");
builder.Services.AddGiveAidDatabase(builder.Configuration, builder.Environment);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<GalleryService>();
if (args.Contains("--workflow")) WorkflowDemo.Register(builder.Services, builder.Configuration);
await using var app = builder.Build(); // No Run(): no listener, email worker or API startup actions.
await using var scope = app.Services.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<GiveAidDbContext>();
var gallery = scope.ServiceProvider.GetRequiredService<GalleryService>();
if (args.Contains("--completion-mail"))
{
    await CompletionDemoMail.Run(db, root, args.Contains("--apply"));
    return;
}
var artifact = Path.Combine(root, "artifacts", "content-showcase");
Directory.CreateDirectory(artifact);
foreach (var photo in catalogue.Photos)
{
    var path = Path.GetFullPath(Path.Combine(manifestRoot, photo.File));
    if (!path.StartsWith(Path.Combine(manifestRoot, "images") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Invalid image path.");
    var bytes = await File.ReadAllBytesAsync(path);
    if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != photo.Sha256) throw new InvalidOperationException("Image checksum differs from the reviewed manifest.");
    ImageUpload.Validate(bytes, "image/jpeg", Path.GetFileName(path));
}
if (args.Contains("--workflow"))
{
    await WorkflowDemo.Run(app.Services, builder.Configuration, builder.Environment, root, catalogue, args);
    return;
}
var before = new {
    Programmes = await db.Programmes.AsNoTracking().ToListAsync(),
    Ngos = await db.Ngos.AsNoTracking().ToListAsync(),
    Gallery = await db.GalleryImages.AsNoTracking().ToListAsync(),
    DonationCount = await db.Donations.LongCountAsync(),
    PaidAmount = await db.Donations.Where(d => d.Status == DonationStatus.Paid).SumAsync(d => (decimal?)d.Amount) ?? 0m
};
if (!args.Contains("--apply"))
{
    Console.WriteLine($"Validated {catalogue.Photos.Length} JPEGs. Plan: up to {catalogue.Ngos.Length} NGOs, {catalogue.Programmes.Length} public reference activities, photos on {catalogue.ExistingProgrammePhotos.Length} existing samples. No writes; use --apply.");
    return;
}
var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
await File.WriteAllTextAsync(Path.Combine(artifact, $"before-{stamp}.json"), JsonSerializer.Serialize(before, jsonOptions));
var now = DateTime.UtcNow;
var addedNgos = 0; var addedProgrammes = 0; var addedPhotos = 0;
await using var tx = await db.Database.BeginTransactionAsync();
await FinancialLock.Acquire(db, "GiveAid:ReviewedShowcaseImport:v1", CancellationToken.None);
foreach (var input in catalogue.Ngos)
{
    if (await db.Ngos.AnyAsync(n => n.Slug == input.Slug)) continue; // Never overwrite a reviewed/user-edited record.
    db.Ngos.Add(new Ngo { Name = input.Name, Slug = input.Slug, Description = input.Description,
        WebsiteUrl = input.WebsiteUrl, Address = input.Address, Email = input.Email, IsActive = true, CreatedAtUtc = now });
    addedNgos++;
}
await db.SaveChangesAsync();
var newSlugs = new HashSet<string>();
foreach (var input in catalogue.Programmes)
{
    if (await db.Programmes.AnyAsync(p => p.Slug == input.Slug)) continue;
    var ngo = await db.Ngos.SingleAsync(n => n.Slug == input.NgoSlug && n.IsActive);
    var cause = await db.Causes.SingleAsync(c => c.Slug == input.CauseSlug && c.IsActive);
    db.Programmes.Add(new Programme { NgoId = ngo.Id, CauseId = cause.Id, Slug = input.Slug, Title = input.Title,
        Description = input.Description, Location = input.Location, StartsAtUtc = input.StartsAtUtc, EndsAtUtc = input.EndsAtUtc,
        Status = ProgrammeStatus.Completed, AcceptsDonations = false, TargetAmount = null, Currency = "VND", CreatedAtUtc = now });
    newSlugs.Add(input.Slug); addedProgrammes++;
}
await db.SaveChangesAsync();
var albums = catalogue.Programmes.Select(p => new Album(p.Slug, p.PhotoIds)).Concat(catalogue.ExistingProgrammePhotos);
foreach (var album in albums)
{
    var programme = await db.Programmes.SingleOrDefaultAsync(p => p.Slug == album.Slug);
    if (programme is null) continue;
    foreach (var (photoId, index) in album.PhotoIds.Select((id, index) => (id, index)))
    {
        var photo = catalogue.Photos.Single(p => p.Id == photoId);
        var caption = $"{photo.Caption} — {photo.Author} / Pexels #{photo.Id}.";
        if (caption.Length > 300) throw new InvalidOperationException("Photo caption is too long.");
        var saved = await db.GalleryImages.Where(g => g.ProgrammeId == programme.Id && g.Caption == caption).SingleOrDefaultAsync();
        string imageUrl;
        if (saved is not null) imageUrl = saved.ImageUrl;
        else
        {
            // Reuse the existing upload validator, managed filename/storage and GalleryImages write.
            await using var stream = File.OpenRead(Path.Combine(manifestRoot, photo.File));
            var upload = new FormFile(stream, 0, stream.Length, "file", Path.GetFileName(photo.File)) { Headers = new HeaderDictionary(), ContentType = "image/jpeg" };
            var result = await gallery.Upload(new GalleryUploadRequest { ProgrammeId = programme.Id, File = upload, Caption = caption, DisplayOrder = index }, CancellationToken.None);
            imageUrl = result.ImageUrl; addedPhotos++;
        }
        if (index == 0 && programme.CoverImageUrl is null) programme.CoverImageUrl = imageUrl;
    }
    await db.SaveChangesAsync();
}
if (await db.Donations.LongCountAsync() != before.DonationCount ||
    (await db.Donations.Where(d => d.Status == DonationStatus.Paid).SumAsync(d => (decimal?)d.Amount) ?? 0m) != before.PaidAmount)
    throw new InvalidOperationException("Donation totals changed during import; transaction will roll back.");
await tx.CommitAsync();
var resultReport = new { Database = connection.InitialCatalog, AddedNgos = addedNgos, AddedProgrammes = addedProgrammes, AddedGalleryPhotos = addedPhotos,
    DonationCount = before.DonationCount, PaidAmount = before.PaidAmount, ImportedSlugs = newSlugs,
    Note = "Reference activities, not fundraising authorisations. Licensed illustration photos. No user/payment/updates inserted; no migration." };
await File.WriteAllTextAsync(Path.Combine(artifact, $"result-{stamp}.json"), JsonSerializer.Serialize(resultReport, jsonOptions));
Console.WriteLine(JsonSerializer.Serialize(resultReport, jsonOptions));

record Catalogue(NgoInput[] Ngos, Photo[] Photos, ProgrammeInput[] Programmes, Album[] ExistingProgrammePhotos);
record NgoInput(string Slug, string Name, string Description, string WebsiteUrl, string? Address, string? Email);
record Photo(int Id, string File, string Sha256, string Caption, string Author);
record ProgrammeInput(string Slug, string Title, string Description, string NgoSlug, string CauseSlug, string? Location, DateTime StartsAtUtc, DateTime EndsAtUtc, int[] PhotoIds);
record Album(string Slug, int[] PhotoIds);
