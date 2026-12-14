using System.Text.Json;
using System.Globalization;
using AngleSharp.Html.Parser;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class EditorialService(GiveAidDbContext db, ProjectAdminAccess access, TimeProvider clock)
{
    private IQueryable<EditorialPost> Published => db.EditorialPosts.Where(x => x.PublishedJson != null &&
        (x.ProgrammeId == null || ProgrammeService.Visible(db.Programmes).Any(p => p.Id == x.ProgrammeId)));

    public async Task<PagedResponse<PostResponse>> List(bool admin, int? project, string? kind, string? search, PageQuery page, string? status, CancellationToken ct)
    {
        var query = (admin ? db.EditorialPosts : Published).AsNoTracking();
        if (admin && await access.Projects(ProjectPermission.Content | ProjectPermission.Recruitment, ct) is {} ids)
        {
            var content = await access.Projects(ProjectPermission.Content, ct) ?? [];
            var recruitment = await access.Projects(ProjectPermission.Recruitment, ct) ?? [];
            query = query.Where(x => x.ProgrammeId != null && ids.Contains(x.ProgrammeId.Value) &&
                (x.Kind == "VolunteerOpening" ? recruitment.Contains(x.ProgrammeId.Value) : content.Contains(x.ProgrammeId.Value)));
        }
        if (project != null) query = query.Where(x => x.ProgrammeId == project);
        if (!string.IsNullOrWhiteSpace(kind)) query = query.Where(x => x.Kind == kind);
        if (!string.IsNullOrWhiteSpace(search)) query = admin ? query.Where(x => x.DraftJson.Contains(search.Trim())) : query.Where(x => x.PublishedTitle.Contains(search.Trim()));
        if (admin && status == "Draft") query = query.Where(x => x.HasUnpublishedChanges);
        if (admin && status == "Published") query = query.Where(x => x.PublishedJson != null);
        var count = await query.CountAsync(ct);
        var rows = await Project(query.OrderByDescending(x => admin ? x.UpdatedAtUtc : x.PublishedAtUtc).ThenByDescending(x => x.Id)
            .Skip((page.Page - 1) * page.PageSize).Take(page.PageSize), ct);
        return new(await ToResponses(rows, admin, ct), count, page.Page, page.PageSize);
    }

    public async Task<PostResponse> Get(int id, bool admin, CancellationToken ct)
    {
        var rows = await Project((admin ? db.EditorialPosts : Published).AsNoTracking().Where(x => x.Id == id), ct);
        var record = rows.SingleOrDefault() ?? throw new ApiProblemException(404, "Post not found.");
        if (admin) await access.Require(record.Row.ProgrammeId, Permission(record.Row.Kind), ct);
        return (await ToResponses([record], admin, ct))[0];
    }

    public async Task<PostResponse> Save(int? id, PostRequest input, CancellationToken ct)
    {
        await access.Require(input.ProgrammeId, Permission(input.Kind), ct);
        if (input.Kind != "Article" && input.ProgrammeId == null) throw new ApiProblemException(400, "Choose a project for this post.");
        if (input.ProgrammeId is {} project && !await db.Programmes.AnyAsync(x => x.Id == project, ct))
            throw new ApiProblemException(400, "The selected project does not exist.");
        if (input.Publish && input.Kind == "VolunteerOpening" && (input.Openings == null || input.Deadline == null ||
            input.Deadline.Value.Offset != TimeSpan.FromHours(7) || string.IsNullOrWhiteSpace(input.Requirements) ||
            string.IsNullOrWhiteSpace(input.Location) || string.IsNullOrWhiteSpace(input.TimeCommitment)))
            throw new ApiProblemException(400, "Add openings, requirements, time commitment, location, and a Vietnam-time deadline.");

        var body = ArticleContent.Sanitize(input.BodyHtml);
        var images = ArticleContent.Images(body).ToList();
        // A rich editor's empty paragraph is HTML, but does not make a publishable article.
        // Check sanitized content so removed executable markup cannot satisfy this requirement.
        var title = input.Title.Trim();
        var summary = input.Summary.Trim();
        if (input.Publish && (title.Length == 0 || summary.Length == 0 || images.Count == 0 && !HasArticleText(body)))
            throw new ApiProblemException(400, "Add a title, summary, and body before publishing.");
        if (!string.IsNullOrWhiteSpace(input.CoverImageUrl)) images.Add(input.CoverImageUrl);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = id is null ? new EditorialPost { Kind = input.Kind, ProgrammeId = input.ProgrammeId } :
            await db.EditorialPosts.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ApiProblemException(404, "Post not found.");
        if (id != null)
        {
            await access.Require(row.ProgrammeId, Permission(row.Kind), ct);
            ConcurrencyVersion.Apply(db, row, input.RowVersion);
            if (row.Kind != input.Kind || row.ProgrammeId != input.ProgrammeId)
                throw new ApiProblemException(409, "The post type and project are fixed once a draft has been saved.");
        }
        var uploadRows = await db.ArticleImages.FromSqlRaw("SELECT * FROM dbo.ArticleImages WITH (UPDLOCK,HOLDLOCK)")
            .Where(x => images.Contains(x.ImageUrl) && x.ProgrammeId == null &&
                (id != null && x.EditorialPostId == id || x.EditorialPostId == null && x.UploadedByUserId == access.UserId)).ToListAsync(ct);
        if (images.Except(uploadRows.Select(x => x.ImageUrl), StringComparer.Ordinal).Any())
            throw new ApiProblemException(400, "Upload an image for this post before using it.");

        var partnerIds = (input.PartnerIds ?? []).Where(pid => pid > 0).Distinct().Take(20).ToList();
        if (partnerIds.Count > 0)
        {
            var foundCount = await db.Partners.CountAsync(x => partnerIds.Contains(x.Id), ct);
            if (foundCount != partnerIds.Count)
                throw new ApiProblemException(400, "One or more selected partners do not exist.");
        }

        var normalizedBudgetPlan = BudgetPlanCodec.Normalize(input.BudgetPlan, "USD");
        var content = new PostContent(title, summary, body, input.CoverImageUrl,
            input.Openings, input.Requirements.Trim(), input.Location.Trim(), input.TimeCommitment.Trim(), input.Benefits.Trim(), input.Deadline,
            partnerIds.Count > 0 ? partnerIds : null, normalizedBudgetPlan);
        var now = DonationService.UtcNow(clock);
        row.DraftJson = JsonSerializer.Serialize(content);
        row.UpdatedAtUtc = now;
        row.HasUnpublishedChanges = !input.Publish;
        if (id is null) db.EditorialPosts.Add(row);
        if (input.Publish)
        {
            if (row.Kind == "VolunteerOpening")
            {
                var opening = row.OpeningId is {} openingId
                    ? await db.VolunteerOpportunities.FromSqlInterpolated($"SELECT * FROM dbo.VolunteerOpportunities WITH (UPDLOCK,HOLDLOCK) WHERE Id={openingId}").SingleAsync(ct)
                    : new VolunteerOpportunity { ProgrammeId = row.ProgrammeId, Status = "Published" };
                if (row.OpeningId == null && content.Deadline!.Value <= clock.GetUtcNow())
                    throw new ApiProblemException(400, "The application deadline must be in the future when publishing a new opening.");
                if (row.OpeningId != null && opening.Status == "Published" && opening.DeadlineUtc <= now) opening.Status = "Closed";
                opening.Title = content.Title;
                opening.Description = content.Summary;
                opening.Requirements = content.Requirements;
                opening.Location = content.Location;
                opening.TimeCommitment = content.TimeCommitment;
                opening.DeadlineUtc = content.Deadline!.Value.UtcDateTime;
                opening.UpdatedAtUtc = now;
                opening.UpdatedByUserId = access.UserId;
                if (row.OpeningId == null) db.VolunteerOpportunities.Add(opening);
                await db.SaveChangesAsync(ct);
                row.OpeningId = opening.Id;
            }
            row.PublishedJson = row.DraftJson;
            row.PublishedTitle = content.Title;
            row.PublishedAtUtc ??= now;
        }
        await db.SaveChangesAsync(ct);
        foreach (var upload in uploadRows) upload.EditorialPostId = row.Id;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await Get(row.Id, true, ct);
    }

    public async Task Close(int id, VersionRequest request, CancellationToken ct)
    {
        var row = await db.EditorialPosts.FirstOrDefaultAsync(x => x.Id == id && x.OpeningId != null, ct) ?? throw new ApiProblemException(404, "Recruitment post not found.");
        await access.Require(row.ProgrammeId, ProjectPermission.Recruitment, ct);
        ConcurrencyVersion.Apply(db, row, request.RowVersion);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var opening = await db.VolunteerOpportunities.FromSqlInterpolated($"SELECT * FROM dbo.VolunteerOpportunities WITH (UPDLOCK,HOLDLOCK) WHERE Id={row.OpeningId}").SingleAsync(ct);
        opening.Status = "Closed";
        opening.UpdatedAtUtc = row.UpdatedAtUtc = DonationService.UtcNow(clock);
        opening.UpdatedByUserId = access.UserId;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<PostResponse?> Opening(int id, CancellationToken ct)
    {
        var rows = await Project(Published.AsNoTracking().Where(x => x.OpeningId == id), ct);
        return rows.Count == 0 ? null : (await ToResponses([rows[0]], false, ct))[0];
    }

    private sealed record Projected(EditorialPost Row, string? Title, string? Slug, string? Status, DateTime? Deadline);
    private Task<List<Projected>> Project(IQueryable<EditorialPost> rows, CancellationToken ct) => (from row in rows
        join p in db.Programmes on row.ProgrammeId equals p.Id into projects from project in projects.DefaultIfEmpty()
        join o in db.VolunteerOpportunities on row.OpeningId equals o.Id into openings from opening in openings.DefaultIfEmpty()
        select new Projected(row, project.Title, project.Slug, opening.Status, (DateTime?)opening.DeadlineUtc)).ToListAsync(ct);

    private async Task<List<PostResponse>> ToResponses(List<Projected> items, bool admin, CancellationToken ct)
    {
        var parsed = items.Select(item => (Item: item, Content: JsonSerializer.Deserialize<PostContent>((admin ? item.Row.DraftJson : item.Row.PublishedJson)!)!)).ToList();
        var partnerIds = parsed.SelectMany(x => x.Content.PartnerIds ?? []).Distinct().ToList();
        var partnerMap = partnerIds.Count == 0
            ? new Dictionary<int, PostPartnerResponse>()
            : await db.Partners.AsNoTracking()
                .Where(p => partnerIds.Contains(p.Id) && (admin || p.IsActive))
                .ToDictionaryAsync(p => p.Id, p => new PostPartnerResponse(p.Id, p.Name, p.LogoUrl, p.WebsiteUrl, p.Description), ct);

        return parsed.Select(entry =>
        {
            var item = entry.Item;
            var content = entry.Content;
            var partners = (content.PartnerIds ?? [])
                .Where(partnerMap.ContainsKey)
                .Select(pid => partnerMap[pid])
                .ToList();
            return new PostResponse(item.Row.Id, item.Row.ProgrammeId, item.Title, item.Slug, item.Row.Kind,
                content,
                item.Row.OpeningId is {} id ? $"/volunteers/{id}" : $"/posts/{item.Row.Id}", item.Row.OpeningId,
                item.Status == "Published" && item.Deadline > clock.GetUtcNow().UtcDateTime, item.Row.PublishedAtUtc,
                admin && item.Row.HasUnpublishedChanges, admin ? Convert.ToBase64String(item.Row.RowVersion) : null,
                partners.Count > 0 ? partners : null);
        }).ToList();
    }

    private static ProjectPermission Permission(string kind) => kind == "VolunteerOpening" ? ProjectPermission.Recruitment : ProjectPermission.Content;

    private static bool HasArticleText(string html)
    {
        var text = new HtmlParser().ParseDocument(html).Body?.TextContent ?? "";
        return text.Any(character => !char.IsWhiteSpace(character) && !char.IsControl(character) &&
            char.GetUnicodeCategory(character) != UnicodeCategory.Format);
    }
}
