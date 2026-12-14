using System.Linq.Expressions;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class DirectoryService(GiveAidDbContext db, TimeProvider clock)
{
    private static readonly Expression<Func<Ngo, NgoResponse>> NgoProjection = x => new(
        x.Id, x.Name, x.Slug, x.Description, x.LogoUrl, x.Email, x.Phone, x.Address, x.WebsiteUrl, x.IsActive);
    private static readonly Expression<Func<Cause, CauseResponse>> CauseProjection = x => new(
        x.Id, x.Name, x.Slug, x.Description, x.ImageUrl, x.DisplayOrder, x.IsActive);
    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public async Task<PagedResponse<NgoResponse>> Ngos(PageQuery page, bool admin, CancellationToken ct)
    {
        var query = db.Ngos.AsNoTracking().Where(x => admin || x.IsActive);
        if (!string.IsNullOrWhiteSpace(page.Search)) query = query.Where(x => x.Name.Contains(page.Search.Trim()));
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Id).Skip((page.Page - 1) * page.PageSize).Take(page.PageSize)
            .Select(NgoProjection).ToListAsync(ct);
        return new(items, total, page.Page, page.PageSize);
    }

    public async Task<NgoResponse> NgoBySlug(string slug, CancellationToken ct) =>
        await db.Ngos.AsNoTracking().Where(x => x.Slug == slug && x.IsActive).Select(NgoProjection).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Organization not found.");
    public async Task<NgoResponse> NgoById(int id, CancellationToken ct) =>
        await db.Ngos.AsNoTracking().Where(x => x.Id == id).Select(NgoProjection).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Organization not found.");

    public async Task<NgoResponse> SaveNgo(int? id, NgoRequest request, CancellationToken ct)
    {
        var row = id is null ? new Ngo { CreatedAtUtc = clock.GetUtcNow().UtcDateTime }
            : await db.Ngos.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ApiProblemException(404, "Organization not found.");
        if (await db.Ngos.AnyAsync(x => x.Slug == request.Slug && x.Id != row.Id, ct))
            throw new ApiProblemException(409, "This organization URL is already in use.");
        row.Name = request.Name.Trim(); row.Slug = request.Slug; row.Description = Optional(request.Description);
        row.LogoUrl = Optional(request.LogoUrl); row.Email = Optional(request.Email); row.Phone = Optional(request.Phone);
        row.Address = Optional(request.Address); row.WebsiteUrl = Optional(request.WebsiteUrl); row.IsActive = request.IsActive;
        if (id is null) db.Ngos.Add(row); else row.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        return await NgoById(row.Id, ct);
    }

    public async Task HideNgo(int id, CancellationToken ct)
    {
        var row = await db.Ngos.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ApiProblemException(404, "Organization not found.");
        row.IsActive = false; row.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
    }

    public async Task<PagedResponse<CauseResponse>> Causes(PageQuery page, bool admin, CancellationToken ct)
    {
        var query = db.Causes.AsNoTracking().Where(x => admin || x.IsActive);
        if (!string.IsNullOrWhiteSpace(page.Search)) query = query.Where(x => x.Name.Contains(page.Search.Trim()));
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
            .Skip((page.Page - 1) * page.PageSize).Take(page.PageSize).Select(CauseProjection).ToListAsync(ct);
        return new(items, total, page.Page, page.PageSize);
    }

    public async Task<CauseResponse> CauseBySlug(string slug, CancellationToken ct) =>
        await db.Causes.AsNoTracking().Where(x => x.Slug == slug && x.IsActive).Select(CauseProjection).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Cause not found.");
    public async Task<CauseResponse> CauseById(int id, CancellationToken ct) =>
        await db.Causes.AsNoTracking().Where(x => x.Id == id).Select(CauseProjection).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Cause not found.");

    public async Task<CauseResponse> SaveCause(int? id, CauseRequest request, CancellationToken ct)
    {
        var row = id is null ? new Cause { CreatedAtUtc = clock.GetUtcNow().UtcDateTime }
            : await db.Causes.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ApiProblemException(404, "Cause not found.");
        if (await db.Causes.AnyAsync(x => x.Slug == request.Slug && x.Id != row.Id, ct))
            throw new ApiProblemException(409, "This cause URL is already in use.");
        row.Name = request.Name.Trim(); row.Slug = request.Slug; row.Description = Optional(request.Description);
        row.ImageUrl = Optional(request.ImageUrl); row.DisplayOrder = request.DisplayOrder; row.IsActive = request.IsActive;
        if (id is null) db.Causes.Add(row); else row.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        return await CauseById(row.Id, ct);
    }

    public async Task HideCause(int id, CancellationToken ct)
    {
        var row = await db.Causes.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ApiProblemException(404, "Cause not found.");
        row.IsActive = false; row.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
    }

    public async Task<PagedResponse<NgoProgrammeResponse>> Programmes(string ngoSlug, PageQuery page, CancellationToken ct)
    {
        var ngo = await NgoBySlug(ngoSlug, ct);
        var query = db.Programmes.AsNoTracking().Where(x => x.NgoId == ngo.Id && x.Cause.IsActive &&
            (x.Status == ProgrammeStatus.Upcoming || x.Status == ProgrammeStatus.Ongoing || x.Status == ProgrammeStatus.Completed));
        var total = await query.CountAsync(ct);
        var rows = await query.OrderBy(x => x.StartsAtUtc).ThenBy(x => x.Id)
            .Skip((page.Page - 1) * page.PageSize).Take(page.PageSize)
            .Select(x => new { x.Id, x.Title, x.Slug, CauseName = x.Cause.Name, x.StartsAtUtc, x.EndsAtUtc, x.Status }).ToListAsync(ct);
        return new(rows.Select(x => new NgoProgrammeResponse(x.Id, x.Title, x.Slug, x.CauseName,
            x.StartsAtUtc, x.EndsAtUtc, x.Status.ToString())).ToList(), total, page.Page, page.PageSize);
    }
}
