using System.Security.Claims;
using GiveAid.Api.Data;
using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class ProjectAdminAccess(GiveAidDbContext db, IHttpContextAccessor context)
{
    private Task<bool>? scoped;
    public int UserId => int.Parse(context.HttpContext?.User.FindFirstValue("sub") ?? "0");
    public Task<bool> IsScoped(CancellationToken ct) => scoped ??= db.Users.AnyAsync(x => x.Id == UserId && x.ProjectScopedAdmin, ct);

    public async Task<int[]?> Projects(ProjectPermission permission, CancellationToken ct)
    {
        if (!await IsScoped(ct)) return null;
        return await db.ProjectAdminGrants.Where(x => x.UserId == UserId && (x.Permissions & permission) != 0)
            .Select(x => x.ProgrammeId).ToArrayAsync(ct);
    }

    public async Task Require(int? projectId, ProjectPermission permission, CancellationToken ct)
    {
        var projects = await Projects(permission, ct);
        if (projects is not null && (projectId is null || !projects.Contains(projectId.Value)))
            throw new ApiProblemException(403, "You do not have this permission for the project.");
    }

    public async Task<ProjectPermission> Permissions(int id, CancellationToken ct) => await IsScoped(ct)
        ? await db.ProjectAdminGrants.Where(x => x.UserId == UserId && x.ProgrammeId == id).Select(x => x.Permissions).SingleOrDefaultAsync(ct)
        : ProjectPermission.Content | ProjectPermission.Recruitment | ProjectPermission.Finance | ProjectPermission.Payments;

    public async Task RequireGlobal(CancellationToken ct)
    {
        if (await IsScoped(ct)) throw new ApiProblemException(403, "This setting requires a site administrator.");
    }
}
