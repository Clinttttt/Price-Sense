using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain.Analytics;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Domain.Errors;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Analytics.GetCommodityComparison;

public sealed record Query(
    int MunicipalityId,
    DateOnly? From,
    DateOnly? To) : IQuery<Response>;

public sealed record CommodityChange(
    int CommodityId,
    string CommodityName,
    string Category,
    string Unit,
    int ObservationCount,
    DateOnly FirstPeriod,
    decimal FirstPrice,
    DateOnly LatestPeriod,
    decimal LatestPrice,
    double ChangePercent,
    double? VolatilityPercent,
    string? VolatilityClass);

public sealed record Response(
    int MunicipalityId,
    string MunicipalityName,
    DateOnly? From,
    DateOnly? To,
    IReadOnlyList<CommodityChange> Commodities,
    string VolatilityBands);

internal sealed class Handler(AppDbContext dbContext) : IQueryHandler<Query, Response>
{
    public async Task<Result<Response>> Handle(Query query, CancellationToken cancellationToken)
    {
        string? municipalityName = await dbContext.Municipalities
            .AsNoTracking()
            .Where(municipality => municipality.Id == query.MunicipalityId)
            .Select(municipality => municipality.Name)
            .FirstOrDefaultAsync(cancellationToken);

        if (municipalityName is null)
        {
            return Result<Response>.Failure(MunicipalityErrors.NotFound(query.MunicipalityId));
        }

        IQueryable<Domain.PriceObservation> observations = dbContext.PriceObservations
            .AsNoTracking()
            .Where(observation => observation.MunicipalityId == query.MunicipalityId);

        if (query.From is not null)
        {
            observations = observations.Where(observation => observation.Period >= query.From);
        }

        if (query.To is not null)
        {
            observations = observations.Where(observation => observation.Period <= query.To);
        }

        // One round trip for every commodity in the municipality. Grouping in memory rather than
        // issuing a query per commodity keeps this a single scan of an indexed range.
        var rows = await observations
            .Select(observation => new
            {
                observation.CommodityId,
                observation.Commodity!.Name,
                observation.Commodity.Category,
                observation.Commodity.DefaultUnit,
                observation.Period,
                observation.Price
            })
            .ToListAsync(cancellationToken);

        var comparisons = new List<CommodityChange>();

        foreach (var group in rows.GroupBy(row => row.CommodityId))
        {
            var ordered = group.OrderBy(row => row.Period).ToArray();

            // A single observation has no change to report, so it is excluded rather than shown
            // as 0%, which would read as "stable" when it is really "unknown".
            if (ordered.Length < 2)
            {
                continue;
            }

            IReadOnlyList<PricePoint> points =
                [.. ordered.Select(row => new PricePoint(row.Period, row.Price))];

            VolatilityResult volatility = VolatilityAnalyzer.Analyze(points);

            var first = ordered[0];
            var last = ordered[^1];

            comparisons.Add(new CommodityChange(
                CommodityId: group.Key,
                CommodityName: first.Name,
                Category: first.Category.ToString(),
                Unit: first.DefaultUnit,
                ObservationCount: ordered.Length,
                FirstPeriod: first.Period,
                FirstPrice: first.Price,
                LatestPeriod: last.Period,
                LatestPrice: last.Price,
                ChangePercent: Statistics.Round(SeriesMath.PercentChange(first.Price, last.Price)) ?? 0d,
                VolatilityPercent: volatility.MonthlyReturnStdDevPercent,
                VolatilityClass: volatility.Class?.ToString()));
        }

        return Result<Response>.Success(new Response(
            MunicipalityId: query.MunicipalityId,
            MunicipalityName: municipalityName,
            From: query.From,
            To: query.To,
            Commodities: [.. comparisons.OrderByDescending(item => item.ChangePercent)],
            VolatilityBands: VolatilityAnalyzer.DescribeBands()));
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/api/analytics/commodity-comparison", async (
                int municipalityId,
                DateOnly? from,
                DateOnly? to,
                IQueryHandler<Query, Response> handler,
                CancellationToken cancellationToken) =>
            {
                Result<Response> result = await handler.Handle(
                    new Query(municipalityId, from, to),
                    cancellationToken);

                return result.ToHttpResult();
            })
            .WithName("GetCommodityComparison")
            .WithTags("Analytics")
            .AllowAnonymous()
            .Produces<Response>()
            .ProducesProblem(StatusCodes.Status404NotFound);
}
