using GiveAid.Api.Data;
using GiveAid.Api.Middleware;
using GiveAid.Api.Services;
using GiveAid.Api.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using System.Globalization;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-US");
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");

var bootstrapAdmin = args.Contains("--bootstrap-admin", StringComparer.Ordinal);
var builder = WebApplication.CreateBuilder(args.Where(arg => arg != "--bootstrap-admin").ToArray());

builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
    options.InvalidModelStateResponseFactory = ValidationResponses.InvalidInput);
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    ApiMessages.Localize(context.HttpContext, context.ProblemDetails));
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<HealthService>();
builder.Services.AddGiveAidDatabase(builder.Configuration, builder.Environment);
builder.Services.AddGiveAidAuthentication(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ProjectAdminAccess>();
builder.Services.AddScoped<EditorialService>();
builder.Services.AddScoped<ProgrammeService>();
builder.Services.AddScoped<ProgrammeCoverService>();
builder.Services.AddScoped<PublicDocumentService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<WebsiteContentService>();
builder.Services.AddScoped<DonationService>();
builder.Services.AddScoped<GuestDonationAccess>();
builder.Services.AddScoped<GuestDonationReceipt>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<RecipientService>();
builder.Services.AddScoped<PayPalService>();
builder.Services.AddHttpClient<IPayPalGateway, PayPalGateway>(client => client.Timeout = TimeSpan.FromSeconds(8));
builder.Services.AddSingleton<PrivateDocuments>();
builder.Services.AddScoped<CampaignAccountabilityService>();
builder.Services.AddScoped<VolunteerService>();
var protection = builder.Services.AddDataProtection().SetApplicationName("Give-AID");
if (!string.IsNullOrEmpty(builder.Configuration["Gmail:KeyDirectory"]))
    protection.PersistKeysToFileSystem(new DirectoryInfo(builder.Configuration["Gmail:KeyDirectory"]!));
builder.Services.AddHttpClient("Gmail", client => client.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddScoped<GmailDelivery>();
builder.Services.AddSingleton<InterviewMailer>();
builder.Services.AddScoped<IInterviewMailer, ConfiguredInterviewMailer>();
builder.Services.AddScoped<InterviewNotifications>();
builder.Services.AddHostedService<InterviewEmailWorker>();
builder.Services.AddSingleton<IMockPaymentGateway, MockPaymentGateway>();
builder.Services.AddScoped<RegistrationService>();
builder.Services.AddScoped<SupportQueryService>();
builder.Services.AddScoped<InvitationService>();
builder.Services.AddOptions<InvitationOptions>().BindConfiguration("Invitations").ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddScoped<GalleryService>();
builder.Services.AddSingleton<IInvitationMailer, SmtpInvitationMailer>();
builder.Services.AddHostedService<InvitationWorker>();

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
{
    // Production has no browser origins until the deployment explicitly configures them.
    if (allowedOrigins.Length > 0)
    {
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
    }
}));

var app = builder.Build();

app.Use(async (context, next) =>
{
    context.Response.Headers.ContentLanguage = "en-US";
    await next(context);
});

if (bootstrapAdmin)
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Admin bootstrap is available only in Development.");
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AccountService>()
        .BootstrapAdmin(app.Configuration, app.Environment, CancellationToken.None);
    Console.WriteLine("Admin bootstrap completed. Existing accounts and the database schema were preserved.");
    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    if (path.StartsWithSegments("/api/admin") && context.User.IsInRole("Admin") &&
        !new PathString[] { "/api/admin/programmes", "/api/admin/project-workspaces", "/api/admin/posts",
            "/api/admin/volunteers", "/api/admin/accountability", "/api/admin/article-images", "/api/admin/donations" }.Any(prefix => path.StartsWithSegments(prefix)) &&
        !(HttpMethods.IsGet(context.Request.Method) && new PathString[] { "/api/admin/partners", "/api/admin/ngos", "/api/admin/causes" }.Any(prefix => path.StartsWithSegments(prefix))))
        await context.RequestServices.GetRequiredService<ProjectAdminAccess>().RequireGlobal(context.RequestAborted);
    await next(context);
});
app.MapControllers();
app.MapGiveAidFrontend();

app.Run();

public partial class Program;
