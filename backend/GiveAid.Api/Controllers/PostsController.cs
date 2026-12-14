using GiveAid.Api.DTOs;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GiveAid.Api.Controllers;

[ApiController, AllowAnonymous, Route("api/posts")]
public sealed class PostsController(EditorialService posts) : ControllerBase
{
    [HttpGet] public Task<PagedResponse<PostResponse>> List([FromQuery] PageQuery page, int? programmeId, string? kind, string? search, CancellationToken ct) => posts.List(false, programmeId, kind, search, page, null, ct);
    [HttpGet("{id:int}")] public Task<PostResponse> Get(int id, CancellationToken ct) => posts.Get(id, false, ct);
    [HttpGet("opening/{id:int}")] public async Task<IActionResult> Opening(int id, CancellationToken ct) => await posts.Opening(id, ct) is {} post ? Ok(post) : NoContent();
}

[ApiController, Authorize(Roles = "Admin"), Route("api/admin/posts")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminPostsController(EditorialService posts) : ControllerBase
{
    [HttpGet] public Task<PagedResponse<PostResponse>> List([FromQuery] PageQuery page, int? programmeId, string? kind, string? search, string? status, CancellationToken ct) => posts.List(true, programmeId, kind, search, page, status, ct);
    [HttpGet("{id:int}")] public Task<PostResponse> Get(int id, CancellationToken ct) => posts.Get(id, true, ct);
    [HttpPost] public Task<PostResponse> Create(PostRequest input, CancellationToken ct) => posts.Save(null, input, ct);
    [HttpPut("{id:int}")] public Task<PostResponse> Edit(int id, PostRequest input, CancellationToken ct) => posts.Save(id, input, ct);
    [HttpPut("{id:int}/close")] public async Task<IActionResult> Close(int id, VersionRequest input, CancellationToken ct) { await posts.Close(id, input, ct); return NoContent(); }
}
