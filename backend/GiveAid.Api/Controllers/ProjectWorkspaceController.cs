using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Controllers;

[ApiController, Authorize(Roles = "Admin"), Route("api/admin/project-workspaces")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ProjectWorkspaceController(GiveAidDbContext db, ProjectAdminAccess access, ProgrammeService projects, WebsiteContentService content) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<object> Overview(int id, CancellationToken ct)
    {
        var grants = await access.Permissions(id, ct);
        if (grants == 0) throw new ApiProblemException(403, "You do not have access to this project.");
        var programme = await projects.AdminDetail(id, ct);
        var recruitment = grants.HasFlag(ProjectPermission.Recruitment);
        var finance = grants.HasFlag(ProjectPermission.Finance);
        var payments = grants.HasFlag(ProjectPermission.Payments);
        var applications = db.VolunteerApplications.Where(x => x.Opportunity.ProgrammeId == id);
        return new
        {
            programme,
            permissions = new { content = grants.HasFlag(ProjectPermission.Content), recruitment, finance, payments },
            newApplications = recruitment ? await applications.CountAsync(x => x.Status == "Submitted", ct) : (int?)null,
            failedEmails = recruitment ? await db.InterviewSchedules.CountAsync(x => applications.Any(a => a.Id == x.ApplicationId) &&
                (x.EmailStatus == "Failed" || x.EmailStatus == "NeedsReview"), ct) : (int?)null,
            expensesAwaitingReview = finance ? await db.FundEntries.CountAsync(x => x.ProgrammeId == id && x.ReviewStage == "AwaitingReconciliation", ct) : (int?)null,
            paymentsAwaitingReview = payments ? await db.Donations.CountAsync(x => x.ProgrammeId == id && db.PaymentTransactions.Any(p => p.DonationId == x.Id && p.CompletedAtUtc == null), ct) : (int?)null,
        };
    }

    [HttpPost("{id:int}/sponsors/profile")]
    public async Task<PartnerResponse> AddSponsorProfile(int id, PartnerRequest input, CancellationToken ct)
    {
        await access.Require(id, ProjectPermission.Content, ct);
        if (!await db.Programmes.AnyAsync(x => x.Id == id, ct)) throw new ApiProblemException(404, "Project not found.");
        return await content.SavePartner(null, input, ct);
    }

    [HttpPut("access/{userId:int}")]
    public async Task<IActionResult> SetAccess(int userId, ProjectAccessRequest input, CancellationToken ct)
    {
        await access.RequireGlobal(ct);
        if (userId == access.UserId) throw new ApiProblemException(409, "Ask another site administrator to change your access.");
        var target = await db.Users.SingleOrDefaultAsync(x => x.Id == userId && x.Role == UserRole.Admin, ct)
            ?? throw new ApiProblemException(404, "Administrator not found.");
        if (input.Grants.Any(x => x.Key <= 0 || x.Value <= 0 || (int)x.Value > 15) || input.SiteWide && input.Grants.Count > 0)
            throw new ApiProblemException(400, "Each grant requires a project and valid permissions.");
        if (await db.Programmes.CountAsync(x => input.Grants.Keys.Contains(x.Id), ct) != input.Grants.Count)
            throw new ApiProblemException(400, "A selected project does not exist.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.ProjectAdminGrants.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct);
        db.ProjectAdminGrants.AddRange(input.Grants.Select(x => new ProjectAdminGrant { UserId = userId, ProgrammeId = x.Key, Permissions = x.Value }));
        target.ProjectScopedAdmin = !input.SiteWide;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }

    [HttpGet("access/{userId:int}")]
    public async Task<object> GetAccess(int userId, CancellationToken ct)
    {
        await access.RequireGlobal(ct);
        var target = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId && x.Role == UserRole.Admin, ct)
            ?? throw new ApiProblemException(404, "Administrator not found.");
        var grants = await (from grant in db.ProjectAdminGrants.AsNoTracking()
            join project in db.Programmes.AsNoTracking() on grant.ProgrammeId equals project.Id
            where grant.UserId == userId orderby project.Title
            select new { grant.ProgrammeId, project.Title, Permissions = (int)grant.Permissions }).ToListAsync(ct);
        return new { target.Id, target.FullName, SiteWide = !target.ProjectScopedAdmin, Grants = grants };
    }
}

public sealed class ProjectAccessRequest
{
    public bool SiteWide { get; init; }
    public Dictionary<int, ProjectPermission> Grants { get; init; } = [];
}
