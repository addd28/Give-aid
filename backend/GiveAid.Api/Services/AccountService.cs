using System.ComponentModel.DataAnnotations;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class AccountService(GiveAidDbContext db, IPasswordHasher<User> hasher,
    TokenService tokens, TimeProvider clock)
{
    // A real hash keeps nonexistent-account logins on the same expensive verification path.
    private static readonly User DummyUser = new();
    private static readonly string DummyHash = new PasswordHasher<User>().HashPassword(DummyUser, Guid.NewGuid().ToString());

    public static UserResponse ToResponse(User user) => new(user.Id, user.FullName, user.Email,
        user.Phone, user.Occupation, user.OrganizationName, user.Role.ToString(), user.IsActive,
        user.CreatedAtUtc, Convert.ToBase64String(user.RowVersion));
    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public async Task<AuthResponse> Register(RegisterRequest request, CancellationToken ct)
    {
        tokens.EnsureConfigured();
        var user = await CreateUser(request, UserRole.User, ct);
        return tokens.Issue(user);
    }

    private async Task<User> CreateUser(RegisterRequest request, UserRole role, CancellationToken ct)
    {
        var email = request.Email.Trim();
        var normalized = email.ToUpperInvariant();
        if (normalized.Length > 254) throw new ApiProblemException(400, "The email address is too long.");
        if (await db.Users.AnyAsync(x => x.NormalizedEmail == normalized, ct))
            throw new ApiProblemException(409, "This email address is already registered.");
        var user = new User
        {
            Email = email, NormalizedEmail = normalized, FullName = request.FullName.Trim(),
            Phone = Optional(request.Phone), Occupation = Optional(request.Occupation),
            OrganizationName = Optional(request.OrganizationName), Role = role, IsActive = true,
            CreatedAtUtc = clock.GetUtcNow().UtcDateTime
        };
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return user;
    }

    public async Task<AuthResponse> Login(LoginRequest request, CancellationToken ct)
    {
        tokens.EnsureConfigured();
        var normalized = request.Email.Trim().ToUpperInvariant();
        var user = await db.Users.SingleOrDefaultAsync(x => x.NormalizedEmail == normalized, ct);
        var result = hasher.VerifyHashedPassword(user ?? DummyUser, user?.PasswordHash ?? DummyHash, request.Password);
        if (user is null || !user.IsActive || result == PasswordVerificationResult.Failed)
            throw new ApiProblemException(401, "The email or password is incorrect, or the account is deactivated.");
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = hasher.HashPassword(user, request.Password);
            user.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
            await db.SaveChangesAsync(ct);
        }
        return tokens.Issue(user);
    }

    public async Task<UserResponse> Profile(int userId, CancellationToken ct) =>
        ToResponse(await ActiveUser(userId, ct));

    private async Task<User> ActiveUser(int id, CancellationToken ct) =>
        await db.Users.SingleOrDefaultAsync(x => x.Id == id && x.IsActive, ct)
        ?? throw new ApiProblemException(401, "Your session has expired. Please sign in again.");

    public async Task<UserResponse> UpdateProfile(int userId, ProfileRequest request, CancellationToken ct)
    {
        var user = await ActiveUser(userId, ct);
        byte[] version;
        try { version = Convert.FromBase64String(request.RowVersion); }
        catch (FormatException) { throw new ApiProblemException(400, "Your profile version is invalid. Please reload your profile."); }
        if (version.Length != 8) throw new ApiProblemException(400, "Your profile version is invalid. Please reload your profile.");
        db.Entry(user).Property(x => x.RowVersion).OriginalValue = version;
        user.FullName = request.FullName.Trim(); user.Phone = Optional(request.Phone);
        user.Occupation = Optional(request.Occupation); user.OrganizationName = Optional(request.OrganizationName);
        user.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        return ToResponse(user);
    }

    public async Task<PagedResponse<UserResponse>> Users(PageQuery page, CancellationToken ct)
    {
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(page.Search))
            query = query.Where(x => x.FullName.Contains(page.Search.Trim()) || x.Email.Contains(page.Search.Trim()));
        var total = await query.CountAsync(ct);
        // PasswordHash is never selected by the administrative list query.
        var rows = await query.OrderBy(x => x.Id).Skip((page.Page - 1) * page.PageSize).Take(page.PageSize)
            .Select(x => new { x.Id, x.FullName, x.Email, x.Phone, x.Occupation, x.OrganizationName,
                x.Role, x.IsActive, x.CreatedAtUtc, x.RowVersion }).ToListAsync(ct);
        return new(rows.Select(x => new UserResponse(x.Id, x.FullName, x.Email, x.Phone, x.Occupation,
            x.OrganizationName, x.Role.ToString(), x.IsActive, x.CreatedAtUtc, Convert.ToBase64String(x.RowVersion))).ToList(),
            total, page.Page, page.PageSize);
    }

    public async Task BootstrapAdmin(IConfiguration config, IHostEnvironment environment, CancellationToken ct)
    {
        if (!environment.IsDevelopment()) throw new InvalidOperationException("Admin bootstrap is available only in Development.");
        var request = new RegisterRequest { FullName = config["BootstrapAdmin:FullName"] ?? "Give-AID Administrator",
            Email = config["BootstrapAdmin:Email"] ?? "", Password = config["BootstrapAdmin:Password"] ?? "" };
        if (!Validator.TryValidateObject(request, new ValidationContext(request), [], true))
            throw new InvalidOperationException("Configure a valid BootstrapAdmin:Email and a 12–128 character password using user-secrets or environment variables.");
        var email = request.Email.Trim().ToUpperInvariant();
        var existing = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.NormalizedEmail == email, ct);
        if (existing is not null)
        {
            if (existing.Role != UserRole.Admin || !existing.IsActive)
                throw new InvalidOperationException("This email already exists. Bootstrap does not promote or overwrite existing accounts.");
            return;
        }
        await CreateUser(request, UserRole.Admin, ct);
    }
}
