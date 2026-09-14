using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain.Analytics;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Domain.Errors;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Analytics.GetGeographicComparison;

public sealed record Query(int CommodityId, DateOnly? Period) : IQuery<Response>;

public sealed record MunicipalityPrice(
    int MunicipalityId,
    string MunicipalityName,
    bool HasData,
    DateOnly? Period,
    decimal? Price,
    double? DeviationFromAveragePercent,
    int? Rank,
    double? MonthOverMonthPercent);

public sealed record Response(
    int CommodityId,
    string CommodityName,
    string Unit,
    DateOnly ComparisonPeriod,
    decimal AveragePrice,
    int MunicipalitiesWithData,
    decimal? LowestPrice,
    string? CheapestMunicipality,
    decimal? HighestPrice,
    string? MostExpensiveMunicipality,
    double? SpreadPercent,
    IReadOnlyList<MunicipalityPrice> Municipalities);

internal sealed class Handler(AppDbContext dbContext) : IQueryHandler<Query, Response>
{
    public async Task<Result<Response>> Handle(Query query, CancellationToken cancellationToken)
    {
        var commodity = await dbContext.Commodities
            .AsNoTracking()
            .Where(candidate => candidate.Id == query.CommodityId)
            .Select(candidate => new { candidate.Name, candidate.DefaultUnit })
            .FirstOrDefaultAsync(cancellationToken);

        if (commodity is null)
        {
            return Result<Response>.Failure(CommodityErrors.NotFound(query.CommodityId));
        }

        // Default to the latest month that has any data for this commodity, rather than the current
        // calendar month, which would usually be empty.
        DateOnly? period = query.Period is null
            ? await dbContext.PriceObservations
                .Where(observation => observation.CommodityId == query.CommodityId)
                .MaxAsync(observation => (DateOnly?)observation.Period, cancellationToken)
            : Domain.PriceObservation.NormalizePeriod(query.Period.Value);

        if (period is null)
        {
            return Result<Response>.Failure(
                AnalyticsErrors.NoObservations(commodity.Name, "any municipality"));
        }

        DateOnly comparisonPeriod = period.Value;
        DateOnly previousPeriod = comparisonPeriod.AddMonths(-1);

        var rows = await dbContext.PriceObservations
            .AsNoTracking()
            .Where(observation => observation.CommodityId == query.CommodityId
                                  && (observation.Period == comparisonPeriod
                                      || observation.Period == previousPeriod))
            .Select(observation => new
            {
                observation.MunicipalityId,
                observation.Period,
                observation.Price
            })
            .ToListAsync(cancellationToken);

        List<Domain.Municipality> municipalities = await dbContext.Municipalities
            .AsNoTracking()
            .OrderBy(municipality => municipality.Id)
            .ToListAsync(cancellationToken);

        Dictionary<int, decimal> current = rows
            .Where(row => row.Period == comparisonPeriod)
            .ToDictionary(row => row.MunicipalityId, row => row.Price);

        Dictionary<int, decimal> previous = rows
            .Where(row => row.Period == previousPeriod)
            .ToDictionary(row => row.MunicipalityId, row => row.Price);

        if (current.Count == 0)
        {
            return Result<Response>.Failure(
                AnalyticsErrors.NoObservations(commodity.Name, "any municipality"));
        }

        // The comparison average covers only municipalities that reported. Treating a missing
        // municipality as zero would drag the average down and make every other one look expensive.
        decimal average = current.Values.Average();

        Dictionary<int, int> ranks = current
            .OrderByDescending(pair => pair.Value)
            .Select((pair, index) => (pair.Key, Rank: index + 1))
            .ToDictionary(item => item.Key, item => item.Rank);

        var results = municipalities
            .Select(municipality =>
            {
                if (!current.TryGetValue(municipality.Id, out decimal price))
                {
                    return new MunicipalityPrice(
                        municipality.Id, municipality.Name, false, null, null, null, null, null);
                }

                decimal? previousPrice = previous.TryGetValue(municipality.Id, out decimal earlier)
                    ? earlier
                    : null;

                return new MunicipalityPrice(
                    MunicipalityId: municipality.Id,
                    MunicipalityName: municipality.Name,
                    HasData: true,
                    Period: comparisonPeriod,
                    Price: price,
                    DeviationFromAveragePercent: Statistics.Round(SeriesMath.PercentChange(average, price)),
                    Rank: ranks[municipality.Id],
                    MonthOverMonthPercent: Statistics.Round(SeriesMath.PercentChange(previousPrice, price)));
            })
            .ToArray();

        MunicipalityPrice? cheapest = results
            .Where(row => row.HasData)
            .MinBy(row => row.Price);

        MunicipalityPrice? dearest = results
            .Where(row => row.HasData)
            .MaxBy(row => row.Price);

        return Result<Response>.Success(new Response(
            CommodityId: query.CommodityId,
            CommodityName: commodity.Name,
            Unit: commodity.DefaultUnit,
            ComparisonPeriod: comparisonPeriod,
            AveragePrice: Statistics.RoundMoney(average),
            MunicipalitiesWithData: current.Count,
            LowestPrice: cheapest?.Price,
            CheapestMunicipality: cheapest?.MunicipalityName,
            HighestPrice: dearest?.Price,
            MostExpensiveMunicipality: dearest?.MunicipalityName,
            SpreadPercent: Statistics.Round(SeriesMath.PercentChange(cheapest?.Price, dearest?.Price ?? 0m)),
            Municipalities: results));
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/api/analytics/geographic-comparison", async (
                int commodityId,
                DateOnly? period,
                IQueryHandler<Query, Response> handler,
                CancellationToken cancellationToken) =>
            {
                Result<Response> result = await handler.Handle(
                    new Query(commodityId, period),
                    cancellationToken);

                return result.ToHttpResult();
            })
            .WithName("GetGeographicComparison")
            .WithTags("Analytics")
            .AllowAnonymous()
            .Produces<Response>()
            .ProducesProblem(StatusCodes.Status404NotFound);
}
