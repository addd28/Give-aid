using GiveAid.Api.DTOs;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GiveAid.Api.Controllers;

[ApiController, Route("api/ngos"), AllowAnonymous]
public sealed class NgosController(DirectoryService directory) : ControllerBase
{
    [HttpGet] public Task<PagedResponse<NgoResponse>> List([FromQuery] PageQuery query, CancellationToken ct) => directory.Ngos(query, false, ct);
    [HttpGet("{slug}")] public Task<NgoResponse> Detail(string slug, CancellationToken ct) => directory.NgoBySlug(slug, ct);
    [HttpGet("{slug}/programmes")] public Task<PagedResponse<NgoProgrammeResponse>> Programmes(string slug, [FromQuery] PageQuery query, CancellationToken ct) => directory.Programmes(slug, query, ct);
}

[ApiController, Route("api/causes"), AllowAnonymous]
public sealed class CausesController(DirectoryService directory) : ControllerBase
{
    [HttpGet] public Task<PagedResponse<CauseResponse>> List([FromQuery] PageQuery query, CancellationToken ct) => directory.Causes(query, false, ct);
    [HttpGet("{slug}")] public Task<CauseResponse> Detail(string slug, CancellationToken ct) => directory.CauseBySlug(slug, ct);
}

[ApiController, Route("api/admin/ngos"), Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminNgosController(DirectoryService directory) : ControllerBase
{
    [HttpGet] public Task<PagedResponse<NgoResponse>> List([FromQuery] PageQuery query, CancellationToken ct) => directory.Ngos(query, true, ct);
    [HttpGet("{id:int}")] public Task<NgoResponse> Detail(int id, CancellationToken ct) => directory.NgoById(id, ct);
    [HttpPost] public async Task<ActionResult<NgoResponse>> Create(NgoRequest request, CancellationToken ct)
    {
        var row = await directory.SaveNgo(null, request, ct);
        return Created($"/api/admin/ngos/{row.Id}", row);
    }
    [HttpPut("{id:int}")] public Task<NgoResponse> Update(int id, NgoRequest request, CancellationToken ct) => directory.SaveNgo(id, request, ct);
    // Soft-delete preserves programme/donation references and allows explicit reactivation with PUT.
    [HttpDelete("{id:int}")] public async Task<IActionResult> Hide(int id, CancellationToken ct)
    { await directory.HideNgo(id, ct); return NoContent(); }
}

[ApiController, Route("api/admin/causes"), Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminCausesController(DirectoryService directory) : ControllerBase
{
    [HttpGet] public Task<PagedResponse<CauseResponse>> List([FromQuery] PageQuery query, CancellationToken ct) => directory.Causes(query, true, ct);
    [HttpGet("{id:int}")] public Task<CauseResponse> Detail(int id, CancellationToken ct) => directory.CauseById(id, ct);
    [HttpPost] public async Task<ActionResult<CauseResponse>> Create(CauseRequest request, CancellationToken ct)
    {
        var row = await directory.SaveCause(null, request, ct);
        return Created($"/api/admin/causes/{row.Id}", row);
    }
    [HttpPut("{id:int}")] public Task<CauseResponse> Update(int id, CauseRequest request, CancellationToken ct) => directory.SaveCause(id, request, ct);
    [HttpDelete("{id:int}")] public async Task<IActionResult> Hide(int id, CancellationToken ct)
    { await directory.HideCause(id, ct); return NoContent(); }
}
