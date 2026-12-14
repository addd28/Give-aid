using GiveAid.Api.Data;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class InterviewNotifications(GiveAidDbContext db, IInterviewMailer mailer, TimeProvider clock)
{
    internal void Enqueue(InterviewSchedule schedule, string kind) => db.InterviewNotifications.Add(new InterviewNotification
    {
        ApplicationId = schedule.ApplicationId, Revision = schedule.Revision, Kind = kind,
    });

    public async Task Retry(int id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await FinancialLock.Acquire(db, $"GiveAid:Application:{id}", ct);
        var schedule = await db.InterviewSchedules.SingleOrDefaultAsync(x => x.ApplicationId == id, ct) ?? throw new ApiProblemException(404, "Interview not found.");
        var item = await db.InterviewNotifications.SingleOrDefaultAsync(x => x.ApplicationId == id && x.Revision == schedule.Revision, ct);
        if (schedule.EmailStatus != "Failed") throw new ApiProblemException(409, "Only a confirmed email failure can be retried. Check uncertain messages in Gmail first.");
        if (item == null) Enqueue(schedule, schedule.IsCancelled ? "Cancellation" : schedule.Revision > 1 ? "Reschedule" : "Invitation");
        else item.Status = "Pending";
        schedule.EmailStatus = "Pending";
        schedule.EmailError = null;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<bool> DispatchOne(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var candidate = await db.InterviewNotifications.AsNoTracking().Where(x => x.Status == "Pending" || x.Status == "Sending" && x.LeaseUntilUtc <= now)
            .OrderBy(x => x.Id).FirstOrDefaultAsync(ct);
        if (candidate is null) return false;
        InterviewMail message;
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            await FinancialLock.Acquire(db, $"GiveAid:Application:{candidate.ApplicationId}", ct);
            var row = await db.InterviewNotifications.FindAsync([candidate.Id], ct);
            var schedule = await db.InterviewSchedules.SingleOrDefaultAsync(x => x.ApplicationId == candidate.ApplicationId, ct);
            if (row is null || row.Status is not ("Pending" or "Sending") || row.Status == "Sending" && row.LeaseUntilUtc > now) return true;
            if (schedule == null || schedule.Revision != row.Revision)
            {
                row.Status = "Skipped";
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return true;
            }
            if (row.Status == "Sending")
            {
                row.Status = schedule.EmailStatus = "NeedsReview";
                schedule.EmailError = "Check Sent in Gmail for this invitation before taking another action.";
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return true;
            }
            var applicant = await db.VolunteerApplications.Include(x => x.Opportunity).SingleAsync(x => x.Id == row.ApplicationId, ct);
            var project = await db.Programmes.Where(x => x.Id == applicant.Opportunity.ProgrammeId).Select(x => x.Title).SingleOrDefaultAsync(ct);
            row.Status = schedule.EmailStatus = "Sending";
            row.LeaseUntilUtc = schedule.EmailLeaseUntilUtc = now.AddMinutes(2);
            message = new InterviewMail(applicant.Email, applicant.Opportunity.Title, schedule.StartsAtUtc, schedule.Mode, schedule.Location,
                schedule.Contact, schedule.Instructions, applicant.Id, schedule.Revision, applicant.FullName, project, schedule.DurationMinutes, row.Kind);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }

        string status;
        string? error = null, providerId = null;
        try { providerId = await mailer.SendWithId(message, ct); status = "Sent"; }
        catch (UncertainEmailException) { status = "NeedsReview"; error = "Gmail acceptance is uncertain. Check Sent in Gmail for this applicant and schedule before retrying."; }
        catch (Exception) { status = "Failed"; error = "The interview was saved. Check Gmail Settings and retry the current email."; }

        db.ChangeTracker.Clear();
        await using var final = await db.Database.BeginTransactionAsync(CancellationToken.None);
        await FinancialLock.Acquire(db, $"GiveAid:Application:{candidate.ApplicationId}", CancellationToken.None);
        var current = await db.InterviewNotifications.FindAsync([candidate.Id], CancellationToken.None);
        if (current is { Status: "Sending" })
        {
            current.Status = status;
            current.ProviderMessageId = providerId;
            current.LeaseUntilUtc = null;
            var schedule = await db.InterviewSchedules.SingleOrDefaultAsync(x => x.ApplicationId == candidate.ApplicationId, CancellationToken.None);
            if (schedule != null && schedule.Revision == current.Revision)
            {
                schedule.EmailStatus = status;
                schedule.EmailError = error;
                schedule.SentAtUtc = status == "Sent" ? clock.GetUtcNow().UtcDateTime : null;
                schedule.EmailLeaseUntilUtc = null;
            }
            await db.SaveChangesAsync(CancellationToken.None);
        }
        await final.CommitAsync(CancellationToken.None);
        return true;
    }
}

public sealed class InterviewEmailWorker(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<InterviewEmailWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("InterviewEmail:BackgroundEnabled", true)) return;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                if (await scope.ServiceProvider.GetRequiredService<InterviewNotifications>().DispatchOne(stoppingToken)) continue;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception) { log.LogWarning("Interview email processing is temporarily unavailable."); }
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }
}
