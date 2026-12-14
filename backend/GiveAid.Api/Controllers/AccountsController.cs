using System.Security.Claims;
using GiveAid.Api.DTOs;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GiveAid.Api.Controllers;

[ApiController, Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountsController(AccountService accounts) : ControllerBase
{
    [HttpPost("register"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct) =>
        Created("/api/auth/me", await accounts.Register(request, ct));
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("auth")]
    public Task<AuthResponse> Login(LoginRequest request, CancellationToken ct) => accounts.Login(request, ct);
    [HttpGet("me"), Authorize]
    public Task<UserResponse> Profile(CancellationToken ct) => accounts.Profile(UserId, ct);
    [HttpPut("me"), Authorize]
    public Task<UserResponse> UpdateProfile(ProfileRequest request, CancellationToken ct) => accounts.UpdateProfile(UserId, request, ct);
    private int UserId => int.Parse(User.FindFirstValue("sub")!, System.Globalization.CultureInfo.InvariantCulture);
}

[ApiController, Route("api/admin/users"), Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminUsersController(AccountService accounts) : ControllerBase
{
    [HttpGet] public Task<PagedResponse<UserResponse>> List([FromQuery] PageQuery query, CancellationToken ct) => accounts.Users(query, ct);
}
