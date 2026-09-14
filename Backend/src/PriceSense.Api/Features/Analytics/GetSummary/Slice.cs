using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain.Analytics;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Extensions;
using PriceSense.Api.Features.Analytics.Shared;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Analytics.GetSummary;

public sealed record Query(
    int CommodityId,
    int MunicipalityId,
    DateOnly? From,
    DateOnly? To) : IQuery<Response>;

/// <summary>
/// The commodity intelligence card of concept section 6: every measure for one commodity in one
/// municipality, each carrying its own availability so the UI can gate panels individually rather
/// than hiding the whole card when one statistic lacks data.
/// </summary>
public sealed record Response(
    SeriesContext Series,
    TrendStatistics Trend,
    VolatilityResult Volatility,
    SeasonalityResult Seasonality,
    AnomalyResult Anomalies,
    PricePressureResult Pressure,
    ForecastResult Forecast,
    BenchmarkComparison Benchmark,
    IReadOnlyList<Insight> Insights,
    IReadOnlyList<PricePoint> Points);

internal sealed class Handler(AppDbContext dbContext) : IQueryHandler<Query, Response>
{
    public async Task<Result<Response>> Handle(Query query, CancellationToken cancellationToken)
    {
        Result<(SeriesContext Context, IReadOnlyList<PricePoint> Points)> series = await SeriesLoader.LoadAsync(
            dbContext,
            query.CommodityId,
            query.MunicipalityId,
            query.From,
            query.To,
            cancellationToken);

        if (series.IsFailure)
        {
            return Result<Response>.Failure(series.Error);
        }

        (SeriesContext context, IReadOnlyList<PricePoint> points) = series.Value;

        // Each analytic is computed once and the results are threaded into the ones that depend on
        // them, so the pressure rubric and the insight rules cannot disagree with the panels shown
        // beside them.
        TrendStatistics? trend = TrendAnalyzer.Analyze(points);
        VolatilityResult volatility = VolatilityAnalyzer.Analyze(points);
        SeasonalityResult seasonality = SeasonalityAnalyzer.Analyze(points);
        AnomalyResult anomalies = AnomalyDetector.Analyze(points);
        PricePressureResult pressure = PricePressureAnalyzer.Analyze(points, trend, volatility, seasonality);
        ForecastResult forecast = Forecaster.Forecast(points);

        IReadOnlyList<Insight> insights = InsightEngine.Generate(
            points,
            trend,
            volatility,
            seasonality,
            anomalies,
            pressure);

        BenchmarkComparison benchmark = await BenchmarkLoader.LoadAsync(
            dbContext,
            query.CommodityId,
            trend!.LatestPeriod,
            trend.LatestPrice,
            query.From,
            query.To,
            cancellationToken);

        return Result<Response>.Success(new Response(
            Series: context,
            Trend: trend!,
            Volatility: volatility,
            Seasonality: seasonality,
            Anomalies: anomalies,
            Pressure: pressure,
            Forecast: forecast,
            Benchmark: benchmark,
            Insights: insights,
            Points: points));
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/api/analytics/summary", async (
                int commodityId,
                int municipalityId,
                DateOnly? from,
                DateOnly? to,
                IQueryHandler<Query, Response> handler,
                CancellationToken cancellationToken) =>
            {
                Result<Response> result = await handler.Handle(
                    new Query(commodityId, municipalityId, from, to),
                    cancellationToken);

                return result.ToHttpResult();
            })
            .WithName("GetAnalyticsSummary")
            .WithTags("Analytics")
            .AllowAnonymous()
            .Produces<Response>()
            .ProducesProblem(StatusCodes.Status404NotFound);
}
