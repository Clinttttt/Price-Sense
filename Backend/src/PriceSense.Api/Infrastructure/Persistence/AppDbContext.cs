using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Domain;

namespace PriceSense.Api.Infrastructure.Persistence;

/// <summary>
/// The composition root for the data model, in the same way <c>Program.cs</c> is for endpoints. It
/// is the one place that legitimately names every entity; mapping lives in the configuration classes.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Municipality> Municipalities => Set<Municipality>();

    public DbSet<Commodity> Commodities => Set<Commodity>();

    public DbSet<PriceObservation> PriceObservations => Set<PriceObservation>();

    public DbSet<BenchmarkObservation> BenchmarkObservations => Set<BenchmarkObservation>();

    public DbSet<DatasetImport> DatasetImports => Set<DatasetImport>();

    public DbSet<ImportRowError> ImportRowErrors => Set<ImportRowError>();

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
