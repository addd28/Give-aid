using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace GiveAid.Api.Tests;

public sealed class AuthenticationBoundaryTests
{
    internal const string TestKey = "Test-only-signing-key-never-use-for-real-accounts-0123456789abcdef";

    [Fact]
    public async Task AnonymousAdminAndProfileRequests_AreRejectedBeforeOpeningDatabase()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:GiveAid"] = "", ["Jwt:SigningKey"] = TestKey })));
        using var client = factory.CreateClient();
        foreach (var path in new[] { "/api/auth/me", "/api/admin/users", "/api/admin/ngos", "/api/admin/causes", "/api/admin/dashboard", "/api/dashboard/me" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path, TestContext.Current.CancellationToken)).StatusCode);
        foreach (var path in new[] { "/api/admin/ngos", "/api/admin/causes" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(path, new { }, TestContext.Current.CancellationToken)).StatusCode);
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("signature")]
    [InlineData("subject")]
    public async Task InvalidJwt_IsRejectedWithoutDatabase(string fault)
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:GiveAid"] = "", ["Jwt:SigningKey"] = TestKey })));
        var now = DateTime.UtcNow;
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = fault == "issuer" ? "WrongIssuer" : "GiveAid.Api",
            Audience = fault == "audience" ? "WrongAudience" : "GiveAid.Web",
            Subject = new ClaimsIdentity([new Claim("sub", fault == "subject" ? "bad-id" : "1"), new Claim("role", "Admin")]),
            IssuedAt = now.AddHours(-2), NotBefore = now.AddHours(-2),
            Expires = fault == "expired" ? now.AddHours(-1) : now.AddMinutes(10),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
                fault == "signature" ? TestKey + "wrong" : TestKey)), SecurityAlgorithms.HmacSha256)
        });
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/admin/users", TestContext.Current.CancellationToken)).StatusCode);
    }
}

[Collection("SqlServerDatabase")]
public sealed class Phase03ApiTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [SqlServerFact]
    public async Task RegisterLogin_ValidateHashDuplicateEmailAndRejectRoleEscalation()
    {
        await using var app = await ApiScenario.Open();
        using var client = app.Client;
        var email = $"{Guid.NewGuid():N}@example.invalid";
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/register",
            new { fullName = "", email = "invalid", password = "short" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/register",
            new { fullName = "Test", email, password = ApiScenario.Password, role = "Admin" }, Ct)).StatusCode);
        using var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
            { FullName = "Người kiểm thử", Email = email, Password = ApiScenario.Password, Occupation = "Giáo viên" }, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;
        Assert.Equal("User", auth.User.Role);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var raw = await response.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("passwordHash", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("normalizedEmail", raw, StringComparison.OrdinalIgnoreCase);
        await using (var db = app.Context())
        {
            var user = await db.Users.SingleAsync(x => x.Id == auth.User.Id, Ct);
            Assert.NotEqual(ApiScenario.Password, user.PasswordHash);
            Assert.Equal(PasswordVerificationResult.Success,
                new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, ApiScenario.Password));
            Assert.Equal(email.ToUpperInvariant(), user.NormalizedEmail);
        }
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
            { FullName = "Trùng email", Email = email.ToUpperInvariant(), Password = ApiScenario.Password }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Email = email, Password = "wrong-password-value" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Email = email.ToUpperInvariant(), Password = ApiScenario.Password }, Ct)).StatusCode);
        client.DefaultRequestHeaders.Authorization = new("Bearer", auth.AccessToken);
        foreach (var path in new[] { "/api/admin/users", "/api/admin/ngos", "/api/admin/causes" })
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/admin/ngos", new NgoRequest { Name = "Denied", Slug = "denied" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync("/api/admin/causes/1", new CauseRequest { Name = "Denied", Slug = "denied" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync("/api/admin/ngos/1", Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task Profile_UsesTokenOwnerRejectsStaleWriteAndBlocksDisabledAccounts()
    {
        await using var app = await ApiScenario.Open();
        var first = await app.Register(); var second = await app.Register();
        app.Authorize(first);
        var profile = (await app.Client.GetFromJsonAsync<UserResponse>("/api/auth/me", Ct))!;
        Assert.Equal(first.User.Id, profile.Id);
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.PutAsJsonAsync("/api/auth/me",
            new { fullName = "Injected", rowVersion = profile.RowVersion, id = second.User.Id, role = "Admin" }, Ct)).StatusCode);
        var update = new ProfileRequest { FullName = "Tên đã sửa", Phone = "+84 1234567", RowVersion = profile.RowVersion };
        using var saved = await app.Client.PutAsJsonAsync("/api/auth/me", update, Ct);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.NotEqual(profile.RowVersion, (await saved.Content.ReadFromJsonAsync<UserResponse>(Ct))!.RowVersion);
        Assert.Equal(HttpStatusCode.Conflict, (await app.Client.PutAsJsonAsync("/api/auth/me", update, Ct)).StatusCode);
        await using var db = app.Context();
        Assert.Equal("Tên đã sửa", (await db.Users.SingleAsync(x => x.Id == first.User.Id, Ct)).FullName);
        Assert.Equal(second.User.FullName, (await db.Users.SingleAsync(x => x.Id == second.User.Id, Ct)).FullName);
        var user = await db.Users.SingleAsync(x => x.Id == first.User.Id, Ct);
        user.IsActive = false; await db.SaveChangesAsync(Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.Client.GetAsync("/api/auth/me", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.Client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Email = first.User.Email, Password = ApiScenario.Password }, Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task AdminBootstrap_IsExplicitDevelopmentOnlyAndNeverPromotesExistingUser()
    {
        await using var app = await ApiScenario.Open();
        var user = await app.Register();
        using var scope = app.Factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<AccountService>();
        var environment = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["BootstrapAdmin:Email"] = user.User.Email, ["BootstrapAdmin:Password"] = ApiScenario.Password }).Build();
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.BootstrapAdmin(config, environment, Ct));
        environment.EnvironmentName = "Production";
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.BootstrapAdmin(config, environment, Ct));
        environment.EnvironmentName = "Development";
        var adminEmail = $"admin-{Guid.NewGuid():N}@example.invalid";
        config["BootstrapAdmin:Email"] = adminEmail;
        await service.BootstrapAdmin(config, environment, Ct);
        await service.BootstrapAdmin(config, environment, Ct);
        await using var db = app.Context();
        Assert.Equal(1, await db.Users.CountAsync(x => x.Email == adminEmail && x.Role == UserRole.Admin, Ct));
        Assert.Equal(UserRole.User, (await db.Users.SingleAsync(x => x.Id == user.User.Id, Ct)).Role);
        using var login = await app.Client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = adminEmail, Password = ApiScenario.Password }, Ct);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        app.Authorize((await login.Content.ReadFromJsonAsync<AuthResponse>(Ct))!);
        using var list = await app.Client.GetAsync("/api/admin/users?pageSize=1", Ct);
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var raw = await list.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("passwordHash", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("normalizedEmail", raw, StringComparison.OrdinalIgnoreCase);
        Assert.Single((await list.Content.ReadFromJsonAsync<PagedResponse<UserResponse>>(Ct))!.Items);
        var admin = await db.Users.SingleAsync(x => x.Email == adminEmail, Ct);
        admin.Role = UserRole.User; await db.SaveChangesAsync(Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.Client.GetAsync("/api/admin/users", Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task NgoCrud_PreservesProgrammeOwnershipAndHidesInactiveOrDraftContent()
    {
        await using var app = await ApiScenario.Open(); await app.AsAdmin();
        var prefix = $"audit-{Guid.NewGuid():N}";
        var firstInput = new NgoRequest { Name = prefix + " A", Slug = prefix + "-a", Description = "Mô tả thuần văn bản" };
        var first = await app.Post<NgoResponse>("/api/admin/ngos", firstInput);
        var second = await app.Post<NgoResponse>("/api/admin/ngos", new NgoRequest { Name = prefix + " B", Slug = prefix + "-b" });
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(HttpStatusCode.Conflict, (await app.Client.PostAsJsonAsync("/api/admin/ngos", firstInput, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.PostAsJsonAsync("/api/admin/ngos",
            new NgoRequest { Name = "Bad URL", Slug = "bad-url", WebsiteUrl = "javascript:alert(1)" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.GetAsync("/api/ngos?page=0&pageSize=100", Ct)).StatusCode);
        var page = (await app.Client.GetFromJsonAsync<PagedResponse<NgoResponse>>($"/api/ngos?search={prefix}&pageSize=1", Ct))!;
        Assert.Equal(2, page.TotalCount); Assert.Single(page.Items); Assert.Equal(first.Id, page.Items[0].Id);
        await using var db = app.Context();
        var causeId = await db.Causes.Where(x => x.IsActive).Select(x => x.Id).FirstAsync(Ct);
        var now = DateTime.UtcNow;
        foreach (var entry in new[] { (first.Id, ProgrammeStatus.Upcoming), (first.Id, ProgrammeStatus.Draft), (second.Id, ProgrammeStatus.Ongoing) })
            db.Programmes.Add(new Programme { NgoId = entry.Id, CauseId = causeId, Title = "Programme test",
                Slug = Guid.NewGuid().ToString("N"), Description = "Description", StartsAtUtc = now.AddDays(1),
                EndsAtUtc = now.AddDays(2), Status = entry.Item2 });
        await db.SaveChangesAsync(Ct);
        var programmes = (await app.Client.GetFromJsonAsync<PagedResponse<NgoProgrammeResponse>>($"/api/ngos/{first.Slug}/programmes", Ct))!;
        Assert.Single(programmes.Items); Assert.Equal("Upcoming", programmes.Items[0].Status);
        using var changed = await app.Client.PutAsJsonAsync($"/api/admin/ngos/{first.Id}",
            new NgoRequest { Name = "Tên tổ chức đã đổi", Slug = first.Slug }, Ct);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await app.Client.DeleteAsync($"/api/admin/ngos/{first.Id}", Ct)).StatusCode);
        app.Client.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/ngos/{first.Slug}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/ngos/{first.Slug}/programmes", Ct)).StatusCode);
        Assert.Equal(2, await db.Programmes.CountAsync(x => x.NgoId == first.Id, Ct));
        await app.AsAdmin();
        Assert.False((await app.Client.GetFromJsonAsync<NgoResponse>($"/api/admin/ngos/{first.Id}", Ct))!.IsActive);
        Assert.Equal(HttpStatusCode.OK, (await app.Client.PutAsJsonAsync($"/api/admin/ngos/{first.Id}", firstInput, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await app.Client.GetAsync($"/api/ngos/{first.Slug}", Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task CauseCrud_ValidatesSlugOrderPaginationAndSoftDelete()
    {
        await using var app = await ApiScenario.Open(); await app.AsAdmin();
        var slug = $"cause-{Guid.NewGuid():N}";
        var input = new CauseRequest { Name = "Lĩnh vực mới", Slug = slug, DisplayOrder = 99 };
        var cause = await app.Post<CauseResponse>("/api/admin/causes", input);
        Assert.Equal(HttpStatusCode.Conflict, (await app.Client.PostAsJsonAsync("/api/admin/causes", input, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.PostAsJsonAsync("/api/admin/causes",
            new CauseRequest { Name = "Bad", Slug = "Bad Slug", DisplayOrder = -1 }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await app.Client.PutAsJsonAsync($"/api/admin/causes/{cause.Id}",
            new CauseRequest { Name = "Đã cập nhật", Slug = slug, DisplayOrder = 1 }, Ct)).StatusCode);
        Assert.Equal("Đã cập nhật", (await app.Client.GetFromJsonAsync<CauseResponse>($"/api/causes/{slug}", Ct))!.Name);
        Assert.Equal(HttpStatusCode.NoContent, (await app.Client.DeleteAsync($"/api/admin/causes/{cause.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/causes/{slug}", Ct)).StatusCode);
        var publicRows = (await app.Client.GetFromJsonAsync<PagedResponse<CauseResponse>>("/api/causes?pageSize=50", Ct))!;
        Assert.DoesNotContain(publicRows.Items, x => x.Id == cause.Id);
        Assert.False((await app.Client.GetFromJsonAsync<CauseResponse>($"/api/admin/causes/{cause.Id}", Ct))!.IsActive);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.DeleteAsync("/api/admin/causes/2147483647", Ct)).StatusCode);
    }

    [SqlServerFact]
    public async Task Authentication_IsRateLimited_AndMissingKeyCannotCreateAccount()
    {
        await using var app = await ApiScenario.Open();
        for (var index = 0; index < 20; index++)
            Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.PostAsJsonAsync("/api/auth/login", new { }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await app.Client.PostAsJsonAsync("/api/auth/login", new { }, Ct)).StatusCode);
        // Another factory has its own limiter, but shares only this scenario's rollback transaction.
        await using var unconfigured = app.Factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:SigningKey"] = "" })));
        using var client = unconfigured.CreateClient();
        var email = $"nokey-{Guid.NewGuid():N}@example.invalid";
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest { FullName = "No key", Email = email, Password = ApiScenario.Password }, Ct)).StatusCode);
        await using var db = app.Context();
        Assert.False(await db.Users.AnyAsync(x => x.Email == email, Ct));
    }
}

internal sealed class ApiScenario : IAsyncDisposable
{
    internal const string Password = "Only-for-test-accounts-2026!";
    private readonly SqlConnection connection;
    private readonly SqlTransaction transaction;
    public WebApplicationFactory<Program> Factory { get; }
    public HttpClient Client { get; }
    private AuthResponse? admin;

    private ApiScenario(SqlConnection connection, SqlTransaction transaction)
    {
        this.connection = connection; this.transaction = transaction;
        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Development")
            .ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
                { ["Jwt:SigningKey"] = AuthenticationBoundaryTests.TestKey }))
            .ConfigureServices(services => { services.RemoveAll<GiveAidDbContext>(); services.AddScoped(_ => Context()); }));
        Client = Factory.CreateClient();
    }

    public static async Task<ApiScenario> Open()
    {
        var connectionString = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("GIVEAID_SQLSERVER_TEST_CONNECTION"));
        if (!connectionString.InitialCatalog.StartsWith("GiveAidDB_Tests_", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Chỉ kiểm thử trên DB GiveAidDB_Tests_* đã có migration; không tạo lại DB.");
        var connection = new SqlConnection(connectionString.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        var transaction = (SqlTransaction)await connection.BeginTransactionAsync(TestContext.Current.CancellationToken);
        return new ApiScenario(connection, transaction);
    }

    public GiveAidDbContext Context()
    {
        var db = new GiveAidDbContext(new DbContextOptionsBuilder<GiveAidDbContext>().UseSqlServer(connection).Options);
        db.Database.UseTransaction(transaction); return db;
    }

    public async Task<AuthResponse> Register() => await Post<AuthResponse>("/api/auth/register", new RegisterRequest
        { FullName = "Thành viên kiểm thử", Email = $"{Guid.NewGuid():N}@example.invalid", Password = Password });
    public void Authorize(AuthResponse auth) => Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
    public async Task AsAdmin()
    {
        if (admin is null)
        {
            var user = new User { FullName = "Admin kiểm thử", Email = $"{Guid.NewGuid():N}@example.invalid", Role = UserRole.Admin };
            user.NormalizedEmail = user.Email.ToUpperInvariant();
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, Password);
            await using var db = Context(); db.Users.Add(user); await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            admin = Factory.Services.GetRequiredService<TokenService>().Issue(user);
        }
        Authorize(admin);
    }
    public async Task<T> Post<T>(string path, object payload)
    {
        using var response = await Client.PostAsJsonAsync(path, payload, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>(TestContext.Current.CancellationToken))!;
    }
    public async ValueTask DisposeAsync()
    {
        Client.Dispose(); await Factory.DisposeAsync();
        await transaction.RollbackAsync(); await transaction.DisposeAsync(); await connection.DisposeAsync();
    }
}
