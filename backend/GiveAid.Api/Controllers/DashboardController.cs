using System.Globalization;
using System.Security.Claims;
using GiveAid.Api.DTOs;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GiveAid.Api.Controllers;

[ApiController, Authorize, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DashboardController(DashboardService service) : ControllerBase
{
    [HttpGet("api/admin/dashboard"), Authorize(Roles = "Admin")]
    public Task<AdminDashboardResponse> Admin(CancellationToken ct) => service.Admin(ct);

    [HttpGet("api/dashboard/me")]
    public Task<MemberDashboardResponse> Member(CancellationToken ct) =>
        service.Member(int.Parse(User.FindFirstValue("sub")!, CultureInfo.InvariantCulture), ct);
}
