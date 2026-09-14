using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain.Analytics;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Domain.Errors;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Persistence;
using PriceSense.Api.Infrastructure.Persistence.Seed;

namespace PriceSense.Api.Features.Municipalities.GetProfile;

public sealed record Query(string Slug, DateOnly? From, DateOnly? To) : IQuery<Response>;

/// <summary>
/// Everything about one municipality's prices in a single response.
/// </summary>
/// <remarks>
/// One slice rather than six, because a profile is a coherent unit: the index, the category breakdown
/// and the cluster standing all derive from the same scan of the same rows, and splitting them would
/// mean scanning four times to render one page.
/// <para>
/// The cluster comparison needs every municipality's prices, so this handler deliberately loads the
/// whole filtered range rather than only the selected town. At this project's scale that is one indexed
/// scan of a few tens of thousands of rows.
/// </para>
/// </remarks>
internal sealed class Handler(AppDbContext dbContext) : IQueryHandler<Query, Response>
{
    private const int TopCount = 5;
    private const int MaxStandings = 200;
    private const int RecentAnomalyMonths = 12;

    public async Task<Result<Response>> Handle(Query query, CancellationToken cancellationToken)
    {
        Domain.Municipality? municipality = await dbContext.Municipalities
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Slug == query.Slug, cancellationToken);

        if (municipality is null)
        {
            return Result<Response>.Failure(MunicipalityErrors.CodeNotFound(query.Slug));
        }

        IQueryable<Domain.PriceObservation> filtered = dbContext.PriceObservations.AsNoTracking();

        if (query.From is not null)
        {
            filtered = filtered.Where(observation => observation.Period >= query.From);
        }

        if (query.To is not null)
        {
            filtered = filtered.Where(observation => observation.Period <= query.To);
        }

        var rows = await filtered
            .Select(observation => new
            {
                observation.CommodityId,
                CommodityName = observation.Commodity!.Name,
                observation.Commodity.LocalName,
                observation.Commodity.Category,
                observation.Commodity.DefaultUnit,
                HasBenchmark = observation.Commodity.PsaLabel != null,
                observation.MunicipalityId,
                observation.Period,
                observation.Price
            })
            .ToListAsync(cancellationToken);

        var local = rows.Where(row => row.MunicipalityId == municipality.Id).ToArray();
        var unavailable = new List<string>();

        MunicipalityFacts facts = ToFacts(municipality);

        if (local.Length == 0)
        {
            return Result<Response>.Success(Empty(facts, query, unavailable));
        }

        // ── Price level, this municipality, the cluster, and the province ───────────────────
        Dictionary<int, IReadOnlyList<PricePoint>> localSeries = ToSeries(local
            .Select(row => (row.CommodityId, row.Period, row.Price)));

        IReadOnlyList<IndexValue> priceLevel = PriceIndex.Build(localSeries);

        Dictionary<int, IReadOnlyList<PricePoint>> clusterSeries = ToSeries(rows
            .GroupBy(row => new { row.CommodityId, row.Period })
            // The cluster line is the mean across reporting municipalities, so one town's gap does not
            // create a step change in the comparison.
            .Select(group => (group.Key.CommodityId, group.Key.Period, group.Average(row => row.Price))));

        IReadOnlyList<IndexValue> clusterLevel = PriceIndex.Build(clusterSeries);

        IReadOnlyList<IndexValue> provincialLevel = await BuildProvincialLevelAsync(
            query, cancellationToken);

        if (priceLevel.Count == 0)
        {
            unavailable.Add(
                $"The overall price level needs at least {PriceIndex.MinimumCommodities} commodities " +
                "priced in a common base month; this range does not have them.");
        }

        if (provincialLevel.Count == 0)
        {
            unavailable.Add(
                "No published provincial figures cover this range, so the provincial comparison line " +
                "is not drawn. Run a PSA sync if benchmarks have never been retrieved.");
        }

        // ── Category breakdown ─────────────────────────────────────────────────────────────
        var categories = new List<CategoryMovement>();

        foreach (var group in local.GroupBy(row => row.Category))
        {
            IReadOnlyList<IndexValue> index = PriceIndex.Build(ToSeries(group
                .Select(row => (row.CommodityId, row.Period, row.Price))));

            if (index.Count == 0)
            {
                continue;
            }

            categories.Add(new CategoryMovement(
                Category: group.Key.ToString(),
                CommodityCount: group.Select(row => row.CommodityId).Distinct().Count(),
                LatestIndex: index[^1].Index,
                ChangePercent: PriceIndex.TotalChangePercent(index) ?? 0d,
                Points: [.. index.Select(value => new IndexPoint(value.Period, value.Index, value.CommodityCount))]));
        }

        if (categories.Count == 0)
        {
            unavailable.Add(
                "No commodity group has enough commodities in this range for a group-level index.");
        }

        // ── Cluster standing, per commodity, at the latest common month ─────────────────────
        DateOnly latestLocal = local.Max(row => row.Period);

        Dictionary<int, decimal> provincialAtLatest = await ProvincialPricesAsync(
            latestLocal, cancellationToken);

        var standings = new List<CommodityStanding>();

        foreach (var group in rows.Where(row => row.Period == latestLocal).GroupBy(row => row.CommodityId))
        {
            var reporting = group.ToArray();
            var mine = reporting.FirstOrDefault(row => row.MunicipalityId == municipality.Id);

            if (mine is null)
            {
                continue;
            }

            decimal clusterMean = reporting.Average(row => row.Price);

            // Rank 1 is the cheapest, which is the reading a market officer wants.
            int rank = reporting.Count(row => row.Price < mine.Price) + 1;

            provincialAtLatest.TryGetValue(mine.CommodityId, out decimal provincial);

            standings.Add(new CommodityStanding(
                CommodityId: mine.CommodityId,
                CommodityName: mine.CommodityName,
                LocalName: mine.LocalName,
                Category: mine.Category.ToString(),
                Unit: mine.DefaultUnit,
                Price: mine.Price,
                Rank: rank,
                OfMunicipalities: reporting.Length,
                DeviationFromClusterPercent: Statistics.Round(
                    SeriesMath.PercentChange(clusterMean, mine.Price)) ?? 0d,
                ProvincialPrice: provincial == 0m ? null : provincial,
                DeviationFromProvincePercent: provincial == 0m
                    ? null
                    : Statistics.Round(SeriesMath.PercentChange(provincial, mine.Price))));
        }

        var benchmarked = standings.Where(standing => standing.ProvincialPrice is not null).ToArray();

        var standing = new Standing(
            CommoditiesCompared: standings.Count,
            CheapestCount: standings.Count(item => item.Rank == 1),
            DearestCount: standings.Count(item => item.Rank == item.OfMunicipalities && item.OfMunicipalities > 1),
            AverageDeviationFromClusterPercent: standings.Count == 0
                ? 0d
                : Statistics.Round(Statistics.Mean(
                    [.. standings.Select(item => item.DeviationFromClusterPercent)])) ?? 0d,
            BenchmarkCompared: benchmarked.Length,
            AboveProvinceCount: benchmarked.Count(item => item.DeviationFromProvincePercent > 0),
            BelowProvinceCount: benchmarked.Count(item => item.DeviationFromProvincePercent < 0),
            AverageDeviationFromProvincePercent: benchmarked.Length == 0
                ? null
                : Statistics.Round(Statistics.Mean(
                    [.. benchmarked.Select(item => item.DeviationFromProvincePercent!.Value)])));

        // ── Per-commodity analytics for this municipality ──────────────────────────────────
        var movers = new List<Mover>();
        var volatile_ = new List<VolatileEntry>();
        var pressured = new List<PressureEntry>();
        var anomalies = new List<AnomalyEntry>();
        var volatilityBands = new Dictionary<VolatilityClass, int>();
        var pressureBands = new Dictionary<PressureClassification, int>();
        DateOnly anomalyCutoff = latestLocal.AddMonths(-RecentAnomalyMonths + 1);

        foreach (var group in local.GroupBy(row => row.CommodityId))
        {
            var ordered = group.OrderBy(row => row.Period).ToArray();

            if (ordered.Length < 2)
            {
                continue;
            }

            IReadOnlyList<PricePoint> points =
                [.. ordered.Select(row => new PricePoint(row.Period, row.Price))];

            movers.Add(new Mover(
                group.Key,
                ordered[0].CommodityName,
                ordered[0].DefaultUnit,
                ordered[0].Price,
                ordered[^1].Price,
                Statistics.Round(SeriesMath.PercentChange(ordered[0].Price, ordered[^1].Price)) ?? 0d));

            VolatilityResult volatility = VolatilityAnalyzer.Analyze(points);

            if (volatility is { HasResult: true, Class: { } band, MonthlyReturnStdDevPercent: { } stdDev })
            {
                volatilityBands[band] = volatilityBands.GetValueOrDefault(band) + 1;
                volatile_.Add(new VolatileEntry(group.Key, ordered[0].CommodityName, stdDev, band.ToString()));
            }

            PricePressureResult pressure = PricePressureAnalyzer.Analyze(points);

            if (pressure is { HasResult: true, Classification: { } classification, Score: { } score })
            {
                pressureBands[classification] = pressureBands.GetValueOrDefault(classification) + 1;

                if (classification == PressureClassification.StrongUpward)
                {
                    pressured.Add(new PressureEntry(
                        group.Key, ordered[0].CommodityName, score, "Strong Upward Pressure"));
                }
            }

            foreach (PriceAnomaly anomaly in AnomalyDetector.Analyze(points).Anomalies
                         .Where(anomaly => anomaly.Period >= anomalyCutoff))
            {
                anomalies.Add(new AnomalyEntry(
                    group.Key,
                    ordered[0].CommodityName,
                    anomaly.Period,
                    anomaly.PreviousPrice,
                    anomaly.Price,
                    anomaly.ChangePercent,
                    anomaly.Severity.ToString()));
            }
        }

        if (volatilityBands.Count == 0)
        {
            unavailable.Add(
                $"Volatility needs {AnalyticsGates.Volatility} monthly observations per commodity; " +
                "no commodity in this range has them.");
        }

        return Result<Response>.Success(new Response(
            Municipality: facts,
            Coverage: new Coverage(
                ObservationCount: local.Length,
                CommoditiesCovered: local.Select(row => row.CommodityId).Distinct().Count(),
                CommoditiesWithBenchmark: local.Where(row => row.HasBenchmark)
                    .Select(row => row.CommodityId).Distinct().Count(),
                FirstPeriod: local.Min(row => row.Period),
                LatestPeriod: latestLocal,
                MonthsCovered: local.Select(row => row.Period).Distinct().Count()),
            RangeFrom: query.From,
            RangeTo: query.To,
            IndexBasePeriod: PriceIndex.BasePeriodOf(priceLevel),
            ChangeLast12MonthsPercent: PriceIndex.YearOnYearChangePercent(priceLevel),
            ChangeSinceBasePercent: PriceIndex.TotalChangePercent(priceLevel),
            PriceLevel: ToPoints(priceLevel),
            ClusterPriceLevel: ToPoints(clusterLevel),
            ProvincialPriceLevel: ToPoints(provincialLevel),
            Categories: [.. categories.OrderByDescending(category => category.ChangePercent)],
            Standing: standing,
            Standings: [.. standings.OrderBy(item => item.Category).ThenBy(item => item.CommodityName).Take(MaxStandings)],
            VolatilityDistribution: Bands(volatilityBands),
            PressureDistribution: Bands(pressureBands),
            LargestIncreases: [.. movers.OrderByDescending(mover => mover.ChangePercent).Take(TopCount)],
            LargestDecreases: [.. movers.OrderBy(mover => mover.ChangePercent).Take(TopCount)],
            MostVolatile: [.. volatile_.OrderByDescending(entry => entry.VolatilityPercent).Take(TopCount)],
            UnderStrongPressure: [.. pressured.OrderByDescending(entry => entry.Score).Take(TopCount)],
            RecentAnomalies: [.. anomalies
                .OrderByDescending(entry => entry.Period)
                .ThenByDescending(entry => Math.Abs(entry.ChangePercent))
                .Take(20)],
            Unavailable: unavailable));
    }

    private async Task<IReadOnlyList<IndexValue>> BuildProvincialLevelAsync(
        Query query,
        CancellationToken cancellationToken)
    {
        IQueryable<Domain.BenchmarkObservation> benchmarks = dbContext.BenchmarkObservations
            .AsNoTracking()
            .Where(observation => observation.Geography == PsaSeriesMap.SurigaoDelSurName);

        if (query.From is not null)
        {
            benchmarks = benchmarks.Where(observation => observation.Period >= query.From);
        }

        if (query.To is not null)
        {
            benchmarks = benchmarks.Where(observation => observation.Period <= query.To);
        }

        var rows = await benchmarks
            .Select(observation => new { observation.CommodityId, observation.Period, observation.Price })
            .ToListAsync(cancellationToken);

        return PriceIndex.Build(ToSeries(rows.Select(row => (row.CommodityId, row.Period, row.Price))));
    }

    private async Task<Dictionary<int, decimal>> ProvincialPricesAsync(
        DateOnly period,
        CancellationToken cancellationToken) =>
        await dbContext.BenchmarkObservations
            .AsNoTracking()
            .Where(observation => observation.Geography == PsaSeriesMap.SurigaoDelSurName
                                  && observation.Period == period)
            .ToDictionaryAsync(
                observation => observation.CommodityId,
                observation => observation.Price,
                cancellationToken);

    private static Dictionary<int, IReadOnlyList<PricePoint>> ToSeries(
        IEnumerable<(int CommodityId, DateOnly Period, decimal Price)> rows) =>
        rows
            .GroupBy(row => row.CommodityId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<PricePoint>)
                    [.. group.OrderBy(row => row.Period).Select(row => new PricePoint(row.Period, row.Price))]);

    private static IReadOnlyList<IndexPoint> ToPoints(IReadOnlyList<IndexValue> index) =>
        [.. index.Select(value => new IndexPoint(value.Period, value.Index, value.CommodityCount))];

    private static IReadOnlyList<BandCount> Bands<TBand>(IReadOnlyDictionary<TBand, int> counts)
        where TBand : struct, Enum =>
        [.. Enum.GetValues<TBand>().Select(band => new BandCount(band.ToString(), counts.GetValueOrDefault(band)))];

    private static MunicipalityFacts ToFacts(Domain.Municipality municipality) => new(
        municipality.Id,
        municipality.Code,
        municipality.Name,
        municipality.Slug,
        municipality.PsgcCode,
        municipality.Population,
        municipality.Households,
        municipality.LandAreaSqKm,
        municipality.PopulationDensity,
        municipality.Barangays,
        municipality.IncomeClass,
        municipality.PovertyIncidencePercent,
        municipality.PovertyIncidenceLower90,
        municipality.PovertyIncidenceUpper90,
        municipality.CoastalWaters,
        municipality.EconomicProfile);

    private static Response Empty(MunicipalityFacts facts, Query query, List<string> unavailable)
    {
        unavailable.Add("No price observations are recorded for this municipality in the selected range.");

        return new Response(
            facts,
            new Coverage(0, 0, 0, null, null, 0),
            query.From,
            query.To,
            null,
            null,
            null,
            [], [], [], [],
            new Standing(0, 0, 0, 0d, 0, 0, 0, null),
            [], [], [], [], [], [], [], [],
            unavailable);
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/api/municipalities/{slug}/profile", async (
                string slug,
                DateOnly? from,
                DateOnly? to,
                IQueryHandler<Query, Response> handler,
                CancellationToken cancellationToken) =>
            {
                Result<Response> result = await handler.Handle(new Query(slug, from, to), cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("GetMunicipalityProfile")
            .WithTags("Municipalities")
            .AllowAnonymous()
            .Produces<Response>()
            .ProducesProblem(StatusCodes.Status404NotFound);
}
