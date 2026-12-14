using System.Security.Claims;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Controllers;

[ApiController, Route("api/checkout"), AllowAnonymous, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CheckoutController(RecipientService service) : ControllerBase
{
    [HttpGet] public Task<CheckoutInfo> Info([FromQuery] int? programmeId, CancellationToken ct) => service.Info(programmeId, ct);
}
[ApiController, Route("api/admin/recipients"), Authorize(Roles = "Admin"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PaymentRecipientsController(RecipientService service, ProjectAdminAccess adminAccess) : ControllerBase
{
    [HttpGet] public Task<IReadOnlyList<RecipientResponse>> List(CancellationToken ct) => service.List(ct);
    [HttpGet("/api/admin/programmes/{id:int}/recipients")] public async Task<IReadOnlyList<RecipientResponse>> ProjectList(int id, CancellationToken ct)
    { await adminAccess.Require(id, ProjectPermission.Payments, ct); return await service.List(ct, id); }
    [HttpPost] public async Task<IActionResult> Create(RecipientRequest input, CancellationToken ct) { await service.Save(null, input, ct); return NoContent(); }
    [HttpPut("{id:int}")] public async Task<IActionResult> Save(int id, RecipientRequest input, CancellationToken ct) { await service.Save(id, input, ct); return NoContent(); }
    [HttpPost("{id:int}/connection-check")] public async Task<IActionResult> CheckConnection(int id, CancellationToken ct) { await service.CheckConnection(id, ct); return NoContent(); }
    [HttpPut("/api/admin/programmes/{id:int}/recipient")] public async Task<IActionResult> Assign(int id, RecipientAssignment input, CancellationToken ct)
    { await adminAccess.Require(id, ProjectPermission.Payments, ct); await service.Assign(id, input, ct); return NoContent(); }
}
[ApiController, Route("api/paypal/donations/{id:long}"), AllowAnonymous, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PayPalController(GiveAidDbContext db, GuestDonationAccess access, RecipientService recipients, PayPalService service, GuestDonationReceipt receipts, ProjectAdminAccess adminAccess) : ControllerBase
{
    private async Task AuthorizeDonation(long id, CancellationToken ct, bool allowAdmin = true)
    {
        if (!string.IsNullOrWhiteSpace(Request.Headers[GuestDonationAccess.AccessHeader]))
        { await access.RequireDonation(id, Request.Headers[GuestDonationAccess.AccessHeader].ToString(), ct); return; }
        if (User.Identity?.IsAuthenticated == true)
        {
            var owner = int.Parse(User.FindFirstValue("sub")!);
            var donation = await db.Donations.Where(x => x.Id == id).Select(x => new { x.UserId, x.ProgrammeId }).SingleOrDefaultAsync(ct);
            if (donation is null || (donation.UserId != owner && !(allowAdmin && User.IsInRole("Admin")))) throw new ApiProblemException(404, "Donation not found.");
            if (donation.UserId != owner) await adminAccess.Require(donation.ProgrammeId, ProjectPermission.Payments, ct);
        }
        else await access.RequireDonation(id, Request.Headers[GuestDonationAccess.AccessHeader].ToString(), ct);
    }
    [HttpGet("configuration")]
    public async Task<CheckoutInfo> Configuration(long id, CancellationToken ct)
    {
        await AuthorizeDonation(id, ct); var d = await db.Donations.AsNoTracking().SingleAsync(x => x.Id == id, ct);
        var account = (!d.IsCampaignSandboxTest || recipients.AllowsCampaignSandboxTestPayments) && d.RecipientConfigurationKey is {} key
            ? recipients.Account(key, d.RecipientMerchantId ?? "") : null;
        return new(d.IsGiveAidSupport ? "Donate to Give-AID" : await db.Programmes.Where(x => x.Id == d.ProgrammeId).Select(x => x.Title).SingleOrDefaultAsync(ct) ?? "Legacy donation",
            d.RecipientName ?? "Recipient unavailable", null, account != null, account == null ? "The saved recipient REST app is not configured." : null,
            account?.ClientId, d.RecipientMerchantId, CardFieldsEnabled: account?.CardFieldsEnabled == true,
            IsCampaignSandboxTest: d.IsCampaignSandboxTest);
    }
    [HttpPost("order"), RequestSizeLimit(256)] public async Task<PayPalResult> Create(long id, PaymentCheckRequest input, CancellationToken ct)
    { await AuthorizeDonation(id, ct, false); return await service.Process(id, false, false, ct); }
    [HttpPost("mobile-order"), RequestSizeLimit(256)]
    public async Task<PayPalResult> CreateMobile(long id, PaymentCheckRequest input,
        [FromServices] IConfiguration config, [FromServices] IWebHostEnvironment environment, CancellationToken ct)
    {
        await AuthorizeDonation(id, ct, false);
        var configured = config["PayPal:MobileReturnBaseUrl"] ?? (environment.IsDevelopment() ? "http://localhost:5080" : null);
        if (!Uri.TryCreate(configured, UriKind.Absolute, out var returnBase) || returnBase.UserInfo.Length != 0 ||
            (returnBase.Scheme != Uri.UriSchemeHttps && !(environment.IsDevelopment() && returnBase.IsLoopback && returnBase.Scheme == Uri.UriSchemeHttp)))
            throw new ApiProblemException(503, "The mobile PayPal return URL is not configured.");
        return await service.Process(id, false, false, ct, walletReturnBase: returnBase);
    }
    [HttpPost("capture"), RequestSizeLimit(256)] public async Task<PayPalResult> Capture(long id, PaymentCheckRequest input, CancellationToken ct)
    {
        await AuthorizeDonation(id, ct); var result = await service.Process(id, true, false, ct);
        if (result.Status == "Succeeded" && !string.IsNullOrWhiteSpace(Request.Headers[GuestDonationAccess.AccessHeader])) await receipts.Send(id, Request.Headers[GuestDonationAccess.AccessHeader].ToString(), ct);
        return result;
    }
    [HttpPost("cancel"), RequestSizeLimit(256)] public async Task<PayPalResult> Cancel(long id, PaymentCheckRequest input, CancellationToken ct)
    { await AuthorizeDonation(id, ct, false); return await service.Process(id, false, true, ct); }
}

[ApiController, AllowAnonymous, Route("api/mobile/paypal"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PayPalMobileReturnController : ControllerBase
{
    [HttpGet("return")]
    public ContentResult Approved() => Render(
        approved: true,
        badge: "Payment Approved",
        title: "Thank You for Your Generosity!",
        subtitle: "Your PayPal contribution has been approved and is turning care into real community impact.",
        hintTitle: "Return to the GIVE-AID app",
        hintBody: "Switch back to the GIVE-AID app now — your donation confirmation and thank-you receipt will appear automatically.");

    [HttpGet("cancel")]
    public ContentResult Canceled() => Render(
        approved: false,
        badge: "Checkout Canceled",
        title: "No Payment Was Charged",
        subtitle: "You closed PayPal checkout before completing payment. Your card or account was not charged.",
        hintTitle: "Return to the GIVE-AID app",
        hintBody: "Switch back to the GIVE-AID app anytime if you would like to try again or support another campaign.");

    private ContentResult Render(bool approved, string badge, string title, string subtitle, string hintTitle, string hintBody)
    {
        var heroBg = approved
            ? "linear-gradient(145deg,#19352D 0%,#2D5B4C 60%,#3B7361 100%)"
            : "linear-gradient(145deg,#3A322C 0%,#5B4A40 100%)";
        var iconSvg = approved
            ? "<svg width=\"32\" height=\"32\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"#8BE2B0\" stroke-width=\"2.6\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M20 6 9 17l-5-5\"/></svg>"
            : "<svg width=\"30\" height=\"30\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"#F3C2A8\" stroke-width=\"2.4\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M18 6 6 18\"/><path d=\"m6 6 12 12\"/></svg>";
        var pillColor = approved ? "#24473D" : "#7A4634";
        var pillBg = approved ? "#E7F2EC" : "#FCECE6";
        var statusLine = approved ? "PayPal approved · Auto-confirming in app" : "Checkout canceled · No charge made";

        return Content($$"""
        <!doctype html>
        <html lang="en-US">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <meta name="referrer" content="no-referrer">
          <title>{{title}} — GIVE-AID</title>
          <style>
            * { box-sizing: border-box; }
            body {
              margin: 0;
              min-height: 100dvh;
              display: flex;
              align-items: center;
              justify-content: center;
              padding: 20px;
              font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif;
              color: #172D24;
              background:
                radial-gradient(circle at 12% 14%, rgba(53,104,89,0.12), transparent 42%),
                radial-gradient(circle at 88% 84%, rgba(231,170,141,0.22), transparent 45%),
                #FAF7F0;
            }
            .card {
              width: 100%;
              max-width: 420px;
              background: #FFFFFF;
              border: 1px solid #DCE3DA;
              border-radius: 28px;
              overflow: hidden;
              box-shadow: 0 20px 48px rgba(23,45,36,0.12);
              animation: rise .45s cubic-bezier(.16,1,.3,1) both;
            }
            @keyframes rise {
              from { opacity: 0; transform: translateY(14px) scale(.98); }
              to { opacity: 1; transform: translateY(0) scale(1); }
            }
            .hero {
              position: relative;
              padding: 28px 24px 30px;
              text-align: center;
              color: #FFFFFF;
              background: {{heroBg}};
              overflow: hidden;
            }
            .hero::before {
              content: "";
              position: absolute;
              width: 170px; height: 170px;
              right: -46px; top: -54px;
              border-radius: 50%;
              background: rgba(255,255,255,0.07);
              pointer-events: none;
            }
            .hero::after {
              content: "";
              position: absolute;
              width: 120px; height: 120px;
              left: -34px; bottom: -46px;
              border-radius: 50%;
              background: rgba(231,170,141,0.12);
              pointer-events: none;
            }
            .brand {
              display: inline-flex;
              align-items: center;
              gap: 7px;
              padding: 5px 12px;
              border-radius: 999px;
              background: rgba(255,255,255,0.13);
              border: 1px solid rgba(255,255,255,0.2);
              font-size: 11px;
              font-weight: 800;
              letter-spacing: .1em;
              color: #EFF6F2;
            }
            .medallion {
              width: 68px;
              height: 68px;
              margin: 18px auto 14px;
              border-radius: 50%;
              display: grid;
              place-items: center;
              background: rgba(255,255,255,0.12);
              border: 1.5px solid rgba(255,255,255,0.28);
              box-shadow: 0 10px 26px rgba(0,0,0,0.16);
            }
            .badge {
              display: inline-block;
              margin-bottom: 8px;
              font-size: 12px;
              font-weight: 700;
              letter-spacing: .04em;
              color: #E7AA8D;
              text-transform: uppercase;
            }
            h1 {
              margin: 0 0 10px;
              font-size: 24px;
              line-height: 1.2;
              letter-spacing: -0.02em;
              color: #FFFFFF;
            }
            .subtitle {
              margin: 0 auto;
              max-width: 32ch;
              font-size: 14.5px;
              line-height: 1.55;
              color: #D7E7DF;
            }
            .body {
              padding: 22px 22px 24px;
              display: grid;
              gap: 14px;
            }
            .status-pill {
              display: inline-flex;
              align-items: center;
              justify-content: center;
              gap: 8px;
              padding: 9px 14px;
              border-radius: 999px;
              background: {{pillBg}};
              color: {{pillColor}};
              font-size: 13px;
              font-weight: 700;
            }
            .dot {
              width: 8px; height: 8px;
              border-radius: 50%;
              background: {{pillColor}};
            }
            .hint {
              padding: 15px 16px;
              border-radius: 16px;
              background: #FAF7F0;
              border: 1px solid #E5E1D6;
              text-align: left;
            }
            .hint strong {
              display: block;
              font-size: 14.5px;
              color: #172D24;
              margin-bottom: 4px;
            }
            .hint p {
              margin: 0;
              font-size: 13.5px;
              line-height: 1.5;
              color: #53635B;
            }
            .footer {
              text-align: center;
              font-size: 12px;
              color: #798780;
              padding-top: 2px;
            }
          </style>
        </head>
        <body>
          <main class="card">
            <section class="hero">
              <div class="brand">
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="#E7AA8D" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M19 14c1.49-1.46 3-3.21 3-5.5A5.5 5.5 0 0 0 16.5 3c-1.76 0-3 .5-4.5 2-1.5-1.5-2.74-2-4.5-2A5.5 5.5 0 0 0 2 8.5c0 2.3 1.5 4.05 3 5.5l7 7Z"/></svg>
                GIVE-AID
              </div>
              <div class="medallion">{{iconSvg}}</div>
              <div class="badge">{{badge}}</div>
              <h1>{{title}}</h1>
              <p class="subtitle">{{subtitle}}</p>
            </section>
            <section class="body">
              <div class="status-pill"><span class="dot"></span>{{statusLine}}</div>
              <div class="hint">
                <strong>{{hintTitle}}</strong>
                <p>{{hintBody}}</p>
              </div>
              <div class="footer">GIVE-AID · Transparent Community Giving</div>
            </section>
          </main>
        </body>
        </html>
        """, "text/html; charset=utf-8");
    }
}
