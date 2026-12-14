using System.Globalization;
using System.Security.Claims;
using GiveAid.Api.DTOs;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GiveAid.Api.Controllers;

[ApiController, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class CommunityController : ControllerBase
{
    protected int UserId => int.Parse(User.FindFirstValue("sub")!, CultureInfo.InvariantCulture);
}
[Route("api/registrations"), Authorize]
public sealed class RegistrationsController(RegistrationService service) : CommunityController
{
    [HttpGet] public Task<PagedResponse<RegistrationResponse>> List([FromQuery] RegistrationQuery query, CancellationToken ct) => service.List(query, UserId, ct);
    [HttpGet("{id:int}")] public Task<RegistrationResponse> Detail(int id, CancellationToken ct) => service.Detail(id, UserId, ct);
    [HttpPost, RequestSizeLimit(4096)] public async Task<ActionResult<RegistrationResponse>> Create(RegistrationRequest input, CancellationToken ct)
    { var result = await service.Register(UserId, input, ct); return result.Created ? Created($"/api/registrations/{result.Row.Id}", result.Row) : Ok(result.Row); }
    [HttpPost("{id:int}/cancel"), RequestSizeLimit(256)] public Task<RegistrationResponse> Cancel(int id, CommunityVersionRequest input, CancellationToken ct) => service.Cancel(id, UserId, input, ct);
}
[Route("api/admin/registrations"), Authorize(Roles = "Admin")]
public sealed class AdminRegistrationsController(RegistrationService service) : CommunityController
{
    [HttpGet] public Task<AdminRegistrationPageResponse> List([FromQuery] RegistrationQuery query, CancellationToken ct) => service.AdminList(query, ct);
    [HttpGet("{id:int}")] public Task<RegistrationResponse> Detail(int id, CancellationToken ct) => service.Detail(id, null, ct);
    [HttpPut("{id:int}"), RequestSizeLimit(256)] public Task<RegistrationResponse> Review(int id, RegistrationReviewRequest input, CancellationToken ct) => service.Review(id, UserId, input, ct);
}
[Route("api/queries"), Authorize]
public sealed class QueriesController(SupportQueryService service) : CommunityController
{
    [HttpGet] public Task<PagedResponse<QueryResponse>> List([FromQuery] SupportQueryFilter query, CancellationToken ct) => service.List(query, UserId, ct);
    [HttpGet("{id:int}")] public Task<QueryResponse> Detail(int id, CancellationToken ct) => service.Detail(id, UserId, ct);
    [HttpPost, RequestSizeLimit(16384)] public async Task<ActionResult<QueryResponse>> Create(QueryCreateRequest input, CancellationToken ct)
    { var row = await service.Create(UserId, input, ct); return Created($"/api/queries/{row.Id}", row); }
    [HttpGet("{id:int}/replies")] public Task<PagedResponse<ReplyResponse>> Replies(int id, [FromQuery] CommunityQuery query, CancellationToken ct) => service.Replies(id, UserId, query, ct);
    [HttpPost("{id:int}/replies"), RequestSizeLimit(16384)] public Task<QueryResponse> Reply(int id, QueryReplyRequest input, CancellationToken ct) => service.Reply(id, UserId, false, input, ct);
}
[Route("api/admin/queries"), Authorize(Roles = "Admin")]
public sealed class AdminQueriesController(SupportQueryService service) : CommunityController
{
    [HttpGet] public Task<PagedResponse<QueryResponse>> List([FromQuery] SupportQueryFilter query, CancellationToken ct) => service.List(query, null, ct);
    [HttpGet("{id:int}")] public Task<QueryResponse> Detail(int id, CancellationToken ct) => service.Detail(id, null, ct);
    [HttpGet("{id:int}/replies")] public Task<PagedResponse<ReplyResponse>> Replies(int id, [FromQuery] CommunityQuery query, CancellationToken ct) => service.Replies(id, null, query, ct);
    [HttpPost("{id:int}/replies"), RequestSizeLimit(16384)] public Task<QueryResponse> Reply(int id, QueryReplyRequest input, CancellationToken ct) => service.Reply(id, UserId, true, input, ct);
    [HttpPut("{id:int}/status"), RequestSizeLimit(256)] public Task<QueryResponse> Status(int id, QueryStatusRequest input, CancellationToken ct) => service.SetStatus(id, input, ct);
}
[Route("api/invitations"), Authorize]
public sealed class InvitationsController(InvitationService service) : CommunityController
{
    [HttpGet("settings")] public InvitationSettingsResponse Settings() => service.Settings();
    [HttpGet] public Task<PagedResponse<InvitationResponse>> List([FromQuery] InvitationQuery query, CancellationToken ct) => service.List(query, UserId, ct);
    [HttpGet("{id:int}")] public Task<InvitationResponse> Detail(int id, CancellationToken ct) => service.Detail(id, UserId, ct);
    [HttpPost, RequestSizeLimit(8192)] public async Task<ActionResult<InvitationResponse>> Create(InvitationCreateRequest input, CancellationToken ct)
    { var row = await service.Create(UserId, input, ct); return Created($"/api/invitations/{row.Id}", row); }
    [HttpPost("{id:int}/retry"), RequestSizeLimit(256)] public Task<InvitationResponse> Retry(int id, CommunityActionRequest input, CancellationToken ct) => service.Retry(id, UserId, ct);
}
[Route("api/admin/invitations"), Authorize(Roles = "Admin")]
public sealed class AdminInvitationsController(InvitationService service) : CommunityController
{
    [HttpGet] public Task<PagedResponse<InvitationResponse>> List([FromQuery] InvitationQuery query, CancellationToken ct) => service.List(query, null, ct);
    [HttpGet("{id:int}")] public Task<InvitationResponse> Detail(int id, CancellationToken ct) => service.Detail(id, null, ct);
    [HttpPost("{id:int}/retry"), RequestSizeLimit(256)] public Task<InvitationResponse> Retry(int id, CommunityActionRequest input, CancellationToken ct) => service.Retry(id, null, ct);
}
[Route("api/gallery"), AllowAnonymous]
public sealed class GalleryController(GalleryService service, ProjectAdminAccess access) : CommunityController
{
    [HttpGet] public Task<PagedResponse<GalleryResponse>> List([FromQuery] GalleryQuery query, CancellationToken ct) => service.List(query, false, ct);
    [HttpGet("/api/media/{fileName}")] public async Task<IActionResult> Image(string fileName, CancellationToken ct)
    {
        var admin = User.IsInRole("Admin");
        var image = await service.Open(fileName, admin, ct, admin ? access.UserId : null,
            admin ? await access.Projects(GiveAid.Api.Entities.ProjectPermission.Content, ct) : null,
            admin ? await access.Projects(GiveAid.Api.Entities.ProjectPermission.Recruitment, ct) : null);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
        Response.Headers.CacheControl = "no-store";
        return File(image.Bytes, image.ContentType);
    }
}
[Route("api/admin/gallery"), Authorize(Roles = "Admin")]
public sealed class AdminGalleryController(GalleryService service) : CommunityController
{
    [HttpGet] public Task<PagedResponse<GalleryResponse>> List([FromQuery] GalleryQuery query, CancellationToken ct) => service.List(query, true, ct);
    [HttpPost, Consumes("multipart/form-data"), RequestSizeLimit(6 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<ActionResult<GalleryResponse>> Upload([FromForm] GalleryUploadRequest input, CancellationToken ct)
    { var row = await service.Upload(input, ct); return Created(row.ImageUrl, row); }
    [HttpPut("{id:int}"), RequestSizeLimit(2048)] public Task<GalleryResponse> Edit(int id, GalleryEditRequest input, CancellationToken ct) => service.Edit(id, input, ct);
    [HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id, CancellationToken ct) { await service.Delete(id, ct); return NoContent(); }
}
