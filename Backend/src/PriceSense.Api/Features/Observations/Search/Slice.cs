using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Domain.Errors;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Observations.Search;

public sealed record Query(
    int? CommodityId,
    int? MunicipalityId,
    DateOnly? From,
    DateOnly? To,
    Guid? DatasetImportId,
    int Page,
    int PageSize) : IQuery<PaginatedList<Response>>;

public sealed record Response(
    long Id,
    int CommodityId,
    string CommodityName,
    int MunicipalityId,
    string MunicipalityName,
    DateOnly Period,
    decimal Price,
    string Unit,
    Guid? DatasetImportId,
    string? SourceProvider);

internal sealed class Handler(AppDbContext dbContext) : IQueryHandler<Query, PaginatedList<Response>>
{
    private const int MaxPageSize = 500;

    public async Task<Result<PaginatedList<Response>>> Handle(Query query, CancellationToken cancellationToken)
    {
        // Validated here rather than by the endpoint filter: the filter inspects bound arguments,
        // and this query is assembled by the endpoint from individual query-string values, so there
        // is no bound Query instance for it to find.
        if (query.From is not null && query.To is not null && query.From > query.To)
        {
            return Result<PaginatedList<Response>>.Failure(PriceObservationErrors.InvalidDateRange);
        }

        // Pagination is clamped rather than rejected: a caller asking for 10 000 rows wants data,
        // not an error, and an unbounded page size is a denial-of-service waiting to happen.
        int page = Math.Max(1, query.Page);
        int pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        IQueryable<Domain.PriceObservation> observations = dbContext.PriceObservations.AsNoTracking();

        if (query.CommodityId is not null)
        {
            observations = observations.Where(observation => observation.CommodityId == query.CommodityId);
        }

        if (query.MunicipalityId is not null)
        {
            observations = observations.Where(observation => observation.MunicipalityId == query.MunicipalityId);
        }

        if (query.From is not null)
        {
            observations = observations.Where(observation => observation.Period >= query.From);
        }

        if (query.To is not null)
        {
            observations = observations.Where(observation => observation.Period <= query.To);
        }

        // Filtering by import is what makes provenance traceable in both directions: from a figure to
        // the file that produced it, and from a file to the figures it is currently responsible for.
        // "Currently" matters — a later overwrite reassigns a row, so this is the live attribution
        // rather than a record of what the file once contained.
        if (query.DatasetImportId is not null)
        {
            observations = observations.Where(
                observation => observation.DatasetImportId == query.DatasetImportId);
        }

        // Ordering before pagination is not optional: without a stable order, rows can appear on two
        // pages or on none.
        PaginatedList<Response> results = await observations
            .OrderByDescending(observation => observation.Period)
            .ThenBy(observation => observation.CommodityId)
            .ThenBy(observation => observation.MunicipalityId)
            .Select(observation => new Response(
                observation.Id,
                observation.CommodityId,
                observation.Commodity!.Name,
                observation.MunicipalityId,
                observation.Municipality!.Name,
                observation.Period,
                observation.Price,
                observation.Unit,
                observation.DatasetImportId,
                observation.DatasetImport == null ? null : observation.DatasetImport.SourceProvider))
            .ToPaginatedListAsync(page, pageSize, cancellationToken);

        return Result<PaginatedList<Response>>.Success(results);
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/api/observations", async (
                int? commodityId,
                int? municipalityId,
                DateOnly? from,
                DateOnly? to,
                Guid? datasetImportId,
                int? page,
                int? pageSize,
                IQueryHandler<Query, PaginatedList<Response>> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new Query(
                    commodityId,
                    municipalityId,
                    from,
                    to,
                    datasetImportId,
                    page ?? 1,
                    pageSize ?? 50);

                Result<PaginatedList<Response>> result = await handler.Handle(query, cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("SearchObservations")
            .WithTags("Observations")
            .AllowAnonymous()
            .Produces<PaginatedList<Response>>()
            .ProducesValidationProblem();
}
