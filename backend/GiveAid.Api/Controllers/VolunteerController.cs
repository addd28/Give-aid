using System.Security.Claims;
using GiveAid.Api.DTOs;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GiveAid.Api.Controllers;

[ApiController, Route("api/volunteer-opportunities")]
public sealed class VolunteerController(VolunteerService service) : ControllerBase
{
    [HttpGet] public Task<PagedResponse<OpportunityResponse>> List([FromQuery] PageQuery q, [FromQuery] string? search, CancellationToken ct) => service.Opportunities(q, false, search, null, ct);
    [HttpGet("{id:int}")] public Task<OpportunityResponse> Detail(int id, CancellationToken ct) => service.Opportunity(id, false, ct);
    [HttpPost("{id:int}/applications"), Authorize, RequestSizeLimit(6*1024*1024), RequestFormLimits(MultipartBodyLengthLimit=6*1024*1024)]
    public Task<ApplicationResponse> Apply(int id, [FromForm] ApplicationRequest input, CancellationToken ct) => service.Apply(id, int.Parse(User.FindFirstValue("sub")!), input, ct);
}
[ApiController, Route("api/applications"), Authorize, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ApplicationsController(VolunteerService service) : ControllerBase
{
    private int Owner => int.Parse(User.FindFirstValue("sub")!);
    [HttpGet] public Task<PagedResponse<ApplicationResponse>> List([FromQuery] PageQuery q, [FromQuery] string? status, CancellationToken ct) => service.Applications(Owner, null, status, null, q, ct);
    [HttpGet("{id:int}")] public Task<ApplicationResponse> Detail(int id, CancellationToken ct) => service.Application(id, Owner, ct);
    [HttpGet("{id:int}/cv")] public async Task<IActionResult> Cv(int id, CancellationToken ct)
    { var f = await service.Cv(id, Owner, ct); Response.Headers["X-Content-Type-Options"] = "nosniff"; return File(f.Bytes, f.Type, "my-cv.pdf"); }
}
[ApiController, Route("api/admin/volunteers"), Authorize(Roles = "Admin"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminVolunteerController(VolunteerService service) : ControllerBase
{
    private int Author => int.Parse(User.FindFirstValue("sub")!);
    [HttpGet("opportunities")] public Task<PagedResponse<OpportunityResponse>> List([FromQuery] PageQuery q, [FromQuery] string? search, [FromQuery] string? status, [FromQuery] int? programmeId, CancellationToken ct) => service.Opportunities(q, true, search, status, ct, programmeId);
    [HttpGet("opportunities/{id:int}")] public Task<OpportunityResponse> Detail(int id, CancellationToken ct) => service.Opportunity(id, true, ct);
    [HttpPost("opportunities")] public Task<OpportunityResponse> Create(OpportunityRequest input, CancellationToken ct) => service.SaveOpportunity(null, input, Author, ct);
    [HttpPut("opportunities/{id:int}")] public Task<OpportunityResponse> Save(int id, OpportunityRequest input, CancellationToken ct) => service.SaveOpportunity(id, input, Author, ct);
    [HttpGet("applications")] public Task<PagedResponse<ApplicationResponse>> Applications([FromQuery] int? opportunityId, [FromQuery] int? programmeId,
        [FromQuery] string? status, [FromQuery] string? search, [FromQuery] string? emailStatus, [FromQuery] PageQuery q, CancellationToken ct) =>
        service.Applications(null, opportunityId, status, search, q, ct, programmeId, emailStatus);
    [HttpGet("applications/{id:int}")] public Task<ApplicationResponse> Application(int id, CancellationToken ct) => service.Application(id, null, ct);
    [HttpGet("applications/{id:int}/cv")] public async Task<IActionResult> Cv(int id, CancellationToken ct)
    { var f = await service.Cv(id, null, ct); Response.Headers["X-Content-Type-Options"] = "nosniff"; return File(f.Bytes, f.Type, "candidate-cv.pdf"); }
    [HttpPut("applications/{id:int}/review")] public async Task<IActionResult> Review(int id, ApplicationReviewRequest input, CancellationToken ct) { await service.Review(id, input, Author, ct); return NoContent(); }
    [HttpPut("applications/{id:int}/interview")] public async Task<IActionResult> Schedule(int id, InterviewRequest input, CancellationToken ct) { await service.Schedule(id, input, Author, ct); return NoContent(); }
    [HttpPost("applications/{id:int}/interview/cancel")] public async Task<IActionResult> Cancel(int id, InterviewCancelRequest input, CancellationToken ct)
    { await service.CancelInterview(id, input, Author, ct); return NoContent(); }
    [HttpGet("applications/{id:int}/history")] public Task<object> History(int id, CancellationToken ct) => service.History(id, ct);
    [HttpPost("applications/{id:int}/interview/preview")] public Task<object> PreviewInterview(int id, InterviewRequest input, CancellationToken ct) => service.PreviewInterview(id, input, ct);
    [HttpPost("applications/{id:int}/interview/resend"), RequestSizeLimit(256)] public async Task<IActionResult> Resend(int id, PaymentCheckRequest input, CancellationToken ct) { await service.Send(id, ct); return NoContent(); }
}
