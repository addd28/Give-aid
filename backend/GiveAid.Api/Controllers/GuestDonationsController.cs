using GiveAid.Api.DTOs;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GiveAid.Api.Controllers;

[ApiController, Route("api/guest-donations"), AllowAnonymous, EnableRateLimiting("guest-donation")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GuestDonationsController(GuestDonationAccess access, DonationService donations, PaymentService payments, GuestDonationReceipt receipt) : ControllerBase
{
    private string AccessToken => Request.Headers[GuestDonationAccess.AccessHeader].ToString();
    [HttpPost("checkout"), RequestSizeLimit(256)]
    public GuestCheckoutResponse Checkout(PaymentCheckRequest request) => access.IssueCheckout();
    [HttpPost, RequestSizeLimit(4096)]
    public async Task<ActionResult<DonationResponse>> Create(CreateDonationRequest request, CancellationToken ct)
    {
        var result = await donations.CreateGuest(request, Request.Headers[GuestDonationAccess.CheckoutHeader].ToString(), ct);
        return result.Created ? Created($"/api/guest-donations/{result.Donation.Id}", result.Donation) : Ok(result.Donation);
    }
    [HttpGet("{id:long}")]
    public async Task<DonationDetailResponse> Detail(long id, CancellationToken ct)
    { await access.RequireDonation(id, AccessToken, ct); return await donations.Detail(id, null, ct); }
    [HttpPost("{id:long}/payments"), RequestSizeLimit(4096)]
    public async Task<ActionResult<PaymentResponse>> Pay(long id, StartPaymentRequest request, CancellationToken ct)
    {
        await access.RequireDonation(id, AccessToken, ct);
        var result = await payments.Start(id, null, request, ct);
        if (result.Status == "Succeeded") await receipt.Send(id, AccessToken, ct);
        return result.CanReconcile ? Accepted(result) : Ok(result);
    }
    [HttpPost("{id:long}/reconcile"), RequestSizeLimit(256)]
    public async Task<ActionResult<PaymentResponse>> Reconcile(long id, PaymentCheckRequest request, CancellationToken ct)
    {
        await access.RequireDonation(id, AccessToken, ct);
        var result = await payments.Reconcile(id, null, ct);
        if (result.Status == "Succeeded") await receipt.Send(id, AccessToken, ct);
        return result.CanReconcile ? Accepted(result) : Ok(result);
    }
    [HttpPost("{id:long}/cancel"), RequestSizeLimit(256)]
    public async Task<IActionResult> Cancel(long id, PaymentCheckRequest request, CancellationToken ct)
    { await access.RequireDonation(id, AccessToken, ct); await donations.Cancel(id, null, ct); return NoContent(); }
    [HttpPost("{id:long}/receipt"), RequestSizeLimit(256)]
    public async Task<IActionResult> Receipt(long id, PaymentCheckRequest request, CancellationToken ct)
    { await access.RequireDonation(id, AccessToken, ct); await receipt.Send(id, AccessToken, ct); return NoContent(); }
}
