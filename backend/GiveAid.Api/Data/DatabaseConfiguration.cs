using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GiveAid.Api.Data;

public static class DatabaseConfiguration
{
    public static IServiceCollection AddGiveAidDatabase(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDbContext<GiveAidDbContext>(options =>
            Configure(options, configuration, environment.IsDevelopment()));
        return services;
    }

    public static void Configure(
        DbContextOptionsBuilder options, IConfiguration configuration, bool isDevelopment)
    {
        var connectionString = configuration.GetConnectionString("GiveAid");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Chưa cấu hình ConnectionStrings:GiveAid qua user-secrets hoặc biến môi trường.");

        options.UseSqlServer(connectionString);

        // Migration/initialization only. Starting the API never migrates or seeds a database.
        if (isDevelopment && configuration.GetValue<bool>("Database:SeedReferenceData"))
        {
            options.UseSeeding((context, _) =>
                ReferenceDataSeeder.SeedAsync((GiveAidDbContext)context).GetAwaiter().GetResult());
            options.UseAsyncSeeding((context, _, cancellationToken) =>
                ReferenceDataSeeder.SeedAsync((GiveAidDbContext)context, cancellationToken));
        }
    }
}

public sealed class GiveAidDbContextFactory : IDesignTimeDbContextFactory<GiveAidDbContext>
{
    public GiveAidDbContext CreateDbContext(string[] args)
    {
        var currentDirectory = Directory.GetCurrentDirectory();
        var contentRoot = File.Exists(Path.Combine(currentDirectory, "appsettings.json"))
            ? currentDirectory
            : Path.Combine(currentDirectory, "backend", "GiveAid.Api");
        if (!File.Exists(Path.Combine(contentRoot, "appsettings.json")))
            contentRoot = AppContext.BaseDirectory;

        var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? Environments.Production;
        var configurationBuilder = new ConfigurationBuilder()
            .SetBasePath(contentRoot)
            .AddJsonFile("appsettings.json")
            .AddJsonFile($"appsettings.{environment}.json", optional: true);
        if (environment == Environments.Development)
            configurationBuilder.AddUserSecrets<GiveAidDbContextFactory>(optional: true);
        var configuration = configurationBuilder.AddEnvironmentVariables().AddCommandLine(args).Build();

        var options = new DbContextOptionsBuilder<GiveAidDbContext>();
        DatabaseConfiguration.Configure(options, configuration, environment == Environments.Development);
        return new GiveAidDbContext(options.Options);
    }
}
