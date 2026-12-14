using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class RegistrationService(GiveAidDbContext db, TimeProvider clock)
{
    private IQueryable<RegistrationResponse> Project(IQueryable<ProgrammeRegistration> rows, bool includeContact)
    {
        var now = DonationService.UtcNow(clock);
        return rows.Select(x => new RegistrationResponse(x.Id, x.ProgrammeId, x.Programme.Title, x.Programme.Slug,
            x.UserId, x.User.FullName, x.User.Email, x.Message, x.Status.ToString(), x.RegisteredAtUtc,
            x.ReviewedAtUtc, x.ReviewedByUser == null ? null : x.ReviewedByUser.FullName, Convert.ToBase64String(x.RowVersion),
            x.Status == RegistrationStatus.Pending || x.Status == RegistrationStatus.Approved,
            x.Status == RegistrationStatus.Cancelled && x.Programme.Ngo.IsActive && x.Programme.Cause.IsActive &&
            (x.Programme.Status == ProgrammeStatus.Upcoming || x.Programme.Status == ProgrammeStatus.Ongoing) && x.Programme.EndsAtUtc > now,
            includeContact ? x.User.Phone : null));
    }
    private IQueryable<ProgrammeRegistration> Filter(RegistrationQuery query, int? owner)
    {
        var rows = db.ProgrammeRegistrations.AsNoTracking().Where(x => owner == null || x.UserId == owner);
        if (query.ProgrammeId is {} programme) rows = rows.Where(x => x.ProgrammeId == programme);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            rows = rows.Where(x => x.Programme.Title.Contains(search) || x.User.FullName.Contains(search) ||
                owner == null && (x.User.Email.Contains(search) || x.User.Phone != null && x.User.Phone.Contains(search)));
        }
        return rows;
    }
    public async Task<PagedResponse<RegistrationResponse>> List(RegistrationQuery query, int? owner, CancellationToken ct)
    {
        var rows = Filter(query, owner);
        if (query.Status is {} status) { var code = Enum.Parse<RegistrationStatus>(status); rows = rows.Where(x => x.Status == code); }
        var total = await rows.CountAsync(ct);
        var items = await Project(rows.OrderByDescending(x => x.RegisteredAtUtc).ThenByDescending(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize), owner == null).ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }
    public async Task<AdminRegistrationPageResponse> AdminList(RegistrationQuery query, CancellationToken ct)
    {
        // Totals cover the selected campaign/search, before status filtering or pagination.
        var groups = await Filter(query, null).GroupBy(x => x.Status)
            .Select(x => new { Status = x.Key, Count = x.Count() }).ToListAsync(ct);
        int Count(RegistrationStatus status) => groups.Where(x => x.Status == status).Sum(x => x.Count);
        var summary = new RegistrationSummary(groups.Sum(x => x.Count), Count(RegistrationStatus.Pending),
            Count(RegistrationStatus.Approved), Count(RegistrationStatus.Rejected), Count(RegistrationStatus.Cancelled));
        var page = await List(query, null, ct);
        return new(page.Items, page.TotalCount, page.Page, page.PageSize, summary);
    }
    public async Task<RegistrationResponse> Detail(int id, int? owner, CancellationToken ct) =>
        await Project(db.ProgrammeRegistrations.AsNoTracking().Where(x => x.Id == id && (owner == null || x.UserId == owner)), owner == null).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Your registration was not found.");
    public async Task<(RegistrationResponse Row, bool Created)> Register(int owner, RegistrationRequest input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var programme = await db.Programmes.FromSqlInterpolated($"SELECT * FROM dbo.Programmes WITH (UPDLOCK,HOLDLOCK) WHERE Id={input.ProgrammeId}")
            .AsNoTracking().SingleOrDefaultAsync(ct) ?? throw new ApiProblemException(404, "Campaign not found.");
        if (programme.Status is not (ProgrammeStatus.Upcoming or ProgrammeStatus.Ongoing) || programme.EndsAtUtc <= DonationService.UtcNow(clock) ||
            !await ProgrammeService.Visible(db.Programmes).AnyAsync(x => x.Id == programme.Id, ct))
            throw new ApiProblemException(409, "This campaign is no longer accepting registrations.");
        var row = await db.ProgrammeRegistrations.SingleOrDefaultAsync(x => x.ProgrammeId == input.ProgrammeId && x.UserId == owner, ct);
        var created = row is null;
        var message = string.IsNullOrWhiteSpace(input.Message) ? null : input.Message.Trim();
        if (row is null)
        {
            row = new ProgrammeRegistration { ProgrammeId = input.ProgrammeId, UserId = owner, Message = message, RegisteredAtUtc = DonationService.UtcNow(clock) };
            db.ProgrammeRegistrations.Add(row);
        }
        else
        {
            // Repeated clicks with the same pending interest reuse the unique row.
            if (row.Status == RegistrationStatus.Pending && row.Message == message && input.RowVersion is null)
            { await tx.CommitAsync(ct); return (await Detail(row.Id, owner, ct), false); }
            if (row.Status is not (RegistrationStatus.Pending or RegistrationStatus.Cancelled))
                throw new ApiProblemException(409, "This registration has already been reviewed. The decision cannot be overwritten.");
            ConcurrencyVersion.Apply(db, row, input.RowVersion);
            row.Message = message; row.Status = RegistrationStatus.Pending; row.ReviewedAtUtc = null; row.ReviewedByUserId = null;
            row.UpdatedAtUtc = DonationService.UtcNow(clock);
            db.Entry(row).Property(x => x.UpdatedAtUtc).IsModified = true;
        }
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return (await Detail(row.Id, owner, ct), created);
    }
    public async Task<RegistrationResponse> Cancel(int id, int owner, CommunityVersionRequest input, CancellationToken ct)
    {
        var row = await db.ProgrammeRegistrations.SingleOrDefaultAsync(x => x.Id == id && x.UserId == owner, ct)
            ?? throw new ApiProblemException(404, "Your registration was not found.");
        if (row.Status is not (RegistrationStatus.Pending or RegistrationStatus.Approved)) throw new ApiProblemException(409, "This registration cannot be canceled in its current status.");
        ConcurrencyVersion.Apply(db, row, input.RowVersion); row.Status = RegistrationStatus.Cancelled; row.UpdatedAtUtc = DonationService.UtcNow(clock);
        db.Entry(row).Property(x => x.UpdatedAtUtc).IsModified = true;
        await db.SaveChangesAsync(ct); return await Detail(id, owner, ct);
    }
    public async Task<RegistrationResponse> Review(int id, int reviewer, RegistrationReviewRequest input, CancellationToken ct)
    {
        var row = await db.ProgrammeRegistrations.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ApiProblemException(404, "Registration not found.");
        if (row.Status == RegistrationStatus.Cancelled) throw new ApiProblemException(409, "The member has canceled this registration.");
        ConcurrencyVersion.Apply(db, row, input.RowVersion); row.Status = Enum.Parse<RegistrationStatus>(input.Status);
        row.ReviewedByUserId = reviewer; row.ReviewedAtUtc = row.UpdatedAtUtc = DonationService.UtcNow(clock);
        db.Entry(row).Property(x => x.UpdatedAtUtc).IsModified = true;
        await db.SaveChangesAsync(ct); return await Detail(id, null, ct);
    }
}
