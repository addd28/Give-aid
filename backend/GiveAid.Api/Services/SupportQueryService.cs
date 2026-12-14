using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class SupportQueryService(GiveAidDbContext db, TimeProvider clock)
{
    private IQueryable<QueryResponse> Project(IQueryable<SupportQuery> rows, bool summary = false) => rows.Select(x =>
        new QueryResponse(x.Id, x.UserId, x.User.FullName, x.Subject, summary ? x.Content.Substring(0, 240) : x.Content,
            x.Status.ToString(), x.CreatedAtUtc, x.UpdatedAtUtc, Convert.ToBase64String(x.RowVersion),
            summary ? db.QueryReplies.Where(r => r.QueryId == x.Id).OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id)
                .Select(r => r.Content.Substring(0, 160)).FirstOrDefault() : null,
            summary ? db.QueryReplies.Where(r => r.QueryId == x.Id).OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id)
                .Select(r => (DateTime?)r.CreatedAtUtc).FirstOrDefault() : null,
            summary ? db.QueryReplies.Where(r => r.QueryId == x.Id).OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id)
                .Select(r => (bool?)(r.SenderUser.Role == UserRole.Admin)).FirstOrDefault() : null));
    public async Task<PagedResponse<QueryResponse>> List(SupportQueryFilter query, int? owner, CancellationToken ct)
    {
        var rows = db.SupportQueries.AsNoTracking().Where(x => owner == null || x.UserId == owner);
        if (query.Status is {} status) { var code = Enum.Parse<SupportQueryStatus>(status); rows = rows.Where(x => x.Status == code); }
        if (!string.IsNullOrWhiteSpace(query.Search)) {
            var term = query.Search.Trim();
            rows = rows.Where(x => x.Subject.Contains(term) || owner == null && x.User.FullName.Contains(term));
        }
        var total = await rows.CountAsync(ct);
        // An administrator's inbox follows conversation activity; member lists keep their existing order.
        var ordered = owner == null ? rows.OrderByDescending(x => x.UpdatedAtUtc ?? x.CreatedAtUtc).ThenByDescending(x => x.Id)
            : rows.OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id);
        return new(await Project(ordered
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize), true).ToListAsync(ct), total, query.Page, query.PageSize);
    }
    public async Task<QueryResponse> Detail(int id, int? owner, CancellationToken ct) =>
        await Project(db.SupportQueries.AsNoTracking().Where(x => x.Id == id && (owner == null || x.UserId == owner))).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Your question was not found.");
    public async Task<QueryResponse> Create(int owner, QueryCreateRequest input, CancellationToken ct)
    {
        var row = new SupportQuery { UserId = owner, Subject = input.Subject.Trim(), Content = input.Content.Trim(), CreatedAtUtc = DonationService.UtcNow(clock) };
        db.SupportQueries.Add(row); await db.SaveChangesAsync(ct); return await Detail(row.Id, owner, ct);
    }
    public async Task<PagedResponse<ReplyResponse>> Replies(int id, int? owner, CommunityQuery query, CancellationToken ct)
    {
        await Detail(id, owner, ct);
        var rows = db.QueryReplies.AsNoTracking().Where(x => x.QueryId == id);
        var total = await rows.CountAsync(ct);
        return new(await rows.OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(x => new ReplyResponse(x.Id, x.QueryId, x.SenderUserId, x.SenderUser.FullName,
                x.SenderUser.Role == UserRole.Admin, x.Content, x.CreatedAtUtc)).ToListAsync(ct), total, query.Page, query.PageSize);
    }
    public async Task<QueryResponse> Reply(int id, int sender, bool admin, QueryReplyRequest input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = await db.SupportQueries.SingleOrDefaultAsync(x => x.Id == id && (admin || x.UserId == sender), ct)
            ?? throw new ApiProblemException(404, "Your question was not found.");
        if (row.Status == SupportQueryStatus.Closed) throw new ApiProblemException(409, "This conversation is closed. Please submit a new question.");
        ConcurrencyVersion.Apply(db, row, input.RowVersion);
        row.Status = admin ? SupportQueryStatus.InProgress : SupportQueryStatus.Open; row.UpdatedAtUtc = DonationService.UtcNow(clock);
        db.Entry(row).Property(x => x.UpdatedAtUtc).IsModified = true;
        db.QueryReplies.Add(new QueryReply { QueryId = id, SenderUserId = sender, Content = input.Content.Trim(), CreatedAtUtc = row.UpdatedAtUtc.Value });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return await Detail(id, admin ? null : sender, ct);
    }
    public async Task<QueryResponse> SetStatus(int id, QueryStatusRequest input, CancellationToken ct)
    {
        var row = await db.SupportQueries.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ApiProblemException(404, "Question not found.");
        ConcurrencyVersion.Apply(db, row, input.RowVersion); row.Status = Enum.Parse<SupportQueryStatus>(input.Status);
        row.UpdatedAtUtc = DonationService.UtcNow(clock); db.Entry(row).Property(x => x.UpdatedAtUtc).IsModified = true;
        await db.SaveChangesAsync(ct); return await Detail(id, null, ct);
    }
}
