using System.Net.Mail;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GiveAid.Api.Services;

public sealed class InvitationService(GiveAidDbContext db, TimeProvider clock, IInvitationMailer mailer,
    IOptions<InvitationOptions> limits, IConfiguration configuration)
{
    public const int MaxAttempts = 3;
    public InvitationSettingsResponse Settings()
    {
        var issue = (configuration.GetSection("Email").Get<LocalEmailOptions>() ?? new()).InvitationConfigurationIssue();
        return new(limits.Value.MaxPerHour, limits.Value.ResendCooldownMinutes, MaxAttempts, issue is null,
            issue ?? "Invitations are queued for delivery. Sent means the SMTP server accepted the message; it does not confirm inbox delivery or that it was read.");
    }
    private IQueryable<InvitationResponse> Project(IQueryable<Invitation> rows)
    {
        var now = DonationService.UtcNow(clock);
        return rows.Select(x => new InvitationResponse(x.Id, x.SenderUserId, x.SenderUser.FullName, x.RecipientEmail,
            x.ProgrammeId, x.Programme == null ? null : x.Programme.Title, x.Message, x.SendStatus.ToString(), x.AttemptCount,
            x.LastError == null ? null : ApiMessages.ToEnglish(x.LastError), x.NextAttemptAtUtc, x.SentAtUtc, x.CreatedAtUtc,
            x.SendStatus == InvitationSendStatus.Failed && x.AttemptCount < MaxAttempts && (x.NextAttemptAtUtc == null || x.NextAttemptAtUtc <= now)));
    }
    public async Task<PagedResponse<InvitationResponse>> List(InvitationQuery query, int? owner, CancellationToken ct)
    {
        var rows = db.Invitations.AsNoTracking().Where(x => owner == null || x.SenderUserId == owner);
        if (query.Status is {} status) { var code = Enum.Parse<InvitationSendStatus>(status); rows = rows.Where(x => x.SendStatus == code); }
        if (!string.IsNullOrWhiteSpace(query.Search)) rows = rows.Where(x => x.RecipientEmail.Contains(query.Search.Trim()));
        var total = await rows.CountAsync(ct);
        return new(await Project(rows.OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)).ToListAsync(ct), total, query.Page, query.PageSize);
    }
    public async Task<InvitationResponse> Detail(int id, int? owner, CancellationToken ct) =>
        await Project(db.Invitations.AsNoTracking().Where(x => x.Id == id && (owner == null || x.SenderUserId == owner))).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Your invitation was not found.");
    public async Task<InvitationResponse> Create(int sender, InvitationCreateRequest input, CancellationToken ct)
    {
        var recipient = input.RecipientEmail.Trim().ToLowerInvariant();
        if (!MailAddress.TryCreate(recipient, out var address) || address.Address != recipient || recipient.Contains('\r') || recipient.Contains('\n'))
            throw new ApiProblemException(400, "Please enter a valid recipient email.");
        var now = DonationService.UtcNow(clock);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await FinancialLock.Acquire(db, $"GiveAid:Invite:{sender}", ct);
        var ownEmail = await db.Users.Where(x => x.Id == sender).Select(x => x.Email).SingleAsync(ct);
        if (string.Equals(ownEmail, recipient, StringComparison.OrdinalIgnoreCase)) throw new ApiProblemException(400, "Enter the email address of the person you want to invite.");
        if (await db.Invitations.CountAsync(x => x.SenderUserId == sender && x.CreatedAtUtc >= now.AddHours(-1), ct) >= limits.Value.MaxPerHour)
            throw new ApiProblemException(429, $"Each account can create up to {limits.Value.MaxPerHour} invitations per hour.");
        if (await db.Invitations.AnyAsync(x => x.SenderUserId == sender && x.RecipientEmail == recipient && x.ProgrammeId == input.ProgrammeId && x.CreatedAtUtc >= now.AddMinutes(-limits.Value.ResendCooldownMinutes), ct))
            throw new ApiProblemException(409, $"You recently invited this email address for the same purpose. Wait {limits.Value.ResendCooldownMinutes} minutes and check your invitation history before trying again.");
        if (input.ProgrammeId is {} programme && !await ProgrammeService.Visible(db.Programmes).AnyAsync(x => x.Id == programme, ct))
            throw new ApiProblemException(404, "Public campaign not found.");
        var row = new Invitation { SenderUserId = sender, RecipientEmail = recipient, ProgrammeId = input.ProgrammeId,
            Message = string.IsNullOrWhiteSpace(input.Message) ? null : input.Message.Trim(), CreatedAtUtc = now, NextAttemptAtUtc = now };
        db.Invitations.Add(row); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return await Detail(row.Id, sender, ct);
    }
    public async Task<InvitationResponse> Retry(int id, int? owner, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = await db.Invitations.FromSqlInterpolated($"SELECT * FROM dbo.Invitations WITH (UPDLOCK,HOLDLOCK) WHERE Id={id}")
            .SingleOrDefaultAsync(x => owner == null || x.SenderUserId == owner, ct) ?? throw new ApiProblemException(404, "Your invitation was not found.");
        var now = DonationService.UtcNow(clock);
        if (row.SendStatus != InvitationSendStatus.Failed || row.AttemptCount >= MaxAttempts || row.NextAttemptAtUtc > now)
            throw new ApiProblemException(409, "This invitation cannot be retried yet or has reached the limit of 3 attempts.");
        row.SendStatus = InvitationSendStatus.Pending; row.NextAttemptAtUtc = now;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return await Detail(id, owner, ct);
    }
    public async Task<bool> DispatchNext(CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        var now = DonationService.UtcNow(clock);
        // A process may die after SMTP accepted a message. Do not blindly resend a
        // lost lease: show an uncertain failure and require an explicit retry.
        await db.Invitations.Where(x => x.SendStatus == InvitationSendStatus.Sending && x.NextAttemptAtUtc <= now)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.SendStatus, InvitationSendStatus.Failed)
                .SetProperty(x => x.NextAttemptAtUtc, (DateTime?)null)
                .SetProperty(x => x.LastError, "The previous delivery result is unknown. Check with the recipient or email service before retrying to avoid duplicates."), ct);
        int id, attempt;
        InvitationMail work;
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var row = await db.Invitations.FromSqlInterpolated($"SELECT TOP(1) * FROM dbo.Invitations WITH (UPDLOCK,READPAST,ROWLOCK) WHERE SendStatus IN (1,4) AND AttemptCount < 3 AND NextAttemptAtUtc IS NOT NULL AND NextAttemptAtUtc <= {now} ORDER BY NextAttemptAtUtc,Id")
                .FirstOrDefaultAsync(ct);
            if (row is null) { await tx.CommitAsync(ct); return false; }
            id = row.Id; attempt = ++row.AttemptCount; row.SendStatus = InvitationSendStatus.Sending; row.NextAttemptAtUtc = now.AddMinutes(2);
            var sender = await db.Users.Where(x => x.Id == row.SenderUserId).Select(x => new { x.FullName, x.IsActive }).SingleAsync(ct);
            var programme = row.ProgrammeId is {} programmeId ? await ProgrammeService.Visible(db.Programmes).Where(x => x.Id == programmeId)
                .Select(x => new { x.Title, x.Slug }).SingleOrDefaultAsync(ct) : null;
            if (!sender.IsActive || row.ProgrammeId is not null && programme is null)
            {
                row.SendStatus = InvitationSendStatus.Failed; row.NextAttemptAtUtc = null;
                row.LastError = "The sender is inactive or the campaign is no longer public.";
                await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return true;
            }
            work = new(row.RecipientEmail, sender.FullName, programme?.Title, programme?.Slug, row.Message);
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        }
        db.ChangeTracker.Clear();
        var accepted = false;
        try { await mailer.Send(work, ct); accepted = true; }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception) { /* Never persist/log provider exceptions or credentials. */ }
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var row = await db.Invitations.FromSqlInterpolated($"SELECT * FROM dbo.Invitations WITH (UPDLOCK,HOLDLOCK) WHERE Id={id}").SingleAsync(ct);
            if (row.SendStatus == InvitationSendStatus.Sending && row.AttemptCount == attempt)
            {
                now = DonationService.UtcNow(clock);
                row.SendStatus = accepted ? InvitationSendStatus.Sent : InvitationSendStatus.Failed;
                row.SentAtUtc = accepted ? now : null;
                row.LastError = accepted ? null : "Email delivery was not confirmed. Check the SMTP settings or contact an administrator, and check with the recipient before retrying to avoid duplicates.";
                row.NextAttemptAtUtc = !accepted && attempt < MaxAttempts ? now.AddMinutes(attempt == 1 ? 1 : 5) : null;
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
        }
        return true;
    }
}

public sealed class InvitationWorker(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<InvitationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue<bool>("Email:Enabled")) return;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<InvitationService>().DispatchNext(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception) { logger.LogWarning("Invitation queue could not complete this cycle. Check database/email configuration."); }
            try { await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
        }
    }
}
