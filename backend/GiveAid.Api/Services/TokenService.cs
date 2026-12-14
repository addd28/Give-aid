using System.Globalization;
using System.Security.Claims;
using System.Text;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace GiveAid.Api.Services;

public sealed class TokenService(IConfiguration configuration, TimeProvider clock)
{
    public static string Issuer(IConfiguration config) => config["Jwt:Issuer"] ?? "GiveAid.Api";
    public static string Audience(IConfiguration config) => config["Jwt:Audience"] ?? "GiveAid.Web";
    public static SymmetricSecurityKey? SigningKey(IConfiguration config)
    {
        var key = config["Jwt:SigningKey"];
        return !string.IsNullOrWhiteSpace(key) && Encoding.UTF8.GetByteCount(key) >= 32
            ? new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)) : null;
    }

    public void EnsureConfigured()
    {
        if (SigningKey(configuration) is null)
            throw new ApiProblemException(503, "Configure Jwt:SigningKey using user-secrets or environment variables with at least 32 bytes.");
    }

    public AuthResponse Issue(User user)
    {
        EnsureConfigured();
        var now = clock.GetUtcNow();
        var expires = now.AddMinutes(30);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer(configuration), Audience = Audience(configuration),
            IssuedAt = now.UtcDateTime, NotBefore = now.UtcDateTime, Expires = expires.UtcDateTime,
            Subject = new ClaimsIdentity([
                new Claim("sub", user.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim("role", user.Role.ToString()), new Claim("jti", Guid.NewGuid().ToString("N"))]),
            SigningCredentials = new SigningCredentials(SigningKey(configuration)!, SecurityAlgorithms.HmacSha256)
        };
        return new AuthResponse(new JsonWebTokenHandler().CreateToken(descriptor), expires, AccountService.ToResponse(user));
    }
}
