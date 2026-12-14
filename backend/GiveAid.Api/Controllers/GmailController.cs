using System.ComponentModel.DataAnnotations;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GiveAid.Api.Controllers;

[ApiController, Authorize(Roles = "Admin"), Route("api/admin/gmail"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GmailController(GmailDelivery gmail, ProjectAdminAccess access, IConfiguration config) : ControllerBase
{
    [HttpGet] public async Task<object> Status(CancellationToken ct) { await access.RequireGlobal(ct); return await gmail.Status(ct); }
    [HttpPost("connect")] public async Task<object> Connect(CancellationToken ct)
    { await access.RequireGlobal(ct); return new { url = await gmail.Start(ct) }; }
    [HttpPost("test")] public async Task<IActionResult> Test(GmailTestRequest request, CancellationToken ct)
    {
        await access.RequireGlobal(ct);
        if (!string.Equals(request.Email, config["Gmail:TestInbox"], StringComparison.OrdinalIgnoreCase))
            throw new ApiProblemException(400, "Enter the designated test inbox configured for Give-AID.");
        await gmail.Send(request.Email, "Give-AID test email", "Give-AID successfully sent this Gmail test message.", ct);
        return NoContent();
    }

    [AllowAnonymous, HttpGet("/api/gmail/callback")]
    public async Task<IActionResult> Callback(string? state, string? code, CancellationToken ct)
    {
        var status = "failed";
        if (!string.IsNullOrWhiteSpace(state) && state.Length <= 64 && !string.IsNullOrWhiteSpace(code) && code.Length <= 2048)
        {
            try { await gmail.Connect(state, code, ct); status = "connected"; }
            catch (Exception ex) when (ex is ApiProblemException or HttpRequestException or System.Text.Json.JsonException) { }
        }
        return Redirect(gmail.Website + "/admin/settings/gmail?result=" + status);
    }
}

public sealed class GmailTestRequest { [Required, EmailAddress, StringLength(254)] public string Email { get; init; } = ""; }
