using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain.Analytics;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Dashboard.GetOverview;

public sealed record Query(int RecentAnomalyMonths) : IQuery<Response>;

public sealed record CoverageSummary(
    int TotalObservations,
    int CommoditiesTracked,
    int MunicipalitiesCovered,
    DateOnly? EarliestPeriod,
    DateOnly? LatestPeriod,
    double YearsOfHistory,
    int ImportCount,
    DateTime? LastImportedAt);

public sealed record CommodityMovement(
    int CommodityId,
    string CommodityName,
    string Unit,
    double ChangePercent,
    int MunicipalitiesMeasured);

public sealed record VolatileCommodity(
    int CommodityId,
    string CommodityName,
    double VolatilityPercent,
    string VolatilityClass);

public sealed record PressuredCommodity(
    int CommodityId,
    string CommodityName,
    int MunicipalityId,
    string MunicipalityName,
    double Score,
    string Classification);

public sealed record RecentAnomaly(
    int CommodityId,
    string CommodityName,
    int MunicipalityId,
    string MunicipalityName,
    DateOnly Period,
    decimal PreviousPrice,
    decimal Price,
    double ChangePercent,
    string Severity);

public sealed record Response(
    CoverageSummary Coverage,
    DateOnly? LatestPeriod,
    double? AverageYearOverYearPercent,
    int SeriesMeasured,
    IReadOnlyList<CommodityMovement> MostIncreased,
    IReadOnlyList<CommodityMovement> MostDecreased,
    IReadOnlyList<VolatileCommodity> MostVolatile,
    IReadOnlyList<PressuredCommodity> UnderStrongPressure,
    IReadOnlyList<RecentAnomaly> RecentAnomalies);

/// <summary>
/// The monitoring view of concept section 7: what changed across all five municipalities without a
/// user having to inspect every commodity.
/// </summary>
/// <remarks>
/// Every series is loaded once and the statistics are computed in memory. At the project's scale —
/// roughly 30 commodities across 5 municipalities — that is a single indexed scan of a few thousand
/// rows, which is cheaper and far simpler than a query per series. If the dataset grows by orders of
/// magnitude, this is the one handler that would need a pre-aggregated table.
/// </remarks>
internal sealed class Handler(AppDbContext dbContext) : IQueryHandler<Query, Response>
{
    private const int TopCount = 5;

    public async Task<Result<Response>> Handle(Query query, CancellationToken cancellationToken)
    {
        var rows = await dbContext.PriceObservations
            .AsNoTracking()
            .Select(observation => new
            {
                observation.CommodityId,
                CommodityName = observation.Commodity!.Name,
                observation.Commodity.DefaultUnit,
                observation.MunicipalityId,
                MunicipalityName = observation.Municipality!.Name,
                observation.Period,
                observation.Price
            })
            .ToListAsync(cancellationToken);

        int importCount = await dbContext.DatasetImports.CountAsync(cancellationToken);

        DateTime? lastImportedAt = await dbContext.DatasetImports
            .MaxAsync(import => (DateTime?)import.ImportedAt, cancellationToken);

        int municipalityCount = await dbContext.Municipalities.CountAsync(cancellationToken);

        if (rows.Count == 0)
        {
            return Result<Response>.Success(new Response(
                Coverage: new CoverageSummary(0, 0, municipalityCount, null, null, 0d, importCount, lastImportedAt),
                LatestPeriod: null,
                AverageYearOverYearPercent: null,
                SeriesMeasured: 0,
                MostIncreased: [],
                MostDecreased: [],
                MostVolatile: [],
                UnderStrongPressure: [],
                RecentAnomalies: []));
        }

        DateOnly earliest = rows.Min(row => row.Period);
        DateOnly latest = rows.Max(row => row.Period);
        DateOnly anomalyCutoff = latest.AddMonths(-Math.Max(1, query.RecentAnomalyMonths));

        var yearOverYearByCommodity = new Dictionary<int, List<double>>();
        var volatilityByCommodity = new Dictionary<int, List<double>>();
        var names = new Dictionary<int, (string Name, string Unit)>();
        var pressured = new List<PressuredCommodity>();
        var anomalies = new List<RecentAnomaly>();
        int seriesMeasured = 0;

        foreach (var series in rows.GroupBy(row => new { row.CommodityId, row.MunicipalityId }))
        {
            var ordered = series.OrderBy(row => row.Period).ToArray();
            IReadOnlyList<PricePoint> points =
                [.. ordered.Select(row => new PricePoint(row.Period, row.Price))];

            names[series.Key.CommodityId] = (ordered[0].CommodityName, ordered[0].DefaultUnit);
            seriesMeasured++;

            TrendStatistics? trend = TrendAnalyzer.Analyze(points);
            VolatilityResult volatility = VolatilityAnalyzer.Analyze(points);

            if (trend?.YearOverYearPercent is { } yoy)
            {
                Add(yearOverYearByCommodity, series.Key.CommodityId, yoy);
            }

            if (volatility is { HasResult: true, MonthlyReturnStdDevPercent: { } stdDev })
            {
                Add(volatilityByCommodity, series.Key.CommodityId, stdDev);
            }

            PricePressureResult pressure = PricePressureAnalyzer.Analyze(points, trend, volatility);

            if (pressure is { HasResult: true, Classification: PressureClassification.StrongUpward, Score: { } score })
            {
                pressured.Add(new PressuredCommodity(
                    series.Key.CommodityId,
                    ordered[0].CommodityName,
                    series.Key.MunicipalityId,
                    ordered[0].MunicipalityName,
                    score,
                    "Strong Upward Pressure"));
            }

            foreach (PriceAnomaly anomaly in AnomalyDetector.Analyze(points).Anomalies
                         .Where(anomaly => anomaly.Period >= anomalyCutoff))
            {
                anomalies.Add(new RecentAnomaly(
                    series.Key.CommodityId,
                    ordered[0].CommodityName,
                    series.Key.MunicipalityId,
                    ordered[0].MunicipalityName,
                    anomaly.Period,
                    anomaly.PreviousPrice,
                    anomaly.Price,
                    anomaly.ChangePercent,
                    anomaly.Severity.ToString()));
            }
        }

        // Averaged across municipalities so a commodity is ranked by its overall movement rather
        // than by whichever municipality happens to be most extreme.
        var movements = yearOverYearByCommodity
            .Select(pair => new CommodityMovement(
                CommodityId: pair.Key,
                CommodityName: names[pair.Key].Name,
                Unit: names[pair.Key].Unit,
                ChangePercent: Statistics.Round(Statistics.Mean(pair.Value)) ?? 0d,
                MunicipalitiesMeasured: pair.Value.Count))
            .ToArray();

        return Result<Response>.Success(new Response(
            Coverage: new CoverageSummary(
                TotalObservations: rows.Count,
                CommoditiesTracked: names.Count,
                MunicipalitiesCovered: municipalityCount,
                EarliestPeriod: earliest,
                LatestPeriod: latest,
                YearsOfHistory: Math.Round(
                    (((latest.Year - earliest.Year) * 12) + latest.Month - earliest.Month + 1) / 12d,
                    1,
                    MidpointRounding.AwayFromZero),
                ImportCount: importCount,
                LastImportedAt: lastImportedAt),
            LatestPeriod: latest,
            AverageYearOverYearPercent: movements.Length == 0
                ? null
                : Statistics.Round(Statistics.Mean([.. movements.Select(item => item.ChangePercent)])),
            SeriesMeasured: seriesMeasured,
            MostIncreased: [.. movements.OrderByDescending(item => item.ChangePercent).Take(TopCount)],
            MostDecreased: [.. movements.OrderBy(item => item.ChangePercent).Take(TopCount)],
            MostVolatile: [.. volatilityByCommodity
                .Select(pair =>
                {
                    double mean = Statistics.Mean(pair.Value);

                    return new VolatileCommodity(
                        pair.Key,
                        names[pair.Key].Name,
                        Statistics.Round(mean) ?? 0d,
                        VolatilityAnalyzer.Classify(mean).ToString());
                })
                .OrderByDescending(item => item.VolatilityPercent)
                .Take(TopCount)],
            UnderStrongPressure: [.. pressured.OrderByDescending(item => item.Score).Take(TopCount)],
            RecentAnomalies: [.. anomalies
                .OrderByDescending(item => item.Period)
                .ThenByDescending(item => Math.Abs(item.ChangePercent))
                .Take(20)]));
    }

    private static void Add(Dictionary<int, List<double>> target, int key, double value)
    {
        if (!target.TryGetValue(key, out List<double>? values))
        {
            values = [];
            target[key] = values;
        }

        values.Add(value);
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/api/dashboard/overview", async (
                int? recentAnomalyMonths,
                IQueryHandler<Query, Response> handler,
                CancellationToken cancellationToken) =>
            {
                Result<Response> result = await handler.Handle(
                    new Query(recentAnomalyMonths ?? 3),
                    cancellationToken);

                return result.ToHttpResult();
            })
            .WithName("GetDashboardOverview")
            .WithTags("Dashboard")
            .AllowAnonymous()
            .Produces<Response>();
}
