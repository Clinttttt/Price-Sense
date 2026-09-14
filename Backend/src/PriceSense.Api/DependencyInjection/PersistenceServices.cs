using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Infrastructure.Persistence;
using PriceSense.Api.Infrastructure.Persistence.Seed;

namespace PriceSense.Api.DependencyInjection;

public static class PersistenceServices
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:Database is not configured. Supply it from configuration or a " +
                "secret store; there is no default, so a misconfigured deployment fails here rather " +
                "than starting against the wrong database.");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:Database is empty.");
        }

        services.AddDbContext<AppDbContext>(options => options
            .UseNpgsql(connectionString, npgsql => npgsql
                .MigrationsHistoryTable("__migrations_history"))
            .UseSnakeCaseNamingConvention());

        SeedOptions seedOptions = configuration.GetSection(SeedOptions.SectionName).Get<SeedOptions>()
            ?? new SeedOptions();

        services.AddSingleton(seedOptions);
        services.AddScoped<DatabaseSeeder>();

        return services;
    }

    /// <summary>
    /// Applies pending migrations and seeds, on startup, in development only.
    /// </summary>
    /// <remarks>
    /// Deliberately gated on the environment. Running migrations automatically against a shared or
    /// production database on process start is how two instances race each other into a broken
    /// schema; there, migrations belong in a deployment step.
    /// </remarks>
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        using IServiceScope scope = app.Services.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();

        var options = scope.ServiceProvider.GetRequiredService<SeedOptions>();

        if (!options.Enabled)
        {
            return;
        }

        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync(CancellationToken.None);
    }
}
