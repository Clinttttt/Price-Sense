using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Dataset.GetStatus;

public sealed record Query : IQuery<Response>;

/// <summary>
/// What kind of municipal price records the platform is currently serving.
/// </summary>
/// <remarks>
/// Derived from the provenance of the imports that own the observations, never set by configuration.
/// The distinction is the whole point: a screenshot of a price is indistinguishable from a real one
/// unless the interface says which it is, so the interface has to be able to work it out.
/// </remarks>
public enum LocalDataKind
{
    /// <summary>No municipal observations at all.</summary>
    Empty = 0,

    /// <summary>Every municipal observation came from the generated demonstration history.</summary>
    DemonstrationOnly = 1,

    /// <summary>Both generated and collected records are present.</summary>
    Mixed = 2,

    /// <summary>Every municipal observation came from a collected source.</summary>
    Authorized = 3
}

public sealed record Response(
    LocalDataKind LocalDataKind,
    int MunicipalObservations,
    int DemonstrationObservations,
    int AuthorizedObservations,
    DateOnly? EarliestLocalPeriod,
    DateOnly? LatestLocalPeriod,
    int MunicipalitiesReportingLatest,
    int MunicipalitiesTotal,
    DateOnly? LatestBenchmarkPeriod,
    DateTime? LastImportedAt);

/// <summary>
/// Answers "what am I looking at?" for the whole application in one small read.
/// </summary>
/// <remarks>
/// This exists as its own slice rather than as fields on the dashboard overview because every page
/// needs it, not just the dashboard. It is deliberately cheap — counts and maxima, no series loading —
/// because the application shell requests it once on startup.
/// <para>
/// Only <c>price_observations</c> are considered. Provincial benchmark figures live in their own table,
/// so the PSA sync cannot influence the local data status even though it is recorded as an import like
/// any other. That falls out of the schema rather than needing a filter.
/// </para>
/// </remarks>
internal sealed class Handler(AppDbContext dbContext) : IQueryHandler<Query, Response>
{
    public async Task<Result<Response>> Handle(Query query, CancellationToken cancellationToken)
    {
        // Grouped in one pass so the two counts cannot disagree with the total.
        var provenance = await dbContext.PriceObservations
            .AsNoTracking()
            .GroupBy(observation =>
                observation.DatasetImport!.SourceProvider == DatasetImport.SyntheticProvider)
            .Select(group => new { IsDemonstration = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        int demonstration = provenance
            .Where(entry => entry.IsDemonstration)
            .Sum(entry => entry.Count);

        int authorized = provenance
            .Where(entry => !entry.IsDemonstration)
            .Sum(entry => entry.Count);

        DateOnly? earliest = await dbContext.PriceObservations
            .AsNoTracking()
            .MinAsync(observation => (DateOnly?)observation.Period, cancellationToken);

        DateOnly? latest = await dbContext.PriceObservations
            .AsNoTracking()
            .MaxAsync(observation => (DateOnly?)observation.Period, cancellationToken);

        // Reporting coverage is only meaningful for a specific month, so it is measured on the latest
        // one rather than over all history, where every municipality would trivially appear.
        int reporting = latest is null
            ? 0
            : await dbContext.PriceObservations
                .AsNoTracking()
                .Where(observation => observation.Period == latest)
                .Select(observation => observation.MunicipalityId)
                .Distinct()
                .CountAsync(cancellationToken);

        int municipalities = await dbContext.Municipalities.CountAsync(cancellationToken);

        DateOnly? latestBenchmark = await dbContext.BenchmarkObservations
            .AsNoTracking()
            .MaxAsync(observation => (DateOnly?)observation.Period, cancellationToken);

        DateTime? lastImportedAt = await dbContext.DatasetImports
            .AsNoTracking()
            .MaxAsync(import => (DateTime?)import.ImportedAt, cancellationToken);

        return Result.Success(new Response(
            Classify(demonstration, authorized),
            demonstration + authorized,
            demonstration,
            authorized,
            earliest,
            latest,
            reporting,
            municipalities,
            latestBenchmark,
            lastImportedAt));
    }

    private static LocalDataKind Classify(int demonstration, int authorized) => (demonstration, authorized) switch
    {
        (0, 0) => LocalDataKind.Empty,
        (> 0, 0) => LocalDataKind.DemonstrationOnly,
        (0, > 0) => LocalDataKind.Authorized,
        _ => LocalDataKind.Mixed
    };
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/dataset/status", async (
                IQueryHandler<Query, Response> handler,
                CancellationToken cancellationToken) =>
            {
                Result<Response> result = await handler.Handle(new Query(), cancellationToken);

                return result.ToHttpResult();
            })
            .WithName("GetDatasetStatus")
            .WithTags("Dataset")
            .WithSummary("Reports whether the municipal price records are collected or demonstration data.")
            .AllowAnonymous();
    }
}
