using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class VolunteerService(GiveAidDbContext db, TimeProvider clock, PrivateDocuments documents, InterviewNotifications notifications, ProjectAdminAccess access, IConfiguration configuration)
{
    private DateTime Now => DonationService.UtcNow(clock);
    private IQueryable<VolunteerOpportunity> Visible => db.VolunteerOpportunities.Where(x => x.Status != "Draft" && (x.ProgrammeId == null || ProgrammeService.Visible(db.Programmes).Any(p => p.Id == x.ProgrammeId)));
    private IQueryable<OpportunityResponse> Project(IQueryable<VolunteerOpportunity> q, bool admin) => q.Select(x => new OpportunityResponse(x.Id, x.Title, x.Description, x.Requirements,
        x.Location, x.TimeCommitment, x.DeadlineUtc, x.ProgrammeId, x.Status, x.Status == "Published" && x.DeadlineUtc > Now, admin ? Convert.ToBase64String(x.RowVersion) : null));
    public async Task<PagedResponse<OpportunityResponse>> Opportunities(PageQuery q, bool admin, string? search, string? status, CancellationToken ct, int? programmeId = null)
    {
        var rows = (admin ? db.VolunteerOpportunities : Visible).AsNoTracking();
        if (admin && await access.Projects(ProjectPermission.Recruitment, ct) is {} ids)
            rows = rows.Where(x => x.ProgrammeId != null && ids.Contains(x.ProgrammeId.Value));
        if (programmeId != null) rows = rows.Where(x => x.ProgrammeId == programmeId);
        if (!string.IsNullOrWhiteSpace(search)) rows = rows.Where(x => x.Title.Contains(search.Trim()));
        if (!string.IsNullOrWhiteSpace(status)) rows = rows.Where(x => x.Status == status);
        return new(await Project(rows.OrderByDescending(x => x.UpdatedAtUtc).ThenByDescending(x => x.Id).Skip((q.Page-1)*q.PageSize).Take(q.PageSize), admin).ToListAsync(ct), await rows.CountAsync(ct), q.Page, q.PageSize);
    }
    public async Task<OpportunityResponse> Opportunity(int id, bool admin, CancellationToken ct)
    {
        var item = await Project((admin ? db.VolunteerOpportunities : Visible).AsNoTracking().Where(x => x.Id == id), admin).SingleOrDefaultAsync(ct)
            ?? throw new ApiProblemException(404, "Opportunity not found.");
        if (admin) await access.Require(item.ProgrammeId, ProjectPermission.Recruitment, ct);
        return item;
    }
    public async Task<OpportunityResponse> SaveOpportunity(int? id, OpportunityRequest input, int author, CancellationToken ct)
    {
        await access.Require(input.ProgrammeId, ProjectPermission.Recruitment, ct);
        if (input.DeadlineUtc.Kind != DateTimeKind.Utc || input.DeadlineUtc.Year < 2000 || input.Status == "Published" && input.DeadlineUtc <= Now)
            throw new ApiProblemException(400, "The application deadline must be a valid UTC date in the future when publishing.");
        if (input.ProgrammeId != null && !await db.Programmes.AnyAsync(x => x.Id == input.ProgrammeId, ct)) throw new ApiProblemException(400, "The related campaign does not exist.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = id == null ? new VolunteerOpportunity() : await db.VolunteerOpportunities.FromSqlInterpolated($"SELECT * FROM dbo.VolunteerOpportunities WITH (UPDLOCK,HOLDLOCK) WHERE Id={id}").SingleOrDefaultAsync(ct) ?? throw new ApiProblemException(404, "Volunteer opening not found.");
        if (id != null)
        {
            await access.Require(row.ProgrammeId, ProjectPermission.Recruitment, ct);
            if (await db.EditorialPosts.AnyAsync(x => x.OpeningId == id, ct)) throw new ApiProblemException(409, "Edit this opening in Posts.");
            ConcurrencyVersion.Apply(db, row, input.RowVersion);
        }
        row.Title = input.Title.Trim(); row.Description = input.Description.Trim(); row.Requirements = input.Requirements.Trim(); row.Location = input.Location.Trim(); row.TimeCommitment = input.TimeCommitment.Trim();
        row.DeadlineUtc = input.DeadlineUtc; row.ProgrammeId = input.ProgrammeId; row.Status = input.Status; row.UpdatedByUserId = author; row.UpdatedAtUtc = Now;
        if (id == null) db.Add(row); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return await Opportunity(row.Id, true, ct);
    }
    public async Task<ApplicationResponse> Apply(int opportunity, int user, ApplicationRequest input, CancellationToken ct)
    {
        var key = await documents.Save(input.Cv, true, ct);
        var committed = false;
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var row = await db.VolunteerOpportunities.FromSqlInterpolated($"SELECT * FROM dbo.VolunteerOpportunities WITH (UPDLOCK,HOLDLOCK) WHERE Id={opportunity}").SingleOrDefaultAsync(ct);
            if (row == null || row.Status != "Published" || row.DeadlineUtc <= Now || !await Visible.AnyAsync(x => x.Id == opportunity, ct)) throw new ApiProblemException(409, "This opportunity is closed or its deadline has passed.");
            if (await db.VolunteerApplications.AnyAsync(x => x.OpportunityId == opportunity && x.UserId == user, ct)) throw new ApiProblemException(409, "You have already applied for this opportunity.");
            var application = new VolunteerApplication { OpportunityId = opportunity, UserId = user, FullName = input.FullName.Trim(), Email = input.Email.Trim(), Phone = input.Phone.Trim(),
                Motivation = input.Motivation.Trim(), CvKey = key, CreatedAtUtc = Now, UpdatedAtUtc = Now };
            db.Add(application); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); committed = true; return await Application(application.Id, user, ct);
        }
        catch
        {
            if (!committed)
            {
                // A commit response can be lost. Prefer an orphan file to deleting a CV
                // referenced by a transaction that actually committed.
                try { if (!await db.VolunteerApplications.AsNoTracking().AnyAsync(x => x.CvKey == key, CancellationToken.None)) documents.Delete(key); }
                catch { /* Retain for a later storage audit when SQL is unavailable. */ }
            }
            throw;
        }
    }
    public async Task<PagedResponse<ApplicationResponse>> Applications(int? owner, int? opportunity, string? status, string? search, PageQuery q, CancellationToken ct,
        int? programmeId = null, string? emailStatus = null)
    {
        var rows = db.VolunteerApplications.AsNoTracking().Where(x => owner == null || x.UserId == owner);
        if (owner == null && await access.Projects(ProjectPermission.Recruitment, ct) is {} ids)
            rows = rows.Where(x => x.Opportunity.ProgrammeId != null && ids.Contains(x.Opportunity.ProgrammeId.Value));
        if (opportunity != null) rows = rows.Where(x => x.OpportunityId == opportunity);
        if (programmeId != null) rows = rows.Where(x => x.Opportunity.ProgrammeId == programmeId);
        if (owner == null && emailStatus == "NeedsAction") rows = rows.Where(x => db.InterviewSchedules.Any(s => s.ApplicationId == x.Id &&
            (s.EmailStatus == "Failed" || s.EmailStatus == "NeedsReview")));
        if (!string.IsNullOrWhiteSpace(status)) rows = rows.Where(x => x.Status == status);
        if (!string.IsNullOrWhiteSpace(search)) rows = rows.Where(x => x.FullName.Contains(search.Trim()) || x.Email.Contains(search.Trim()));
        var items = await ProjectApplications(rows.OrderByDescending(x => x.Id).Skip((q.Page-1)*q.PageSize).Take(q.PageSize), owner == null).ToListAsync(ct);
        return new(items, await rows.CountAsync(ct), q.Page, q.PageSize);
    }
    private IQueryable<ApplicationResponse> ProjectApplications(IQueryable<VolunteerApplication> rows, bool admin) =>
        from a in rows
        join schedule in db.InterviewSchedules.AsNoTracking() on a.Id equals schedule.ApplicationId into schedules
        from i in schedules.DefaultIfEmpty()
        select new ApplicationResponse(a.Id,a.OpportunityId,a.Opportunity.Title,a.UserId,a.FullName,a.Email,a.Phone,a.Motivation,a.Status,admin ? a.InternalNotes : null,
            a.CreatedAtUtc,a.UpdatedAtUtc,Convert.ToBase64String(a.RowVersion), i == null ? null : new InterviewResponse(i.Id,i.StartsAtUtc,"Asia/Ho_Chi_Minh (UTC+07:00)",i.Mode,i.Location,
                i.Contact,i.Instructions,i.Revision,i.EmailStatus,admin ? i.EmailError : null,i.SentAtUtc,admin ? Convert.ToBase64String(i.RowVersion) : null,
                i.DurationMinutes,i.IsCancelled));
    public async Task<ApplicationResponse> Application(int id, int? owner, CancellationToken ct)
    {
        if (owner == null) await RequireApplication(id, ct);
        return await ProjectApplications(db.VolunteerApplications.AsNoTracking().Where(x => x.Id == id && (owner == null || x.UserId == owner)),owner == null).SingleOrDefaultAsync(ct)
            ?? throw new ApiProblemException(404,"Application not found.");
    }
    public async Task<(byte[] Bytes, string Type)> Cv(int id, int? owner, CancellationToken ct)
    {
        if (owner == null) await RequireApplication(id, ct);
        var key = await db.VolunteerApplications.Where(x => x.Id == id && (owner == null || x.UserId == owner)).Select(x => x.CvKey).SingleOrDefaultAsync(ct) ?? throw new ApiProblemException(404, "CV not found.");
        return await documents.Read(key, ct);
    }
    public static bool CanTransition(string from, string to) => from == to || (from, to) is ("Submitted", "Screened") or ("Submitted", "Rejected") or ("Screened", "Rejected") or ("InterviewScheduled", "Accepted") or ("InterviewScheduled", "Rejected");
    public async Task Review(int id, ApplicationReviewRequest input, int author, CancellationToken ct)
    {
        await RequireApplication(id, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct); await FinancialLock.Acquire(db, "GiveAid:Application:" + id, ct);
        var row = await db.VolunteerApplications.FindAsync([id], ct) ?? throw new ApiProblemException(404, "Volunteer application not found.");
        ConcurrencyVersion.Apply(db, row, input.RowVersion);
        if (!CanTransition(row.Status, input.Status)) throw new ApiProblemException(409, "This application status transition is not allowed. Screening is not a final selection decision.");
        if (row.Status != input.Status) RecordStatus(id, author, input.Status);
        row.Status = input.Status; row.InternalNotes = input.InternalNotes; row.ReviewedByUserId = author; row.UpdatedAtUtc = Now;
        db.Entry(row).Property(x => x.UpdatedAtUtc).IsModified = true;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    public async Task Schedule(int id, InterviewRequest input, int author, CancellationToken ct)
    {
        await RequireApplication(id, ct);
        var startsAt = DateTimeOffset.FromUnixTimeMilliseconds(input.StartsAt.ToUnixTimeMilliseconds()).UtcDateTime;
        if (input.StartsAt.Offset != TimeSpan.FromHours(7) || startsAt <= Now) throw new ApiProblemException(400, "Choose a future interview time in Vietnam time (UTC+07:00).");
        if (input.Mode == "Online" && (!Uri.TryCreate(input.Location, UriKind.Absolute, out var url) || url.Scheme != "https" || url.UserInfo.Length > 0)) throw new ApiProblemException(400, "Online meeting links must use HTTPS.");
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            await FinancialLock.Acquire(db, "GiveAid:Application:" + id, ct);
            var a = await db.VolunteerApplications.FindAsync([id], ct) ?? throw new ApiProblemException(404, "Volunteer application not found.");
            if (a.Status is not ("Screened" or "InterviewScheduled")) throw new ApiProblemException(409, "Interviews can be scheduled only for screened applications.");
            var row = await db.InterviewSchedules.SingleOrDefaultAsync(x => x.ApplicationId == id, ct);
            if (row is { IsCancelled: false } && row.StartsAtUtc == startsAt && row.Mode == input.Mode &&
                row.Location == input.Location.Trim() && row.Contact == input.Contact.Trim() && row.Instructions == input.Instructions.Trim() &&
                row.DurationMinutes == input.DurationMinutes) return;
            ConcurrencyVersion.Apply(db, a, input.ApplicationRowVersion);
            if (row == null) { row = new InterviewSchedule { ApplicationId = id }; db.Add(row); }
            else {
                ConcurrencyVersion.Apply(db, row, input.RowVersion);
                if (row.EmailStatus == "Sending" && row.EmailLeaseUntilUtc > Now) throw new ApiProblemException(409, "An email is being sent. Wait for it to finish before rescheduling.");
                row.Revision++;
            }
            row.StartsAtUtc = startsAt; row.Mode = input.Mode; row.Location = input.Location.Trim(); row.Contact = input.Contact.Trim(); row.Instructions = input.Instructions.Trim();
            row.DurationMinutes = input.DurationMinutes; row.IsCancelled = false;
            row.UpdatedByUserId = author; row.UpdatedAtUtc = Now; row.EmailStatus = "Pending"; row.EmailError = null; row.SentAtUtc = null; row.EmailLeaseUntilUtc = null;
            if (a.Status != "InterviewScheduled") RecordStatus(id, author, "InterviewScheduled");
            a.Status = "InterviewScheduled"; a.ReviewedByUserId = author; a.UpdatedAtUtc = Now;
            notifications.Enqueue(row, row.Revision == 1 ? "Invitation" : "Reschedule");
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        }
    }
    public async Task Send(int id, CancellationToken ct)
    {
        await RequireApplication(id, ct);
        await notifications.Retry(id, ct);
    }

    public async Task CancelInterview(int id, InterviewCancelRequest input, int author, CancellationToken ct)
    {
        await RequireApplication(id, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await FinancialLock.Acquire(db, "GiveAid:Application:" + id, ct);
        var application = await db.VolunteerApplications.FindAsync([id], ct) ?? throw new ApiProblemException(404, "Application not found.");
        var schedule = await db.InterviewSchedules.SingleOrDefaultAsync(x => x.ApplicationId == id, ct) ?? throw new ApiProblemException(404, "Interview not found.");
        if (schedule.IsCancelled) return;
        if (application.Status != "InterviewScheduled" || schedule.EmailStatus == "Sending" && schedule.EmailLeaseUntilUtc > Now)
            throw new ApiProblemException(409, "The interview cannot be canceled while a message is being sent or after the application is decided.");
        ConcurrencyVersion.Apply(db, schedule, input.RowVersion);
        ConcurrencyVersion.Apply(db, application, input.ApplicationRowVersion);
        schedule.Revision++;
        schedule.IsCancelled = true;
        schedule.EmailStatus = "Pending";
        schedule.EmailError = null;
        schedule.SentAtUtc = schedule.EmailLeaseUntilUtc = null;
        schedule.UpdatedAtUtc = application.UpdatedAtUtc = Now;
        schedule.UpdatedByUserId = author;
        application.Status = "Screened";
        RecordStatus(id, author, application.Status);
        notifications.Enqueue(schedule, "Cancellation");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<object> History(int id, CancellationToken ct)
    {
        await RequireApplication(id, ct);
        return await db.ApplicationReviewEvents.Where(x => x.ApplicationId == id).OrderByDescending(x => x.Id)
            .Select(x => new { x.Id, x.Status, x.CreatedAtUtc, x.UpdatedByUserId }).ToListAsync(ct);
    }

    public async Task<object> PreviewInterview(int id, InterviewRequest input, CancellationToken ct)
    {
        await RequireApplication(id, ct);
        var a = await db.VolunteerApplications.Include(x => x.Opportunity).SingleAsync(x => x.Id == id, ct);
        var project = await db.Programmes.Where(x => x.Id == a.Opportunity.ProgrammeId).Select(x => x.Title).SingleOrDefaultAsync(ct);
        var revision = await db.InterviewSchedules.Where(x => x.ApplicationId == id).Select(x => (int?)x.Revision).SingleOrDefaultAsync(ct) ?? 0;
        var message = new InterviewMail(a.Email, a.Opportunity.Title, input.StartsAt.UtcDateTime, input.Mode, input.Location, input.Contact,
            input.Instructions, id, revision + 1, a.FullName, project, input.DurationMinutes, revision == 0 ? "Invitation" : "Reschedule");
        var (subject, body) = InterviewMailer.Compose(message, configuration["Website:PublicBaseUrl"] ?? "http://localhost:5173");
        return new { subject, body };
    }

    private void RecordStatus(int id, int author, string status) => db.ApplicationReviewEvents.Add(new ApplicationReviewEvent
    { ApplicationId = id, Status = status, UpdatedByUserId = author, CreatedAtUtc = Now });

    private async Task RequireApplication(int id, CancellationToken ct)
    {
        var row = await db.VolunteerApplications.Where(x => x.Id == id).Select(x => new { x.Opportunity.ProgrammeId }).SingleOrDefaultAsync(ct)
            ?? throw new ApiProblemException(404, "Application not found.");
        await access.Require(row.ProgrammeId, ProjectPermission.Recruitment, ct);
    }
}
