using System.Security.Claims;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Controllers;

[ApiController, Route("api/accountability"), AllowAnonymous, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountabilityController(CampaignAccountabilityService service) : ControllerBase
{
    [HttpGet("campaigns/{id:int}/sponsors")] public Task<IReadOnlyList<SponsorResponse>> Sponsors(int id, CancellationToken ct) => service.Sponsors(id, false, ct);
    [HttpGet("funds")] public Task<FundReport> Funds([FromQuery] int? programmeId, CancellationToken ct) => service.Report(programmeId, ct);
    [HttpGet("documents/{id:int}")] public async Task<IActionResult> Document(int id, CancellationToken ct)
    { var file = await service.Document(id, false, false, ct); Response.Headers["X-Content-Type-Options"] = "nosniff"; return File(file.Bytes, file.Type); }
    internal static string Extension(string type) => type == "application/pdf" ? ".pdf" : type == "image/png" ? ".png" : ".jpg";
}

[ApiController, Route("api/admin/accountability"), Authorize(Roles = "Admin"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminAccountabilityController(CampaignAccountabilityService service, GiveAidDbContext db, ProjectAdminAccess access) : ControllerBase
{
    private int Author => int.Parse(User.FindFirstValue("sub")!);
    [HttpGet("campaigns/{id:int}/sponsors")] public async Task<IReadOnlyList<SponsorResponse>> Sponsors(int id, CancellationToken ct)
    { await access.Require(id, ProjectPermission.Content, ct); return await service.Sponsors(id, true, ct); }
    [HttpPut("campaigns/{id:int}/sponsors")] public async Task<IActionResult> Sponsor(int id, SponsorRequest input, CancellationToken ct)
    { await access.Require(id, ProjectPermission.Content, ct); await service.SaveSponsor(id, input, ct); return NoContent(); }
    [HttpDelete("campaigns/{id:int}/sponsors/{partner:int}")] public async Task<IActionResult> Remove(int id, int partner, CancellationToken ct)
    { await access.Require(id, ProjectPermission.Content, ct); await service.RemoveSponsor(id, partner, ct); return NoContent(); }
    [HttpGet("funds")] public async Task<PagedResponse<FundEntryResponse>> Entries(int? programmeId, [FromQuery] PageQuery q, bool? published, string? stage, bool allProjects, CancellationToken ct)
    {
        if (allProjects && programmeId is null)
            return await service.Entries(null, q, published, ct, stage, allProjects, await access.Projects(ProjectPermission.Finance, ct));
        await access.Require(programmeId, ProjectPermission.Finance, ct);
        return await service.Entries(programmeId, q, published, ct, stage);
    }
    [HttpGet("ledger")] public async Task<FundReport> Ledger(int? programmeId, CancellationToken ct)
    { await access.Require(programmeId, ProjectPermission.Finance, ct); return await service.Report(programmeId, ct, internalLedger: true); }
    [HttpPost("funds")] public async Task<FundEntryResponse> Create(FundEntryRequest input, CancellationToken ct)
    { await access.Require(input.ProgrammeId, ProjectPermission.Finance, ct); return await service.Save(null, input, Author, ct); }
    [HttpGet("funds/{id:int}")] public async Task<FundEntryResponse> Entry(int id, CancellationToken ct)
    { await RequireFund(id, ct); return await service.Entry(id, ct); }
    [HttpPut("funds/{id:int}")] public async Task<FundEntryResponse> Save(int id, FundEntryRequest input, CancellationToken ct)
    { await RequireFund(id, ct); return await service.Save(id, input, Author, ct); }
    [HttpPost("funds/{id:int}/transition")] public async Task<FundEntryResponse> Transition(int id, FundTransitionRequest input, CancellationToken ct)
    { await RequireFund(id, ct); return await service.Transition(id, input, Author, ct); }
    [HttpGet("funds/{id:int}/history")] public async Task<IActionResult> History(int id, CancellationToken ct)
    {
        await RequireFund(id, ct);
        return Ok(await db.FundEntryRevisions.Where(x => x.FundEntryId == id).OrderByDescending(x => x.Id)
            .Select(x => new { x.Id, x.CreatedAtUtc, x.UpdatedByUserId, x.Reason, x.PreviousJson }).ToListAsync(ct));
    }
    [HttpPost("funds/{id:int}/document"), RequestSizeLimit(6*1024*1024), RequestFormLimits(MultipartBodyLengthLimit=6*1024*1024)]
    public async Task<IActionResult> Upload(int id, IFormFile file, [FromForm] bool publicCopy, [FromForm] string rowVersion, CancellationToken ct)
    { await RequireFund(id, ct); await service.Upload(id, file, publicCopy, rowVersion, Author, ct); return NoContent(); }
    [HttpGet("documents/{id:int}")] public async Task<IActionResult> Document(int id, bool original, CancellationToken ct)
    { await RequireFund(id, ct); var file = await service.Document(id, true, original, ct); Response.Headers["X-Content-Type-Options"] = "nosniff"; return File(file.Bytes, file.Type, "evidence" + AccountabilityController.Extension(file.Type)); }

    private async Task RequireFund(int id, CancellationToken ct)
    {
        var row = await db.FundEntries.Where(x => x.Id == id).Select(x => new { x.ProgrammeId }).SingleOrDefaultAsync(ct)
            ?? throw new ApiProblemException(404, "Fund entry not found.");
        await access.Require(row.ProgrammeId, ProjectPermission.Finance, ct);
    }
}
