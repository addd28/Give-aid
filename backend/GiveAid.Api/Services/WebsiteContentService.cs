using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class WebsiteContentService(GiveAidDbContext db, TimeProvider clock)
{
    public async Task<PagedResponse<PageSummary>> Pages(PageQuery query, bool admin, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var rows = db.ContentPages.AsNoTracking().Where(x => admin || x.IsPublished && x.PublishedAtUtc != null && x.PublishedAtUtc <= now);
        if (!string.IsNullOrWhiteSpace(query.Search)) rows = rows.Where(x => x.Title.Contains(query.Search.Trim()) || x.Slug.Contains(query.Search.Trim()));
        var total = await rows.CountAsync(ct);
        var items = await rows.OrderBy(x => x.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(x => new PageSummary(x.Id, x.Slug, x.Title, x.IsPublished, x.PublishedAtUtc, Convert.ToBase64String(x.RowVersion))).ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }
    private static IQueryable<ContentPageResponse> ProjectPages(IQueryable<ContentPage> rows) => rows.Select(x =>
        new ContentPageResponse(x.Id, x.Slug, x.Title, x.Body, x.IsPublished, x.PublishedAtUtc, Convert.ToBase64String(x.RowVersion)));
    public async Task<ContentPageResponse> PublicPage(string slug, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return await ProjectPages(db.ContentPages.AsNoTracking().Where(x => x.Slug == slug && x.IsPublished && x.PublishedAtUtc != null && x.PublishedAtUtc <= now))
            .SingleOrDefaultAsync(ct) ?? throw new ApiProblemException(404, "This page has not been published or does not exist.");
    }
    public async Task<ContentPageResponse> Page(int id, CancellationToken ct) =>
        await ProjectPages(db.ContentPages.AsNoTracking().Where(x => x.Id == id)).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Page not found.");
    public async Task<ContentPageResponse> SavePage(int? id, ContentPageRequest request, int authorId, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var row = id is null ? new ContentPage { CreatedAtUtc = now } : await db.ContentPages.SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiProblemException(404, "Page not found.");
        if (id is not null) { ConcurrencyVersion.Apply(db, row, request.RowVersion); row.UpdatedAtUtc = now; }
        if (await db.ContentPages.AnyAsync(x => x.Slug == request.Slug && x.Id != row.Id, ct))
            throw new ApiProblemException(409, "This page URL is already in use.");
        row.Slug = request.Slug; row.Title = request.Title.Trim(); row.Body = request.Body.Trim(); row.UpdatedByUserId = authorId;
        row.PublishedAtUtc = request.IsPublished ? row.PublishedAtUtc ?? now : null; row.IsPublished = request.IsPublished;
        if (id is null) db.ContentPages.Add(row);
        await db.SaveChangesAsync(ct); return await Page(row.Id, ct);
    }
    public async Task UnpublishPage(int id, VersionRequest request, CancellationToken ct)
    {
        var row = await db.ContentPages.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ApiProblemException(404, "Page not found.");
        ConcurrencyVersion.Apply(db, row, request.RowVersion); row.IsPublished = false; row.PublishedAtUtc = null;
        row.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime; await db.SaveChangesAsync(ct);
    }

    private static IQueryable<PartnerResponse> ProjectPartners(IQueryable<Partner> rows) => rows.Select(x =>
        new PartnerResponse(x.Id, x.Name, x.LogoUrl, x.WebsiteUrl, x.Description, x.DisplayOrder, x.IsActive, x.ContactEmail));
    public async Task<PagedResponse<PartnerResponse>> Partners(PageQuery query, bool admin, CancellationToken ct)
    {
        var rows = db.Partners.AsNoTracking().Where(x => admin || x.IsActive);
        if (!string.IsNullOrWhiteSpace(query.Search)) rows = rows.Where(x => x.Name.Contains(query.Search.Trim()));
        var total = await rows.CountAsync(ct);
        var items = await ProjectPartners(rows.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)).ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }
    public async Task<PartnerResponse> Partner(int id, CancellationToken ct) =>
        await ProjectPartners(db.Partners.AsNoTracking().Where(x => x.Id == id)).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Partner not found.");
    public async Task<PartnerResponse> SavePartner(int? id, PartnerRequest request, CancellationToken ct)
    {
        var row = id is null ? new Partner { CreatedAtUtc = clock.GetUtcNow().UtcDateTime }
            : await db.Partners.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ApiProblemException(404, "Partner not found.");
        row.Name = request.Name.Trim(); row.LogoUrl = Optional(request.LogoUrl); row.WebsiteUrl = Optional(request.WebsiteUrl);
        row.Description = Optional(request.Description); row.DisplayOrder = request.DisplayOrder; row.IsActive = request.IsActive;
        row.ContactEmail = Optional(request.ContactEmail);
        if (id is null) db.Partners.Add(row); else row.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct); return await Partner(row.Id, ct);
    }
    public async Task HidePartner(int id, CancellationToken ct)
    {
        var row = await db.Partners.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ApiProblemException(404, "Partner not found.");
        row.IsActive = false; row.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime; await db.SaveChangesAsync(ct);
    }

    private static IQueryable<TeamMemberResponse> ProjectTeam(IQueryable<TeamMember> rows) => rows.Select(x =>
        new TeamMemberResponse(x.Id, x.FullName, x.Position, x.Bio, x.PhotoUrl, x.DisplayOrder, x.IsActive));
    public async Task<PagedResponse<TeamMemberResponse>> Team(PageQuery query, bool admin, CancellationToken ct)
    {
        var rows = db.TeamMembers.AsNoTracking().Where(x => admin || x.IsActive);
        if (!string.IsNullOrWhiteSpace(query.Search)) rows = rows.Where(x => x.FullName.Contains(query.Search.Trim()));
        var total = await rows.CountAsync(ct);
        var items = await ProjectTeam(rows.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)).ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }
    public async Task<TeamMemberResponse> Member(int id, CancellationToken ct) =>
        await ProjectTeam(db.TeamMembers.AsNoTracking().Where(x => x.Id == id)).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Team member not found.");
    public async Task<TeamMemberResponse> SaveMember(int? id, TeamMemberRequest request, CancellationToken ct)
    {
        var row = id is null ? new TeamMember { CreatedAtUtc = clock.GetUtcNow().UtcDateTime }
            : await db.TeamMembers.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ApiProblemException(404, "Team member not found.");
        row.FullName = request.FullName.Trim(); row.Position = request.Position.Trim(); row.Bio = Optional(request.Bio);
        row.PhotoUrl = Optional(request.PhotoUrl); row.DisplayOrder = request.DisplayOrder; row.IsActive = request.IsActive;
        if (id is null) db.TeamMembers.Add(row); else row.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct); return await Member(row.Id, ct);
    }
    public async Task HideMember(int id, CancellationToken ct)
    {
        var row = await db.TeamMembers.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ApiProblemException(404, "Team member not found.");
        row.IsActive = false; row.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime; await db.SaveChangesAsync(ct);
    }

    public async Task<SiteSettingsResponse> Settings(CancellationToken ct) =>
        await db.SiteSettings.AsNoTracking().Where(x => x.Id == 1).Select(x => new SiteSettingsResponse(x.SiteName, x.LogoUrl,
            x.ContactEmail, x.Phone, x.Address, x.ContactContent, x.DefaultCurrency, Convert.ToBase64String(x.RowVersion))).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Contact details have not been published yet.");
    public async Task<SiteSettingsResponse> SaveSettings(SiteSettingsRequest request, CancellationToken ct)
    {
        var row = await db.SiteSettings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (row is null) { row = new SiteSetting(); db.SiteSettings.Add(row); }
        else ConcurrencyVersion.Apply(db, row, request.RowVersion);
        row.SiteName = request.SiteName.Trim(); row.LogoUrl = Optional(request.LogoUrl); row.ContactEmail = request.ContactEmail.Trim();
        row.Phone = Optional(request.Phone); row.Address = Optional(request.Address); row.ContactContent = Optional(request.ContactContent);
        row.DefaultCurrency = request.DefaultCurrency; row.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct); return await Settings(ct);
    }
    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
