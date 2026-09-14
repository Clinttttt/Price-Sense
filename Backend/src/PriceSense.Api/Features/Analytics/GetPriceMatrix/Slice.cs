using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain.Analytics;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Analytics.GetPriceMatrix;

public sealed record Query(DateOnly? Period) : IQuery<Response>;

/// <summary>One municipality's standing on one commodity, against the five-town average.</summary>
public sealed record MatrixCell(
    int MunicipalityId,
    decimal? Price,
    double? DeviationPercent);

public sealed record MatrixRow(
    int CommodityId,
    string CommodityName,
    string Category,
    string Unit,
    decimal AveragePrice,
    int MunicipalitiesReporting,
    double SpreadPercent,
    IReadOnlyList<MatrixCell> Cells);

public sealed record MatrixMunicipality(
    int MunicipalityId,
    string Name,
    string Slug,
    int CheapestCount,
    int DearestCount,
    double? AverageDeviationPercent);

public sealed record Response(
    DateOnly? Period,
    IReadOnlyList<MatrixMunicipality> Municipalities,
    IReadOnlyList<MatrixRow> Rows);

/// <summary>
/// Where prices sit above or below the five-town average, for every commodity at once.
/// </summary>
/// <remarks>
/// The single-commodity comparison answers "who is dearest for rice". This answers the question a
/// market officer actually asks: "is my town consistently dearer, or was that one commodity?" A town
/// that is 4% above on forty commodities is a different finding from one that is 30% above on two.
/// <para>
/// Deviation is measured on <strong>price levels</strong>, deliberately, not on an index. Indexing each
/// commodity to its own base cancels the constant multiplier that distinguishes the municipalities, so
/// an index matrix would read as near-identical everywhere and say nothing. The trade-off is that levels
/// cannot be averaged across commodities directly — a peso on rice is not a peso on shrimp — so the
/// per-municipality summary averages the <em>percentage</em> deviations instead.
/// </para>
/// <para>
/// A municipality with no observation for a commodity is <c>null</c>, not zero, and is excluded from
/// that commodity's average. Treating a gap as a price would drag the average toward nothing.
/// </para>
/// </remarks>
internal sealed class Handler(AppDbContext dbContext) : IQueryHandler<Query, Response>
{
    public async Task<Result<Response>> Handle(Query query, CancellationToken cancellationToken)
    {
        DateOnly? period = query.Period ?? await dbContext.PriceObservations
            .AsNoTracking()
            .MaxAsync(observation => (DateOnly?)observation.Period, cancellationToken);

        var municipalities = await dbContext.Municipalities
            .AsNoTracking()
            .OrderBy(municipality => municipality.Id)
            .Select(municipality => new
            {
                municipality.Id,
                municipality.Name,
                municipality.Slug
            })
            .ToListAsync(cancellationToken);

        if (period is null)
        {
            return Result.Success(new Response(
                null,
                [.. municipalities.Select(item =>
                    new MatrixMunicipality(item.Id, item.Name, item.Slug, 0, 0, null))],
                []));
        }

        var observations = await dbContext.PriceObservations
            .AsNoTracking()
            .Where(observation => observation.Period == period)
            .Select(observation => new
            {
                observation.CommodityId,
                CommodityName = observation.Commodity!.Name,
                Category = observation.Commodity.Category.ToString(),
                observation.Commodity.DefaultUnit,
                observation.MunicipalityId,
                observation.Price
            })
            .ToListAsync(cancellationToken);

        // The comparison itself is a pure function, so it is unit-tested against hand-computed values
        // rather than only exercised through this endpoint.
        CrossSection section = CrossSectionAnalyzer.Build(
            observations.Select(observation => new PriceQuote(
                observation.CommodityId,
                observation.MunicipalityId,
                observation.Price)),
            [.. municipalities.Select(municipality => municipality.Id)]);

        Dictionary<int, (string Name, string Category, string Unit)> labels = observations
            .GroupBy(observation => observation.CommodityId)
            .ToDictionary(
                group => group.Key,
                group => (
                    group.First().CommodityName,
                    group.First().Category,
                    group.First().DefaultUnit));

        List<MatrixRow> rows = [.. section.Commodities
            .Select(spread => new MatrixRow(
                spread.CommodityId,
                labels[spread.CommodityId].Name,
                labels[spread.CommodityId].Category,
                labels[spread.CommodityId].Unit,
                spread.AveragePrice,
                spread.MunicipalitiesReporting,
                spread.SpreadPercent,
                // Municipalities that did not report are carried as nulls rather than dropped, so the
                // grid keeps its shape and a gap is visibly a gap.
                [.. municipalities.Select(municipality =>
                {
                    QuoteDeviation? quote = spread.Deviations
                        .FirstOrDefault(deviation => deviation.MunicipalityId == municipality.Id);

                    return new MatrixCell(
                        municipality.Id,
                        quote?.Price,
                        quote?.DeviationPercent);
                })]))
            .OrderBy(row => row.CommodityName, StringComparer.OrdinalIgnoreCase)];

        List<MatrixMunicipality> summary = [.. municipalities.Select(municipality =>
        {
            MunicipalityStanding standing = section.Standings
                .First(item => item.MunicipalityId == municipality.Id);

            return new MatrixMunicipality(
                municipality.Id,
                municipality.Name,
                municipality.Slug,
                standing.CheapestCount,
                standing.DearestCount,
                standing.AverageDeviationPercent);
        })];

        return Result.Success(new Response(period, summary, rows));
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/analytics/price-matrix", async (
                DateOnly? period,
                IQueryHandler<Query, Response> handler,
                CancellationToken cancellationToken) =>
            {
                Result<Response> result = await handler.Handle(new Query(period), cancellationToken);

                return result.ToHttpResult();
            })
            .WithName("GetPriceMatrix")
            .WithTags("Analytics")
            .WithSummary("Deviation from the five-municipality average for every commodity in a month.")
            .AllowAnonymous();
    }
}
