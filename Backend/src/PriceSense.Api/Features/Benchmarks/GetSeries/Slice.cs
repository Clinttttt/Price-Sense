using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Domain.Errors;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Persistence;
using PriceSense.Api.Infrastructure.Persistence.Seed;

namespace PriceSense.Api.Features.Benchmarks.GetSeries;

public sealed record Query(int CommodityId, DateOnly? From, DateOnly? To) : IQuery<Response>;

public sealed record Point(DateOnly Period, decimal Price);

public sealed record Response(
    int CommodityId,
    string CommodityName,
    string Unit,
    string Source,
    string Geography,
    string? PsaLabel,
    DateTime? RetrievedAt,
    int ObservationCount,
    DateOnly? FirstPeriod,
    DateOnly? LatestPeriod,
    IReadOnlyList<Point> Points);

/// <summary>
/// The published provincial series on its own, without the municipal analytics around it.
/// </summary>
/// <remarks>
/// Separate from <c>GetSummary</c> because the two answer different questions. The summary answers
/// "how is this commodity behaving in this municipality, and how does that compare"; this answers
/// "what has PSA published for the province", which a user may want without picking a municipality at
/// all — and which the comparison page needs without pulling a full analytics computation per series.
/// </remarks>
internal sealed class Handler(AppDbContext dbContext) : IQueryHandler<Query, Response>
{
    public async Task<Result<Response>> Handle(Query query, CancellationToken cancellationToken)
    {
        var commodity = await dbContext.Commodities
            .AsNoTracking()
            .Where(candidate => candidate.Id == query.CommodityId)
            .Select(candidate => new
            {
                candidate.Name,
                candidate.DefaultUnit,
                candidate.PsaLabel
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (commodity is null)
        {
            return Result<Response>.Failure(CommodityErrors.NotFound(query.CommodityId));
        }

        IQueryable<Domain.BenchmarkObservation> observations = dbContext.BenchmarkObservations
            .AsNoTracking()
            .Where(observation => observation.CommodityId == query.CommodityId
                                  && observation.Geography == PsaSeriesMap.SurigaoDelSurName);

        if (query.From is not null)
        {
            observations = observations.Where(observation => observation.Period >= query.From);
        }

        if (query.To is not null)
        {
            observations = observations.Where(observation => observation.Period <= query.To);
        }

        List<Point> points = await observations
            .OrderBy(observation => observation.Period)
            .Select(observation => new Point(observation.Period, observation.Price))
            .ToListAsync(cancellationToken);

        // When the series was last pulled, so a stale benchmark is visible as stale.
        DateTime? retrievedAt = await dbContext.DatasetImports
            .Where(import => import.SourceProvider == PsaSeriesMap.ProviderName)
            .MaxAsync(import => (DateTime?)import.ImportedAt, cancellationToken);

        return Result<Response>.Success(new Response(
            CommodityId: query.CommodityId,
            CommodityName: commodity.Name,
            Unit: commodity.DefaultUnit,
            Source: PsaSeriesMap.ProviderName,
            Geography: PsaSeriesMap.SurigaoDelSurName,
            PsaLabel: commodity.PsaLabel,
            RetrievedAt: retrievedAt,
            ObservationCount: points.Count,
            FirstPeriod: points.Count == 0 ? null : points[0].Period,
            LatestPeriod: points.Count == 0 ? null : points[^1].Period,
            Points: points));
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/api/benchmarks/series", async (
                int commodityId,
                DateOnly? from,
                DateOnly? to,
                IQueryHandler<Query, Response> handler,
                CancellationToken cancellationToken) =>
            {
                Result<Response> result = await handler.Handle(
                    new Query(commodityId, from, to),
                    cancellationToken);

                return result.ToHttpResult();
            })
            .WithName("GetBenchmarkSeries")
            .WithTags("Benchmarks")
            .AllowAnonymous()
            .Produces<Response>()
            .ProducesProblem(StatusCodes.Status404NotFound);
}
