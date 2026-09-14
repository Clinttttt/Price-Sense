using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Domain;
using PriceSense.Api.Infrastructure.Authentication;

namespace PriceSense.Api.Infrastructure.Persistence.Seed;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool Enabled { get; init; }

    public string AdminEmail { get; init; } = string.Empty;

    public string AdminPassword { get; init; } = string.Empty;

    /// <summary>First month of generated history.</summary>
    public DateOnly HistoryStart { get; init; } = new(2021, 1, 1);

    /// <summary>Last month of generated history.</summary>
    public DateOnly HistoryEnd { get; init; } = new(2026, 8, 1);
}

/// <summary>
/// Seeds an admin account, the controlled commodity list, and a synthetic price history.
/// </summary>
/// <remarks>
/// The generated history exists because real municipal records for CARCANMADCARLAN are not available
/// to this build. Two decisions keep that honest:
/// <list type="bullet">
/// <item>it is written through a real <see cref="DatasetImport"/> whose provider reads
/// <c>Synthetic — Demo</c>, so every chart traces back to a source that admits what it is; and</item>
/// <item>generation is seeded from a fixed constant, so the same database is produced on every
/// machine and the analytics remain reproducible.</item>
/// </list>
/// Replacing it with real data is a CSV upload through the same ingestion path, not a code change.
/// </remarks>
public sealed class DatabaseSeeder(
    AppDbContext dbContext,
    PasswordHasher passwordHasher,
    SeedOptions options,
    TimeProvider timeProvider,
    ILogger<DatabaseSeeder> logger)
{
    public const string SyntheticProvider = DatasetImport.SyntheticProvider;

    /// <summary>Fixed so the generated dataset is identical everywhere. Never randomise this.</summary>
    private const int RandomSeed = 20260913;

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        DateTime utcNow = timeProvider.GetUtcNow().UtcDateTime;

        await SeedAdminAsync(utcNow, cancellationToken);
        await SeedCommoditiesAsync(utcNow, cancellationToken);
        await SeedObservationsAsync(utcNow, cancellationToken);
    }

    private async Task SeedAdminAsync(DateTime utcNow, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.AdminEmail) || string.IsNullOrWhiteSpace(options.AdminPassword))
        {
            logger.LogWarning(
                "Seed:AdminEmail or Seed:AdminPassword is not configured, so no administrator was " +
                "created. Every write endpoint will reject requests until one exists.");

            return;
        }

        string email = User.NormalizeEmail(options.AdminEmail);

        if (await dbContext.Users.AnyAsync(user => user.Email == email, cancellationToken))
        {
            return;
        }

        dbContext.Users.Add(User.Create(
            email,
            passwordHasher.Hash(options.AdminPassword),
            "PriceSense Administrator",
            UserRole.Administrator,
            utcNow));

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded administrator account {Email}.", email);
    }

    private async Task SeedCommoditiesAsync(DateTime utcNow, CancellationToken cancellationToken)
    {
        Dictionary<string, Commodity> existing = await dbContext.Commodities
            .ToDictionaryAsync(commodity => commodity.Code, cancellationToken);

        var added = 0;
        var updated = 0;
        var order = 0;

        foreach (CommoditySeed seed in CommodityCatalog.All)
        {
            order++;

            // Resolved from the verified PSA map rather than duplicated in the catalogue, so the two
            // cannot drift apart. A commodity with no PSA series simply gets nulls.
            PsaSeriesRef? psa = PsaSeriesMap.For(seed.Code);

            if (existing.TryGetValue(seed.Code, out Commodity? current))
            {
                // Descriptive metadata is refreshed on every start so a corrected official name or a
                // newly sourced local name reaches an existing database without a fresh seed. Prices
                // and observations are never touched here.
                current.Describe(seed.LocalName, seed.Tier, seed.Note, order, psa?.TableId, psa?.Label);
                updated++;
                continue;
            }

            dbContext.Commodities.Add(Commodity.Create(
                seed.Code,
                seed.Name,
                seed.Category,
                seed.Unit,
                utcNow,
                seed.LocalName,
                seed.Tier,
                seed.Note,
                order,
                psa?.TableId,
                psa?.Label));

            added++;
        }

        if (added > 0 || updated > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "Commodity catalogue: {Added} added, {Updated} refreshed.", added, updated);
        }
    }

    private async Task SeedObservationsAsync(DateTime utcNow, CancellationToken cancellationToken)
    {
        if (await dbContext.PriceObservations.AnyAsync(cancellationToken))
        {
            return;
        }

        Dictionary<string, int> commodityIds = await dbContext.Commodities
            .ToDictionaryAsync(commodity => commodity.Code, commodity => commodity.Id, cancellationToken);

        int[] municipalityIds = [.. CommodityCatalog.MunicipalityPriceFactor.Keys.Order()];

        var import = DatasetImport.Create(
            fileName: "carcanmadcarlan-synthetic-history.csv",
            sourceProvider: SyntheticProvider,
            datasetVersion: $"generated-{RandomSeed}",
            mode: ImportMode.SkipDuplicates,
            checksumSha256: Convert.ToHexStringLower(
                SHA256.HashData(Encoding.UTF8.GetBytes($"{RandomSeed}:{options.HistoryStart}:{options.HistoryEnd}"))),
            importedBy: "system:seeder",
            utcNow: utcNow);

        dbContext.DatasetImports.Add(import);

        var observations = new List<PriceObservation>();

        foreach (CommoditySeed seed in CommodityCatalog.All)
        {
            if (!commodityIds.TryGetValue(seed.Code, out int commodityId))
            {
                continue;
            }

            foreach (int municipalityId in municipalityIds)
            {
                observations.AddRange(GenerateSeries(seed, commodityId, municipalityId, import.Id, utcNow));
            }
        }

        dbContext.PriceObservations.AddRange(observations);

        DateOnly[] periods = [.. observations.Select(observation => observation.Period)];

        import.Complete(
            totalRows: observations.Count,
            acceptedRows: observations.Count,
            rejectedRows: 0,
            duplicateRows: 0,
            revisedRows: 0,
            coverageStart: periods.Min(),
            coverageEnd: periods.Max());

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Seeded {Count} synthetic observations covering {From:yyyy-MM} to {To:yyyy-MM} under import {ImportId}.",
            observations.Count,
            periods.Min(),
            periods.Max(),
            import.Id);
    }

    private IEnumerable<PriceObservation> GenerateSeries(
        CommoditySeed seed,
        int commodityId,
        int municipalityId,
        Guid importId,
        DateTime utcNow)
    {
        // Seeded per series from stable identifiers, so a series always regenerates identically and
        // does not depend on the order commodities happen to be processed in.
        var random = new Random(HashCode.Combine(RandomSeed, commodityId, municipalityId));

        double municipalityFactor = CommodityCatalog.MunicipalityPriceFactor[municipalityId];
        double monthlyDrift = Math.Pow(1d + (seed.AnnualDriftPercent / 100d), 1d / 12d);

        int monthCount = ((options.HistoryEnd.Year - options.HistoryStart.Year) * 12)
                         + options.HistoryEnd.Month - options.HistoryStart.Month + 1;

        // A slow-moving random walk on top of the deterministic trend. Without it every series is a
        // clean curve and the volatility and anomaly analytics have nothing real to distinguish.
        double wander = 1d;

        for (int index = 0; index < monthCount; index++)
        {
            DateOnly period = options.HistoryStart.AddMonths(index);

            double trend = Math.Pow(monthlyDrift, index);

            // Cosine peaking at the commodity's stated peak month.
            double seasonal = 1d + (seed.SeasonalAmplitudePercent / 100d
                                    * Math.Cos(2d * Math.PI * (period.Month - seed.PeakMonth) / 12d));

            wander *= 1d + ((random.NextDouble() - 0.5d) * seed.VolatilityPercent / 100d);
            wander = Math.Clamp(wander, 0.80d, 1.25d);

            double noise = 1d + ((random.NextDouble() - 0.5d) * seed.VolatilityPercent / 100d);

            // Rare supply shocks, so the anomaly detector has genuine outliers to find rather than
            // only the smooth noise it is designed to ignore.
            double shock = random.NextDouble() < 0.015d
                ? 1d + ((random.NextDouble() * 0.5d) - 0.15d)
                : 1d;

            decimal price = (decimal)((double)seed.BasePrice
                                      * municipalityFactor
                                      * trend
                                      * seasonal
                                      * wander
                                      * noise
                                      * shock);

            price = Math.Round(Math.Max(price, 0.25m), 2, MidpointRounding.AwayFromZero);

            yield return PriceObservation.Create(
                commodityId,
                municipalityId,
                period,
                price,
                seed.Unit,
                importId,
                utcNow);
        }
    }
}
