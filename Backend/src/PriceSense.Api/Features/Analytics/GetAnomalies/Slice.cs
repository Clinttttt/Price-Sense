using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain.Analytics;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Analytics.GetAnomalies;

public sealed record Query(
    int? Months,
    int? MunicipalityId,
    int? CommodityId,
    AnomalySeverity? MinimumSeverity) : IQuery<Response>;

public sealed record DetectedAnomaly(
    int CommodityId,
    string CommodityName,
    string? LocalName,
    string Unit,
    int MunicipalityId,
    string MunicipalityName,
    DateOnly Period,
    decimal PreviousPrice,
    decimal Price,
    double ChangePercent,
    double ModifiedZScore,
    string Severity,
    bool IsIqrOutlier);

public sealed record Response(
    DateOnly? WindowStart,
    DateOnly? LatestPeriod,
    int SeriesScanned,
    int SeriesEligible,
    int TotalDetected,
    int SevereCount,
    int IncreaseCount,
    int DecreaseCount,
    int RequiredObservations,
    double ModifiedZThreshold,
    double MaterialityFloorPercent,
    IReadOnlyList<DetectedAnomaly> Anomalies);

/// <summary>
/// Abnormal month-over-month movements across every commodity and municipality.
/// </summary>
/// <remarks>
/// <para>
/// A dedicated slice rather than a filtered view of the dashboard overview. The anomalies page needs a
/// configurable window, a severity floor, and per-municipality scoping, and none of those belong in a
/// dashboard payload — reusing it meant shipping every series' anomalies to the browser and
/// discarding most of them there, which stops being defensible the moment the history grows.
/// </para>
/// <para>
/// <see cref="Response.SeriesEligible"/> is reported alongside <see cref="Response.SeriesScanned"/>
/// because the two differ: a series shorter than the detection gate is scanned and skipped, and a user
/// looking at an empty result deserves to know whether that means "nothing abnormal" or "not enough
/// history to tell".
/// </para>
/// </remarks>
internal sealed class Handler(AppDbContext dbContext) : IQueryHandler<Query, Response>
{
    private const int DefaultMonths = 12;
    private const int MaxResults = 300;

    public async Task<Result<Response>> Handle(Query query, CancellationToken cancellationToken)
    {
        // Anomaly detection needs each series' full history to establish what normal looks like, so
        // the window filters the results rather than the input.
        var rows = await dbContext.PriceObservations
            .AsNoTracking()
            .Where(observation => query.MunicipalityId == null
                                  || observation.MunicipalityId == query.MunicipalityId)
            .Where(observation => query.CommodityId == null
                                  || observation.CommodityId == query.CommodityId)
            .Select(observation => new
            {
                observation.CommodityId,
                CommodityName = observation.Commodity!.Name,
                observation.Commodity.LocalName,
                observation.Commodity.DefaultUnit,
                observation.MunicipalityId,
                MunicipalityName = observation.Municipality!.Name,
                observation.Period,
                observation.Price
            })
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
        {
            return Result<Response>.Success(new Response(
                WindowStart: null,
                LatestPeriod: null,
                SeriesScanned: 0,
                SeriesEligible: 0,
                TotalDetected: 0,
                SevereCount: 0,
                IncreaseCount: 0,
                DecreaseCount: 0,
                RequiredObservations: AnalyticsGates.Anomalies,
                ModifiedZThreshold: AnomalyDetector.ModifiedZThreshold,
                MaterialityFloorPercent: AnomalyDetector.MaterialityFloorPercent,
                Anomalies: []));
        }

        DateOnly latest = rows.Max(row => row.Period);
        DateOnly windowStart = latest.AddMonths(-Math.Max(1, query.Months ?? DefaultMonths) + 1);

        var detected = new List<DetectedAnomaly>();
        var scanned = 0;
        var eligible = 0;

        foreach (var series in rows.GroupBy(row => new { row.CommodityId, row.MunicipalityId }))
        {
            var ordered = series.OrderBy(row => row.Period).ToArray();
            scanned++;

            AnomalyResult result = AnomalyDetector.Analyze(
                [.. ordered.Select(row => new PricePoint(row.Period, row.Price))]);

            if (!result.HasResult)
            {
                continue;
            }

            eligible++;

            foreach (PriceAnomaly anomaly in result.Anomalies.Where(anomaly => anomaly.Period >= windowStart))
            {
                if (query.MinimumSeverity is { } minimum && anomaly.Severity < minimum)
                {
                    continue;
                }

                detected.Add(new DetectedAnomaly(
                    CommodityId: series.Key.CommodityId,
                    CommodityName: ordered[0].CommodityName,
                    LocalName: ordered[0].LocalName,
                    Unit: ordered[0].DefaultUnit,
                    MunicipalityId: series.Key.MunicipalityId,
                    MunicipalityName: ordered[0].MunicipalityName,
                    Period: anomaly.Period,
                    PreviousPrice: anomaly.PreviousPrice,
                    Price: anomaly.Price,
                    ChangePercent: anomaly.ChangePercent,
                    ModifiedZScore: anomaly.ModifiedZScore,
                    Severity: anomaly.Severity.ToString(),
                    IsIqrOutlier: anomaly.IsIqrOutlier));
            }
        }

        // Most recent first, then by size of movement, so the newest and largest lead.
        List<DetectedAnomaly> ordered2 =
        [
            .. detected
                .OrderByDescending(anomaly => anomaly.Period)
                .ThenByDescending(anomaly => Math.Abs(anomaly.ChangePercent))
        ];

        return Result<Response>.Success(new Response(
            WindowStart: windowStart,
            LatestPeriod: latest,
            SeriesScanned: scanned,
            SeriesEligible: eligible,
            TotalDetected: ordered2.Count,
            SevereCount: ordered2.Count(anomaly => anomaly.Severity == nameof(AnomalySeverity.Severe)),
            IncreaseCount: ordered2.Count(anomaly => anomaly.ChangePercent > 0),
            DecreaseCount: ordered2.Count(anomaly => anomaly.ChangePercent < 0),
            RequiredObservations: AnalyticsGates.Anomalies,
            ModifiedZThreshold: AnomalyDetector.ModifiedZThreshold,
            MaterialityFloorPercent: AnomalyDetector.MaterialityFloorPercent,
            // Capped, but the counts above are the full totals, so a truncated list is never mistaken
            // for the whole picture.
            Anomalies: [.. ordered2.Take(MaxResults)]));
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/api/analytics/anomalies", async (
                int? months,
                int? municipalityId,
                int? commodityId,
                string? minimumSeverity,
                IQueryHandler<Query, Response> handler,
                CancellationToken cancellationToken) =>
            {
                AnomalySeverity? severity =
                    Enum.TryParse(minimumSeverity, ignoreCase: true, out AnomalySeverity parsed)
                        ? parsed
                        : null;

                Result<Response> result = await handler.Handle(
                    new Query(months, municipalityId, commodityId, severity),
                    cancellationToken);

                return result.ToHttpResult();
            })
            .WithName("GetAnomalies")
            .WithTags("Analytics")
            .AllowAnonymous()
            .Produces<Response>();
}
