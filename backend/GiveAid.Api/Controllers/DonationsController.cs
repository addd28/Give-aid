using System.Security.Claims;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Controllers;

[ApiController, Route("api/donations"), Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DonationsController(DonationService donations, PaymentService payments) : ControllerBase
{
    [HttpGet] public Task<PagedResponse<DonationResponse>> List([FromQuery] DonationQuery query, CancellationToken ct) => donations.List(query, UserId, ct);
    [HttpGet("{id:long}")] public Task<DonationDetailResponse> Detail(long id, CancellationToken ct) => donations.Detail(id, UserId, ct);
    [HttpPost, RequestSizeLimit(4096)] public async Task<ActionResult<DonationResponse>> Create(CreateDonationRequest request, CancellationToken ct)
    {
        var result = await donations.Create(UserId, request, ct);
        return result.Created ? Created($"/api/donations/{result.Donation.Id}", result.Donation) : Ok(result.Donation);
    }
    [HttpPost("{id:long}/payments"), RequestSizeLimit(4096)]
    public async Task<ActionResult<PaymentResponse>> Pay(long id, StartPaymentRequest request, CancellationToken ct) =>
        PaymentResult(await payments.Start(id, UserId, request, ct));
    [HttpPost("{id:long}/reconcile"), RequestSizeLimit(256)]
    public async Task<ActionResult<PaymentResponse>> Reconcile(long id, PaymentCheckRequest request, CancellationToken ct) =>
        PaymentResult(await payments.Reconcile(id, UserId, ct));
    [HttpPost("{id:long}/cancel"), RequestSizeLimit(256)]
    public async Task<IActionResult> Cancel(long id, PaymentCheckRequest request, CancellationToken ct)
    { await donations.Cancel(id, UserId, ct); return NoContent(); }
    private ActionResult<PaymentResponse> PaymentResult(PaymentResponse response) => response.CanReconcile ? Accepted(response) : Ok(response);
    private int UserId => int.Parse(User.FindFirstValue("sub")!, System.Globalization.CultureInfo.InvariantCulture);
}

[ApiController, Route("api/admin/donations"), Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminDonationsController(DonationService donations, PaymentService payments, GiveAidDbContext db, ProjectAdminAccess access) : ControllerBase
{
    [HttpGet] public async Task<PagedResponse<DonationResponse>> List([FromQuery] DonationQuery query, CancellationToken ct)
    { await access.Require(query.ProgrammeId, ProjectPermission.Payments, ct); return await donations.List(query, null, ct); }
    [HttpGet("statistics")] public async Task<DonationStatisticsResponse> Statistics([FromQuery] DonationQuery query, CancellationToken ct)
    { await access.Require(query.ProgrammeId, ProjectPermission.Payments, ct); return await donations.Statistics(query, ct); }
    [HttpGet("breakdown")] public async Task<PagedResponse<DonationBreakdownResponse>> Breakdown([FromQuery] DonationBreakdownQuery query, CancellationToken ct)
    { await access.Require(query.ProgrammeId, ProjectPermission.Payments, ct); return await donations.Breakdown(query, ct); }
    [HttpGet("{id:long}")] public async Task<DonationDetailResponse> Detail(long id, CancellationToken ct)
    { await RequireDonation(id, ct); return await donations.Detail(id, null, ct); }
    [HttpPost("{id:long}/reconcile"), RequestSizeLimit(256)]
    public async Task<ActionResult<PaymentResponse>> Reconcile(long id, PaymentCheckRequest request, CancellationToken ct)
    { await RequireDonation(id, ct); var response = await payments.Reconcile(id, null, ct); return response.CanReconcile ? Accepted(response) : Ok(response); }

    private async Task RequireDonation(long id, CancellationToken ct)
    {
        var row = await db.Donations.Where(x => x.Id == id).Select(x => new { x.ProgrammeId }).SingleOrDefaultAsync(ct)
            ?? throw new ApiProblemException(404, "Donation not found.");
        await access.Require(row.ProgrammeId, ProjectPermission.Payments, ct);
    }
}
