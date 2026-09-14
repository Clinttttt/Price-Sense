using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Domain.Analytics;
using PriceSense.Api.Infrastructure.Persistence;
using PriceSense.Api.Infrastructure.Persistence.Seed;

namespace PriceSense.Api.Features.Analytics.Shared;

public sealed record BenchmarkPoint(DateOnly Period, decimal Price);

/// <summary>
/// The published provincial series a municipal series can be read against.
/// </summary>
/// <remarks>
/// Deliberately a comparison and never a substitute. The gap between a municipality and the province
/// is itself the finding — a market running consistently above the provincial figure is information —
/// so the benchmark is reported alongside the municipal series with no attempt to reconcile the two.
/// <para>
/// <see cref="DeviationPercent"/> is computed only where <em>both</em> figures exist for the same
/// month. Comparing a municipal price against a provincial figure from a different month would be a
/// meaningless number that looks authoritative.
/// </para>
/// </remarks>
public sealed record BenchmarkComparison(
    bool HasResult,
    string Source,
    string Geography,
    string? PsaLabel,
    int ObservationCount,
    DateOnly? LatestPeriod,
    decimal? LatestPrice,
    decimal? PriceAtLocalLatestPeriod,
    double? DeviationPercent,
    IReadOnlyList<BenchmarkPoint> Points,
    string? Unavailable)
{
    public static BenchmarkComparison None(string reason) =>
        new(
            HasResult: false,
            Source: PsaSeriesMap.ProviderName,
            Geography: PsaSeriesMap.SurigaoDelSurName,
            PsaLabel: null,
            ObservationCount: 0,
            LatestPeriod: null,
            LatestPrice: null,
            PriceAtLocalLatestPeriod: null,
            DeviationPercent: null,
            Points: [],
            Unavailable: reason);
}

internal static class BenchmarkLoader
{
    public static async Task<BenchmarkComparison> LoadAsync(
        AppDbContext dbContext,
        int commodityId,
        DateOnly localLatestPeriod,
        decimal localLatestPrice,
        DateOnly? from,
        DateOnly? to,
        CancellationToken cancellationToken)
    {
        var commodity = await dbContext.Commodities
            .AsNoTracking()
            .Where(candidate => candidate.Id == commodityId)
            .Select(candidate => new { candidate.PsaLabel, candidate.PsaTableId })
            .FirstOrDefaultAsync(cancellationToken);

        if (commodity?.PsaLabel is null)
        {
            return BenchmarkComparison.None(
                "The Philippine Statistics Authority does not publish a retail price series for this " +
                "commodity, so no provincial benchmark exists.");
        }

        IQueryable<Domain.BenchmarkObservation> query = dbContext.BenchmarkObservations
            .AsNoTracking()
            .Where(observation => observation.CommodityId == commodityId
                                  && observation.Geography == PsaSeriesMap.SurigaoDelSurName);

        if (from is not null)
        {
            query = query.Where(observation => observation.Period >= from);
        }

        if (to is not null)
        {
            query = query.Where(observation => observation.Period <= to);
        }

        List<BenchmarkPoint> points = await query
            .OrderBy(observation => observation.Period)
            .Select(observation => new BenchmarkPoint(observation.Period, observation.Price))
            .ToListAsync(cancellationToken);

        if (points.Count == 0)
        {
            return BenchmarkComparison.None(
                "This commodity is in the national monitoring list, but the Surigao del Sur figures " +
                "are not published, so there is no provincial benchmark to compare against. Run a " +
                "PSA sync if benchmarks have never been retrieved.")
                with { PsaLabel = commodity.PsaLabel };
        }

        BenchmarkPoint latest = points[^1];

        // Matched on the municipal series' latest month, so the deviation compares like with like.
        decimal? atLocalPeriod = points
            .Where(point => point.Period == localLatestPeriod)
            .Select(point => (decimal?)point.Price)
            .FirstOrDefault();

        return new BenchmarkComparison(
            HasResult: true,
            Source: PsaSeriesMap.ProviderName,
            Geography: PsaSeriesMap.SurigaoDelSurName,
            PsaLabel: commodity.PsaLabel,
            ObservationCount: points.Count,
            LatestPeriod: latest.Period,
            LatestPrice: latest.Price,
            PriceAtLocalLatestPeriod: atLocalPeriod,
            DeviationPercent: Statistics.Round(SeriesMath.PercentChange(atLocalPeriod, localLatestPrice)),
            Points: points,
            Unavailable: null);
    }
}
