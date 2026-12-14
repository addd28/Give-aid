using System.Text.RegularExpressions;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class GalleryService(GiveAidDbContext db, IWebHostEnvironment environment, IConfiguration configuration, TimeProvider clock, ILogger<GalleryService> logger)
{
    private string Root => Path.GetFullPath(configuration["Storage:RootPath"] ?? Path.Combine(environment.ContentRootPath, "..", "..", "storage", "uploads"));
    private IQueryable<GalleryImage> Accessible(bool admin)
    {
        var rows = db.GalleryImages.AsNoTracking();
        if (admin) return rows;
        var now = DonationService.UtcNow(clock);
        var programmes = ProgrammeService.Visible(db.Programmes).Select(x => x.Id);
        return rows.Where(x => x.ProgrammeId != null ? programmes.Contains(x.ProgrammeId.Value) :
            x.ProgrammeUpdate!.IsPublished && x.ProgrammeUpdate.PublishedAtUtc <= now && programmes.Contains(x.ProgrammeUpdate.ProgrammeId));
    }
    private static IQueryable<GalleryResponse> Project(IQueryable<GalleryImage> rows) => rows.Select(x => new GalleryResponse(x.Id,
        x.ProgrammeId, x.ProgrammeUpdateId, x.ProgrammeId != null ? x.Programme!.Title : x.ProgrammeUpdate!.Programme.Title,
        x.ProgrammeUpdateId != null ? x.ProgrammeUpdate!.Title : null, x.ImageUrl, x.Caption, x.DisplayOrder, x.CreatedAtUtc));
    public async Task<PagedResponse<GalleryResponse>> List(GalleryQuery query, bool admin, CancellationToken ct)
    {
        var rows = Accessible(admin);
        if (query.ProgrammeId is {} programme) rows = rows.Where(x => x.ProgrammeId == programme || x.ProgrammeUpdate!.ProgrammeId == programme);
        if (query.ProgrammeUpdateId is {} update) rows = rows.Where(x => x.ProgrammeUpdateId == update);
        if (!string.IsNullOrWhiteSpace(query.Search)) rows = rows.Where(x => x.Caption != null && x.Caption.Contains(query.Search.Trim()));
        var total = await rows.CountAsync(ct);
        return new(await Project(rows.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize))
            .ToListAsync(ct), total, query.Page, query.PageSize);
    }
    public async Task<GalleryResponse> Upload(GalleryUploadRequest input, CancellationToken ct, Action<string>? managedFileCreated = null)
    {
        if (input.File.Length is <= 0 or > ImageUpload.MaxBytes) throw new ApiProblemException(400, "Images must be no larger than 5 MB.");
        if (input.ProgrammeId is {} programme && !await db.Programmes.AnyAsync(x => x.Id == programme, ct) ||
            input.ProgrammeUpdateId is {} update && !await db.ProgrammeUpdates.AnyAsync(x => x.Id == update, ct))
            throw new ApiProblemException(404, "The campaign or update for this photo was not found.");
        using var bytes = new MemoryStream();
        await input.File.CopyToAsync(bytes, ct);
        var extension = ImageUpload.Validate(bytes.ToArray(), input.File.ContentType, input.File.FileName);
        var fileName = Guid.NewGuid().ToString("N") + extension;
        Directory.CreateDirectory(Root); var path = Path.Combine(Root, fileName);
        var metadataSaved = false;
        var fileCreated = false;
        try
        {
            await using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
            { fileCreated = true; managedFileCreated?.Invoke("/api/media/" + fileName); bytes.Position = 0; await bytes.CopyToAsync(stream, ct); }
            var row = new GalleryImage { ProgrammeId = input.ProgrammeId, ProgrammeUpdateId = input.ProgrammeUpdateId,
                ImageUrl = "/api/media/" + fileName, Caption = string.IsNullOrWhiteSpace(input.Caption) ? null : input.Caption.Trim(),
                DisplayOrder = input.DisplayOrder, CreatedAtUtc = DonationService.UtcNow(clock) };
            db.GalleryImages.Add(row); await db.SaveChangesAsync(ct);
            metadataSaved = true;
            return await Project(db.GalleryImages.AsNoTracking().Where(x => x.Id == row.Id)).SingleAsync(ct);
        }
        catch
        {
            if (!metadataSaved && fileCreated)
                try { File.Delete(path); }
                catch (IOException) { logger.LogWarning("Uncommitted managed image needs storage cleanup."); }
                catch (UnauthorizedAccessException) { logger.LogWarning("Uncommitted managed image needs storage cleanup."); }
            throw;
        }
    }
    public async Task<GalleryResponse> Edit(int id, GalleryEditRequest input, CancellationToken ct)
    {
        var row = await db.GalleryImages.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ApiProblemException(404, "Photo not found.");
        row.Caption = string.IsNullOrWhiteSpace(input.Caption) ? null : input.Caption.Trim(); row.DisplayOrder = input.DisplayOrder;
        await db.SaveChangesAsync(ct); return await Project(db.GalleryImages.AsNoTracking().Where(x => x.Id == id)).SingleAsync(ct);
    }
    public async Task Delete(int id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var row = await db.GalleryImages.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ApiProblemException(404, "Photo not found.");
        if (await db.Programmes.AnyAsync(x => x.CoverImageUrl == row.ImageUrl, ct))
            throw new ApiProblemException(409, "This image is used as a cover. Replace or remove the cover before deleting the image.");
        if (await db.Programmes.AnyAsync(x=>x.BodyHtml != null && x.BodyHtml.Contains(row.ImageUrl),ct))
            throw new ApiProblemException(409,"This image is used in an article. Remove it from the article before deleting it from the library.");
        db.GalleryImages.Remove(row); await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        DeleteStoredImage(row.ImageUrl);
    }
    internal void DeleteStoredImage(string imageUrl)
    {
        var name = imageUrl.StartsWith("/api/media/", StringComparison.Ordinal) ? imageUrl[11..] : "";
        if (SafeName(name))
            try { File.Delete(Path.Combine(Root, name)); }
            catch (IOException) { logger.LogWarning("Deleted gallery metadata; its managed image needs storage cleanup."); }
            catch (UnauthorizedAccessException) { logger.LogWarning("Deleted gallery metadata; its managed image needs storage cleanup."); }
    }
    public async Task<(Stream Bytes, string ContentType)> Open(string fileName, bool admin, CancellationToken ct, int? adminId = null,
        int[]? contentProjects = null, int[]? recruitmentProjects = null)
    {
        var url = "/api/media/" + fileName;
        var unscoped = admin && contentProjects == null;
        var visible = ProgrammeService.Visible(db.Programmes);
        var contentIds = contentProjects ?? [];
        var recruitmentIds = recruitmentProjects ?? [];
        if (!SafeName(fileName) || !(await Accessible(unscoped).AnyAsync(x => x.ImageUrl == url, ct) ||
            await db.ArticleImages.AnyAsync(x => x.ImageUrl == url && (unscoped ||
                (x.ProgrammeId != null && (contentIds.Contains(x.ProgrammeId.Value) || visible.Any(p => p.Id == x.ProgrammeId && p.BodyHtml != null && p.BodyHtml.Contains(url)))) ||
                (x.ProgrammeId == null && x.EditorialPostId == null && adminId != null && x.UploadedByUserId == adminId) ||
                db.EditorialPosts.Any(post => post.Id == x.EditorialPostId &&
                    (post.PublishedJson != null && post.PublishedJson.Contains(url) && (post.ProgrammeId == null || visible.Any(p => p.Id == post.ProgrammeId)) ||
                     post.ProgrammeId != null && (post.Kind == "VolunteerOpening" ? recruitmentIds.Contains(post.ProgrammeId.Value) : contentIds.Contains(post.ProgrammeId.Value))))), ct)))
            throw new ApiProblemException(404, "Public photo not found.");
        var path = Path.Combine(Root, fileName);
        try { return (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true), fileName.EndsWith(".png", StringComparison.Ordinal) ? "image/png" : "image/jpeg"); }
        catch (FileNotFoundException) { throw new ApiProblemException(404, "This photo is no longer available."); }
        catch (DirectoryNotFoundException) { throw new ApiProblemException(404, "This photo is no longer available."); }
    }
    private static bool SafeName(string name) => Regex.IsMatch(name, @"\A[a-f0-9]{32}\.(png|jpg)\z");

    public async Task<string> UploadArticle(IFormFile file,int authorId,CancellationToken ct)
    {
        if (file.Length is <=0 or > ImageUpload.MaxBytes) throw new ApiProblemException(400,"Images must be no larger than 5 MB.");
        using var bytes = new MemoryStream(); await file.CopyToAsync(bytes,ct);
        var extension = ImageUpload.Validate(bytes.ToArray(),file.ContentType,file.FileName);
        var fileName = Guid.NewGuid().ToString("N")+extension; var url = "/api/media/"+fileName;
        Directory.CreateDirectory(Root); var path = Path.Combine(Root,fileName);
        try
        {
            await File.WriteAllBytesAsync(path,bytes.ToArray(),ct);
            db.ArticleImages.Add(new ArticleImage { ImageUrl=url,UploadedByUserId=authorId,CreatedAtUtc=DonationService.UtcNow(clock) });
            await db.SaveChangesAsync(ct); return url;
        }
        catch
        {
            try { if (!await db.ArticleImages.AsNoTracking().AnyAsync(x=>x.ImageUrl==url,CancellationToken.None)) File.Delete(path); }
            catch { /* Ambiguous commit: retain private unbound bytes for a storage audit. */ }
            throw;
        }
    }
}
