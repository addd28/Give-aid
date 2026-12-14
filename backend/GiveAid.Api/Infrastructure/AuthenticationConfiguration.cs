using System.Security.Claims;
using System.Threading.RateLimiting;
using GiveAid.Api.Data;
using GiveAid.Api.Entities;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace GiveAid.Api.Infrastructure;

public static class AuthenticationConfiguration
{
    public static IServiceCollection AddGiveAidAuthentication(this IServiceCollection services, IConfiguration config)
    {
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<AccountService>(); services.AddScoped<DirectoryService>(); services.AddSingleton<TokenService>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.IncludeErrorDetails = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true, ValidIssuer = TokenService.Issuer(config),
                ValidateAudience = true, ValidAudience = TokenService.Audience(config),
                ValidateLifetime = true, RequireExpirationTime = true,
                ValidateIssuerSigningKey = true, RequireSignedTokens = true,
                IssuerSigningKey = TokenService.SigningKey(config), ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ClockSkew = TimeSpan.FromSeconds(30), NameClaimType = "sub", RoleClaimType = "role"
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    if (!int.TryParse(context.Principal?.FindFirstValue("sub"), out var id))
                    { context.Fail("Invalid subject."); return; }
                    var db = context.HttpContext.RequestServices.GetRequiredService<GiveAidDbContext>();
                    var user = await db.Users.AsNoTracking().Where(x => x.Id == id && x.IsActive)
                        .Select(x => new { x.Role }).SingleOrDefaultAsync(context.HttpContext.RequestAborted);
                    // Re-check database state: disabled accounts and changed roles cannot keep using old claims.
                    if (user is null || user.Role.ToString() != context.Principal?.FindFirstValue("role"))
                        context.Fail("Account or role is no longer valid.");
                }
            };
        });
        services.AddAuthorization();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;
            options.AddPolicy("guest-donation", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
                { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
            options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
                { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
        });
        return services;
    }
}
