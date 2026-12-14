using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GiveAid.Api.DTOs;

public class PersonalDetailsRequest
{
    [Required, StringLength(150)]
    public string FullName { get; init; } = "";
    [StringLength(25), RegularExpression(@"^[0-9+(). \-]*$", ErrorMessage = "Enter a valid phone number.")]
    public string? Phone { get; init; }
    [StringLength(100)] public string? Occupation { get; init; }
    [StringLength(150)] public string? OrganizationName { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class RegisterRequest : PersonalDetailsRequest
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; init; } = "";
    [Required, StringLength(128, MinimumLength = 12)] public string Password { get; init; } = "";
}

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; init; } = "";
    [Required, StringLength(128)] public string Password { get; init; } = "";
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ProfileRequest : PersonalDetailsRequest
{
    [Required] public string RowVersion { get; init; } = "";
}

public sealed record UserResponse(int Id, string FullName, string Email, string? Phone,
    string? Occupation, string? OrganizationName, string Role, bool IsActive,
    DateTime CreatedAtUtc, string RowVersion);

public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAtUtc, UserResponse User);
