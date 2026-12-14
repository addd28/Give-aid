using System.Data;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class ProgrammeService(GiveAidDbContext db, TimeProvider clock)
{
    public static IQueryable<Programme> Visible(IQueryable<Programme> query) => query.Where(x => x.Ngo.IsActive && x.Cause.IsActive &&
        (x.Status == ProgrammeStatus.Upcoming || x.Status == ProgrammeStatus.Ongoing || x.Status == ProgrammeStatus.Completed));

    private IQueryable<Donation> PublishedPaidDonations() => db.Donations.AsNoTracking()
        .Where(d => d.Status == DonationStatus.Paid && !d.IsCampaignSandboxTest);

    private IQueryable<ProgrammeResponse> Project(IQueryable<Programme> query, bool summary)
    {
        var paid = PublishedPaidDonations();
        return query.Select(x => new ProgrammeResponse(
            x.Id, x.NgoId, x.Ngo.Name, x.CauseId, x.Cause.Name, x.Title, x.Slug,
            summary ? (x.Summary ?? x.Description.Substring(0, 240)) : x.Description,
            x.CoverImageUrl, x.Location, x.StartsAtUtc, x.EndsAtUtc, x.Status.ToString(), x.AcceptsDonations,
            x.DonationOpensAtUtc, x.DonationClosesAtUtc, x.TargetAmount, x.Currency,
            paid.Where(d => d.ProgrammeId == x.Id && d.Currency == x.Currency).Sum(d => (decimal?)d.Amount) ?? 0m,
            paid.Where(d => d.ProgrammeId == x.Id && d.Currency == x.Currency && d.UserId != null).Select(d => d.UserId).Distinct().Count(),
            Convert.ToBase64String(x.RowVersion), paid.Count(d => d.ProgrammeId == x.Id && d.Currency == x.Currency), x.Ngo.Slug, x.PaymentRecipientId,
            x.Summary ?? x.Description.Substring(0, 240), summary ? null : x.BodyHtml, x.CollectOnBehalf, summary ? null : x.BudgetPlanJson));
    }

    public async Task<PagedResponse<ProgrammeResponse>> List(ProgrammeQuery query, bool admin, CancellationToken ct,
        int[]? allowedProjects = null, bool sandboxTestingAvailable = false)
    {
        var rows = db.Programmes.AsNoTracking();
        if (!admin) rows = Visible(rows);
        if (allowedProjects != null) rows = rows.Where(x => allowedProjects.Contains(x.Id));
        if (!string.IsNullOrWhiteSpace(query.Search)) rows = rows.Where(x => x.Title.Contains(query.Search.Trim()));
        if (query.NgoId is {} ngoId) rows = rows.Where(x => x.NgoId == ngoId);
        if (query.CauseId is {} causeId) rows = rows.Where(x => x.CauseId == causeId);
        if (query.Status is {} status) { var code = Enum.Parse<ProgrammeStatus>(status); rows = rows.Where(x => x.Status == code); }
        var now = clock.GetUtcNow().UtcDateTime;
        if (!admin && query.AcceptsDonations == true && !sandboxTestingAvailable)
            rows = rows.Where(x => x.AcceptsDonations && x.Currency == "USD" && x.TargetAmount > 0 &&
                x.DonationOpensAtUtc <= now && x.DonationClosesAtUtc > now);
        else if (query.AcceptsDonations is {} accepts && (admin || !accepts || !sandboxTestingAvailable))
            rows = rows.Where(x => x.AcceptsDonations == accepts);
        var total = await rows.CountAsync(ct);
        var paid = PublishedPaidDonations();
        var ordered = query.Sort switch
        {
            "newest" => rows.OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id),
            "ending-soon" => rows.OrderBy(x => (x.DonationClosesAtUtc ?? x.EndsAtUtc) <= now ? 1 : 0)
                .ThenBy(x => x.DonationClosesAtUtc ?? x.EndsAtUtc).ThenBy(x => x.Id),
            "most-funded" => rows.OrderByDescending(x => x.Currency == "USD")
                .ThenByDescending(x => paid.Where(d => d.ProgrammeId == x.Id && d.Currency == "USD")
                    .Sum(d => (decimal?)d.Amount) ?? 0m).ThenBy(x => x.Id),
            _ => rows.OrderBy(x => x.StartsAtUtc).ThenBy(x => x.Id)
        };
        var items = await Project(ordered
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize), true).ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }
    public async Task<ProgrammeResponse> Detail(string slug, CancellationToken ct) =>
        await Project(Visible(db.Programmes.AsNoTracking()).Where(x => x.Slug == slug), false).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Public campaign not found.");

    public async Task<PublicStatisticsResponse> Statistics(CancellationToken ct)
    {
        var visible = Visible(db.Programmes.AsNoTracking());
        // Keep the public total scoped to published campaigns and active general causes.
        var total = await PublishedPaidDonations().Where(d => d.Currency == "USD" &&
            (d.IsGiveAidSupport || d.ProgrammeId != null && visible.Any(p => p.Id == d.ProgrammeId) ||
             d.GeneralCauseId != null && db.Causes.Any(c => c.Id == d.GeneralCauseId && c.IsActive)))
            .SumAsync(d => (decimal?)d.Amount, ct) ?? 0m;
        return new(total, await visible.CountAsync(p => p.Status == ProgrammeStatus.Ongoing, ct),
            await db.Ngos.CountAsync(n => n.IsActive, ct),
            await visible.CountAsync(p => p.Status == ProgrammeStatus.Completed, ct), "USD");
    }

    private async Task<IQueryable<Donation>> PublicDonations(string slug, PublicDonationQuery query, CancellationToken ct)
    {
        var id = await Visible(db.Programmes.AsNoTracking()).Where(p => p.Slug == slug)
            .Select(p => (int?)p.Id).SingleOrDefaultAsync(ct)
            ?? throw new ApiProblemException(404, "Public campaign not found.");
        var rows = PublishedPaidDonations().Where(d => d.ProgrammeId == id && d.Currency == "USD");
        if (query.Anonymous is {} anonymous) rows = rows.Where(d => d.IsAnonymous == anonymous);
        if (query.MinAmount is {} minimum) rows = rows.Where(d => d.Amount >= minimum);
        if (query.MaxAmount is {} maximum) rows = rows.Where(d => d.Amount <= maximum);
        // Public date filters describe UTC calendar days, including the whole final day.
        if (query.FromDate is {} fromDate) { var from = fromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc); rows = rows.Where(d => d.PaidAtUtc >= from); }
        if (query.ToDate is {} toDate && toDate < DateOnly.MaxValue) { var until = toDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc); rows = rows.Where(d => d.PaidAtUtc < until); }
        // Search the public display name only; an anonymous donor's real name must never be searchable.
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            rows = rows.Where(d => (d.IsAnonymous ? "Anonymous Donor" : d.DonorName).Contains(term));
        }
        return rows.OrderByDescending(d => d.PaidAtUtc).ThenByDescending(d => d.Id);
    }

    public async Task<PagedResponse<PublicDonationResponse>> DonationHistory(string slug, PublicDonationQuery query, CancellationToken ct)
    {
        var rows = await PublicDonations(slug, query, ct);
        var total = await rows.CountAsync(ct);
        var items = await rows.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(d => new PublicDonationResponse(d.IsAnonymous ? "Anonymous Donor" : d.DonorName,
                d.IsAnonymous, d.Amount, d.Currency, d.PaidAtUtc)).ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }

    public async Task<string> DonationReport(string slug, PublicDonationQuery query, CancellationToken ct)
    {
        var rows = await PublicDonations(slug, query, ct);
        // Bound the export instead of silently truncating a public financial report.
        if (await rows.CountAsync(ct) > 10000)
            throw new ApiProblemException(400, "Report exceeds 10,000 rows. Narrow the donor filter before exporting.");
        var items = await rows.Select(d => new PublicDonationResponse(d.IsAnonymous ? "Anonymous Donor" : d.DonorName,
            d.IsAnonymous, d.Amount, d.Currency, d.PaidAtUtc)).ToListAsync(ct);
        var csv = new System.Text.StringBuilder("Donor,Anonymous,Amount,Currency,Paid at (UTC)\r\n");
        foreach (var row in items)
            csv.Append(CsvCell(row.DonorName)).Append(',').Append(row.IsAnonymous ? "true" : "false").Append(',')
                .Append(row.Amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).Append(',')
                .Append(row.Currency).Append(',').Append(row.PaidAtUtc?.ToString("O")).Append("\r\n");
        return csv.ToString();
    }

    internal static string CsvCell(string value)
    {
        // Quoting alone does not stop spreadsheet formula injection, including leading whitespace.
        var trimmed = value.TrimStart();
        if (trimmed.Length > 0 && "=+-@".Contains(trimmed[0]) || value.IndexOfAny(['\t', '\r', '\n']) >= 0) value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
    public async Task<ProgrammeResponse> AdminDetail(int id, CancellationToken ct) =>
        await Project(db.Programmes.AsNoTracking().Where(x => x.Id == id), false).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Campaign not found.");

    public async Task<ProgrammeResponse> Save(int? id, ProgrammeRequest request, CancellationToken ct, int? authorId = null)
    {
        // Keep the destination check and the write in one short transaction. HOLDLOCK also
        // protects the donation key range when no donation has been inserted yet.
        await using var transaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var row = id is null ? new Programme { CreatedAtUtc = clock.GetUtcNow().UtcDateTime }
            : await db.Programmes.FromSqlInterpolated($"SELECT * FROM dbo.Programmes WITH (UPDLOCK, HOLDLOCK) WHERE Id = {id.Value}")
                .SingleOrDefaultAsync(ct) ?? throw new ApiProblemException(404, "Campaign not found.");
        if (id is not null)
        {
            ConcurrencyVersion.Apply(db, row, request.RowVersion);
            if ((row.NgoId != request.NgoId || row.CauseId != request.CauseId || row.Currency != request.Currency) &&
                await db.Donations.FromSqlInterpolated($"SELECT * FROM dbo.Donations WITH (UPDLOCK, HOLDLOCK) WHERE ProgrammeId = {row.Id}").AnyAsync(ct))
                throw new ApiProblemException(409, "The NGO or cause cannot be changed after a campaign has received a donation.");
            if (request.Currency != "USD") { row.PaymentRecipientId = null; row.CollectOnBehalf = false; }
        }
        if (!await db.Ngos.AnyAsync(x => x.Id == request.NgoId && (x.IsActive || id != null && x.Id == row.NgoId), ct) ||
            !await db.Causes.AnyAsync(x => x.Id == request.CauseId && (x.IsActive || id != null && x.Id == row.CauseId), ct))
            throw new ApiProblemException(400, "Choose an active NGO and cause.");
        if (await db.Programmes.AnyAsync(x => x.Slug == request.Slug && x.Id != row.Id, ct))
            throw new ApiProblemException(409, "This campaign URL is already in use.");
        if (request.CoverImageUrl?.StartsWith("/api/media/", StringComparison.Ordinal) == true &&
            !await db.GalleryImages.AnyAsync(x => x.ImageUrl == request.CoverImageUrl && x.ProgrammeId == row.Id, ct))
            throw new ApiProblemException(400, "The uploaded cover image must belong to this campaign.");
        row.NgoId = request.NgoId; row.CauseId = request.CauseId; row.Title = request.Title.Trim(); row.Slug = request.Slug;
        row.Description = request.Description.Trim(); row.Location = Optional(request.Location); row.CoverImageUrl = Optional(request.CoverImageUrl);
        if (request.BodyHtml != null)
        {
            if (string.IsNullOrWhiteSpace(request.Summary)) throw new ApiProblemException(400,"Enter an article summary.");
            row.BodyHtml = ArticleContent.Sanitize(request.BodyHtml); row.Summary = request.Summary.Trim();
        }
        else if (request.Summary != null) row.Summary = Optional(request.Summary);
        if (request.BudgetPlanJson != null)
        {
            var normalizedPlan = BudgetPlanCodec.ParseAndNormalize(request.BudgetPlanJson, request.Currency);
            row.BudgetPlanJson = BudgetPlanCodec.Serialize(normalizedPlan);
        }
        row.StartsAtUtc = Milliseconds(request.StartsAtUtc); row.EndsAtUtc = Milliseconds(request.EndsAtUtc); row.Status = Enum.Parse<ProgrammeStatus>(request.Status);
        row.AcceptsDonations = request.AcceptsDonations; row.DonationOpensAtUtc = request.DonationOpensAtUtc is {} opens ? Milliseconds(opens) : null;
        row.DonationClosesAtUtc = request.DonationClosesAtUtc is {} closes ? Milliseconds(closes) : null; row.TargetAmount = request.TargetAmount; row.Currency = request.Currency;
        if (request.Currency == "USD")
        {
            var giveAidRecipientId = await db.PaymentRecipients.AsNoTracking()
                .Where(x => x.IsGiveAid && x.IsApproved).Select(x => (int?)x.Id).SingleOrDefaultAsync(ct);
            if (giveAidRecipientId is {} recipientId) { row.PaymentRecipientId = recipientId; row.CollectOnBehalf = true; }
        }
        if (id is null) db.Programmes.Add(row); else row.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        if (row.BodyHtml != null)
        {
            var urls = ArticleContent.Images(row.BodyHtml);
            var uploads = await db.ArticleImages.FromSqlRaw("SELECT * FROM dbo.ArticleImages WITH (UPDLOCK,HOLDLOCK)")
                .Where(x=>urls.Contains(x.ImageUrl) && x.EditorialPostId == null).OrderBy(x=>x.Id).ToListAsync(ct);
            var galleryUrls = await db.GalleryImages.AsNoTracking().Where(x=>x.ProgrammeId==row.Id && urls.Contains(x.ImageUrl)).Select(x=>x.ImageUrl).ToListAsync(ct);
            if (urls.Any(url=>!galleryUrls.Contains(url) && !uploads.Any(x=>x.ImageUrl==url && (x.ProgrammeId==row.Id || x.ProgrammeId==null && x.UploadedByUserId==authorId))))
                throw new ApiProblemException(400,"This image does not belong to this campaign or to your upload session.");
            foreach (var upload in uploads) upload.ProgrammeId = row.Id;
            await db.SaveChangesAsync(ct);
        }
        if (transaction is not null) await transaction.CommitAsync(ct);
        return await AdminDetail(row.Id, ct);
    }

    public async Task Cancel(int id, VersionRequest request, CancellationToken ct)
    {
        var row = await db.Programmes.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ApiProblemException(404, "Campaign not found.");
        ConcurrencyVersion.Apply(db, row, request.RowVersion);
        row.Status = ProgrammeStatus.Cancelled; row.AcceptsDonations = false; row.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
    }

    public async Task<PagedResponse<ProgrammeUpdateResponse>> Updates(int programmeId, PageQuery query, bool admin, CancellationToken ct)
    {
        if (!await (admin ? db.Programmes : Visible(db.Programmes)).AnyAsync(x => x.Id == programmeId, ct))
            throw new ApiProblemException(404, "Campaign not found.");
        var now = clock.GetUtcNow().UtcDateTime;
        var rows = db.ProgrammeUpdates.AsNoTracking().Where(x => x.ProgrammeId == programmeId &&
            (admin || x.IsPublished && x.PublishedAtUtc != null && x.PublishedAtUtc <= now));
        var count = await rows.CountAsync(ct);
        var items = await ProjectUpdates(rows.OrderByDescending(x => x.PublishedAtUtc ?? x.CreatedAtUtc).ThenByDescending(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)).ToListAsync(ct);
        return new(items, count, query.Page, query.PageSize);
    }
    public async Task<ProgrammeUpdateResponse> PublicUpdateDetail(string slug, int id, CancellationToken ct)
    {
        var programme = await Detail(slug, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        return await ProjectUpdates(db.ProgrammeUpdates.AsNoTracking().Where(x => x.ProgrammeId == programme.Id && x.Id == id &&
            x.IsPublished && x.PublishedAtUtc != null && x.PublishedAtUtc <= now)).SingleOrDefaultAsync(ct)
            ?? throw new ApiProblemException(404, "Update not found.");
    }
    private static IQueryable<ProgrammeUpdateResponse> ProjectUpdates(IQueryable<ProgrammeUpdate> query) => query.Select(x => new ProgrammeUpdateResponse(
        x.Id, x.ProgrammeId, x.Title, x.Content, x.UpdateType.ToString(), x.IsPublished, x.PublishedAtUtc, x.CreatedAtUtc, Convert.ToBase64String(x.RowVersion)));
    public async Task<ProgrammeUpdateResponse> UpdateDetail(int programmeId, int id, CancellationToken ct) =>
        await ProjectUpdates(db.ProgrammeUpdates.AsNoTracking().Where(x => x.ProgrammeId == programmeId && x.Id == id)).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Update not found.");
    public async Task<ProgrammeUpdateResponse> SaveUpdate(int programmeId, int? id, ProgrammeUpdateRequest request, int authorId, CancellationToken ct)
    {
        if (!await db.Programmes.AnyAsync(x => x.Id == programmeId, ct)) throw new ApiProblemException(404, "Campaign not found.");
        var now = clock.GetUtcNow().UtcDateTime;
        var row = id is null ? new ProgrammeUpdate { ProgrammeId = programmeId, CreatedByUserId = authorId, CreatedAtUtc = now }
            : await db.ProgrammeUpdates.SingleOrDefaultAsync(x => x.Id == id && x.ProgrammeId == programmeId, ct)
                ?? throw new ApiProblemException(404, "This campaign update was not found.");
        if (id is not null) { ConcurrencyVersion.Apply(db, row, request.RowVersion); row.UpdatedAtUtc = now; }
        row.Title = request.Title.Trim(); row.Content = request.Content.Trim(); row.UpdateType = Enum.Parse<ProgrammeUpdateType>(request.UpdateType);
        row.PublishedAtUtc = request.IsPublished ? row.PublishedAtUtc ?? now : null; row.IsPublished = request.IsPublished;
        if (id is null) db.ProgrammeUpdates.Add(row);
        await db.SaveChangesAsync(ct); return await UpdateDetail(programmeId, row.Id, ct);
    }
    public async Task UnpublishUpdate(int programmeId, int id, VersionRequest request, CancellationToken ct)
    {
        var row = await db.ProgrammeUpdates.SingleOrDefaultAsync(x => x.Id == id && x.ProgrammeId == programmeId, ct)
            ?? throw new ApiProblemException(404, "Update not found.");
        ConcurrencyVersion.Apply(db, row, request.RowVersion); row.IsPublished = false; row.PublishedAtUtc = null;
        row.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime; await db.SaveChangesAsync(ct);
    }
    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static DateTime Milliseconds(DateTime value) => new(value.Ticks / TimeSpan.TicksPerMillisecond * TimeSpan.TicksPerMillisecond, DateTimeKind.Utc);
}
