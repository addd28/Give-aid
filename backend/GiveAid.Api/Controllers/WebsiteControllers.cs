using System.Security.Claims;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GiveAid.Api.Controllers;

[ApiController, Route("api/programmes"), AllowAnonymous]
public sealed class ProgrammesController(ProgrammeService service, RecipientService recipients) : ControllerBase
{
    [HttpGet("/api/statistics")] public Task<PublicStatisticsResponse> Statistics(CancellationToken ct) => service.Statistics(ct);
    [HttpGet("{slug}/donations")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<PagedResponse<PublicDonationResponse>> Donations(string slug, [FromQuery] PublicDonationQuery query, CancellationToken ct) =>
        service.DonationHistory(slug, query, ct);
    [HttpGet("{slug}/donations/export")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<FileContentResult> Export(string slug, [FromQuery] PublicDonationQuery query, CancellationToken ct) =>
        File(System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(await service.DonationReport(slug, query, ct))).ToArray(),
            "text/csv; charset=utf-8", "give-aid-public-donations.csv");
    [HttpGet] public async Task<PagedResponse<ProgrammeResponse>> List([FromQuery] ProgrammeQuery query, CancellationToken ct)
    {
        var sandboxTestingAvailable = query.AcceptsDonations == true && query.IncludeCampaignSandboxTests &&
            await recipients.CampaignSandboxTestRecipient(ct) is not null;
        return await service.List(query, false, ct, sandboxTestingAvailable: sandboxTestingAvailable);
    }
    [HttpGet("{slug}")] public Task<ProgrammeResponse> Detail(string slug, CancellationToken ct) => service.Detail(slug, ct);
    [HttpGet("{slug}/updates")] public async Task<PagedResponse<ProgrammeUpdateResponse>> Updates(string slug, [FromQuery] PageQuery query, CancellationToken ct) =>
        await service.Updates((await service.Detail(slug, ct)).Id, query, false, ct);
    [HttpGet("{slug}/updates/{updateId:int}")] public Task<ProgrammeUpdateResponse> Update(string slug, int updateId, CancellationToken ct) => service.PublicUpdateDetail(slug, updateId, ct);
}

[ApiController, Route("api/admin/programmes"), Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminProgrammesController(ProgrammeService service, ProgrammeCoverService covers, ProjectAdminAccess access) : ControllerBase
{
    [HttpGet] public async Task<PagedResponse<ProgrammeResponse>> List([FromQuery] ProgrammeQuery query, CancellationToken ct) =>
        await service.List(query, true, ct, await access.Projects(ProjectPermission.Content | ProjectPermission.Recruitment | ProjectPermission.Finance | ProjectPermission.Payments, ct));
    [HttpGet("{id:int}")] public async Task<ProgrammeResponse> Detail(int id, CancellationToken ct)
    {
        await access.Require(id, ProjectPermission.Content | ProjectPermission.Recruitment | ProjectPermission.Finance | ProjectPermission.Payments, ct);
        return await service.AdminDetail(id, ct);
    }
    [HttpPost] public async Task<ActionResult<ProgrammeResponse>> Create(ProgrammeRequest request, CancellationToken ct)
    { await access.RequireGlobal(ct); var row = await service.Save(null, request, ct, Author); return Created($"/api/admin/programmes/{row.Id}", row); }
    [HttpPut("{id:int}")] public async Task<ProgrammeResponse> Update(int id, ProgrammeRequest request, CancellationToken ct)
    { await access.Require(id, ProjectPermission.Content, ct); return await service.Save(id, request, ct, Author); }
    [HttpPost("with-cover"), Consumes("multipart/form-data"), RequestSizeLimit(6 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<ActionResult<ProgrammeResponse>> CreateWithCover([FromForm] ProgrammeWithCoverRequest request, CancellationToken ct)
    { await access.RequireGlobal(ct); var row = await covers.Save(null, request, ct, Author); return Created($"/api/admin/programmes/{row.Id}", row); }
    [HttpPut("{id:int}/with-cover"), Consumes("multipart/form-data"), RequestSizeLimit(6 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<ProgrammeResponse> UpdateWithCover(int id, [FromForm] ProgrammeWithCoverRequest request, CancellationToken ct)
    { await access.Require(id, ProjectPermission.Content, ct); return await covers.Save(id, request, ct, Author); }
    [HttpDelete("{id:int}")] public async Task<IActionResult> Cancel(int id, [FromBody] VersionRequest request, CancellationToken ct)
    { await access.Require(id, ProjectPermission.Content, ct); await service.Cancel(id, request, ct); return NoContent(); }
    [HttpGet("{id:int}/updates")] public async Task<PagedResponse<ProgrammeUpdateResponse>> Updates(int id, [FromQuery] PageQuery query, CancellationToken ct)
    { await access.Require(id, ProjectPermission.Content, ct); return await service.Updates(id, query, true, ct); }
    [HttpGet("{id:int}/updates/{updateId:int}")] public async Task<ProgrammeUpdateResponse> UpdateDetail(int id, int updateId, CancellationToken ct)
    { await access.Require(id, ProjectPermission.Content, ct); return await service.UpdateDetail(id, updateId, ct); }
    [HttpPost("{id:int}/updates")] public async Task<ActionResult<ProgrammeUpdateResponse>> CreateUpdate(int id, ProgrammeUpdateRequest request, CancellationToken ct)
    { await access.Require(id, ProjectPermission.Content, ct); var row = await service.SaveUpdate(id, null, request, Author, ct); return Created($"/api/admin/programmes/{id}/updates/{row.Id}", row); }
    [HttpPut("{id:int}/updates/{updateId:int}")] public async Task<ProgrammeUpdateResponse> UpdateUpdate(int id, int updateId, ProgrammeUpdateRequest request, CancellationToken ct)
    { await access.Require(id, ProjectPermission.Content, ct); return await service.SaveUpdate(id, updateId, request, Author, ct); }
    [HttpDelete("{id:int}/updates/{updateId:int}")] public async Task<IActionResult> UnpublishUpdate(int id, int updateId, [FromBody] VersionRequest request, CancellationToken ct)
    { await access.Require(id, ProjectPermission.Content, ct); await service.UnpublishUpdate(id, updateId, request, ct); return NoContent(); }
    private int Author => int.Parse(User.FindFirstValue("sub")!, System.Globalization.CultureInfo.InvariantCulture);
}

[ApiController, Route("api"), AllowAnonymous]
public sealed class WebsiteController(WebsiteContentService service) : ControllerBase
{
    [HttpGet("pages")] public Task<PagedResponse<PageSummary>> Pages([FromQuery] PageQuery query, CancellationToken ct) => service.Pages(query, false, ct);
    [HttpGet("pages/{slug}")] public Task<ContentPageResponse> Page(string slug, CancellationToken ct) => service.PublicPage(slug, ct);
    [HttpGet("partners")] public Task<PagedResponse<PartnerResponse>> Partners([FromQuery] PageQuery query, CancellationToken ct) => service.Partners(query, false, ct);
    [HttpGet("team")] public Task<PagedResponse<TeamMemberResponse>> Team([FromQuery] PageQuery query, CancellationToken ct) => service.Team(query, false, ct);
    [HttpGet("settings")] public Task<SiteSettingsResponse> Settings(CancellationToken ct) => service.Settings(ct);
}

[ApiController, Route("api/admin"), Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminWebsiteController(WebsiteContentService service) : ControllerBase
{
    [HttpGet("pages")] public Task<PagedResponse<PageSummary>> Pages([FromQuery] PageQuery query, CancellationToken ct) => service.Pages(query, true, ct);
    [HttpGet("pages/{id:int}")] public Task<ContentPageResponse> Page(int id, CancellationToken ct) => service.Page(id, ct);
    [HttpPost("pages")] public async Task<ActionResult<ContentPageResponse>> CreatePage(ContentPageRequest request, CancellationToken ct)
    { var row = await service.SavePage(null, request, Author, ct); return Created($"/api/admin/pages/{row.Id}", row); }
    [HttpPut("pages/{id:int}")] public Task<ContentPageResponse> SavePage(int id, ContentPageRequest request, CancellationToken ct) => service.SavePage(id, request, Author, ct);
    [HttpDelete("pages/{id:int}")] public async Task<IActionResult> UnpublishPage(int id, [FromBody] VersionRequest request, CancellationToken ct)
    { await service.UnpublishPage(id, request, ct); return NoContent(); }
    [HttpGet("partners")] public Task<PagedResponse<PartnerResponse>> Partners([FromQuery] PageQuery query, CancellationToken ct) => service.Partners(query, true, ct);
    [HttpGet("partners/{id:int}")] public Task<PartnerResponse> Partner(int id, CancellationToken ct) => service.Partner(id, ct);
    [HttpPost("partners")] public async Task<ActionResult<PartnerResponse>> CreatePartner(PartnerRequest request, CancellationToken ct)
    { var row = await service.SavePartner(null, request, ct); return Created($"/api/admin/partners/{row.Id}", row); }
    [HttpPut("partners/{id:int}")] public Task<PartnerResponse> SavePartner(int id, PartnerRequest request, CancellationToken ct) => service.SavePartner(id, request, ct);
    [HttpDelete("partners/{id:int}")] public async Task<IActionResult> HidePartner(int id, CancellationToken ct)
    { await service.HidePartner(id, ct); return NoContent(); }
    [HttpGet("team")] public Task<PagedResponse<TeamMemberResponse>> Team([FromQuery] PageQuery query, CancellationToken ct) => service.Team(query, true, ct);
    [HttpGet("team/{id:int}")] public Task<TeamMemberResponse> Member(int id, CancellationToken ct) => service.Member(id, ct);
    [HttpPost("team")] public async Task<ActionResult<TeamMemberResponse>> CreateMember(TeamMemberRequest request, CancellationToken ct)
    { var row = await service.SaveMember(null, request, ct); return Created($"/api/admin/team/{row.Id}", row); }
    [HttpPut("team/{id:int}")] public Task<TeamMemberResponse> SaveMember(int id, TeamMemberRequest request, CancellationToken ct) => service.SaveMember(id, request, ct);
    [HttpDelete("team/{id:int}")] public async Task<IActionResult> HideMember(int id, CancellationToken ct)
    { await service.HideMember(id, ct); return NoContent(); }
    [HttpGet("settings")] public Task<SiteSettingsResponse> Settings(CancellationToken ct) => service.Settings(ct);
    [HttpPut("settings")] public Task<SiteSettingsResponse> SaveSettings(SiteSettingsRequest request, CancellationToken ct) => service.SaveSettings(request, ct);
    private int Author => int.Parse(User.FindFirstValue("sub")!, System.Globalization.CultureInfo.InvariantCulture);
}
