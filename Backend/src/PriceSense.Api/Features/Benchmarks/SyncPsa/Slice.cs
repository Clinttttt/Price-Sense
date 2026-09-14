using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Authentication;
using PriceSense.Api.Infrastructure.Persistence;
using PriceSense.Api.Infrastructure.Persistence.Seed;

namespace PriceSense.Api.Features.Benchmarks.SyncPsa;

public sealed record Command : ICommand<Response>;

public sealed record SeriesOutcome(
    string CommodityCode,
    string CommodityName,
    string PsaLabel,
    int Added,
    int Revised,
    int Unchanged,
    string? Problem);

public sealed record Response(
    Guid ImportId,
    string Provider,
    string Geography,
    int SeriesRequested,
    int SeriesWithData,
    int SeriesUnavailable,
    int Added,
    int Revised,
    DateOnly? CoverageStart,
    DateOnly? CoverageEnd,
    IReadOnlyList<SeriesOutcome> Outcomes);

/// <summary>
/// Pulls the Surigao del Sur provincial series from PSA OpenSTAT.
/// </summary>
/// <remarks>
/// <para>
/// This is the only external data source in the platform, and it is a benchmark rather than a
/// substitute. PSA's geographic floor is the province, so it can never supply the municipal
/// observations this platform exists to analyse — what it supplies is a published figure to compare
/// them against, which is the difference between "Cantilan rice is ₱48" and "Cantilan rice is ₱48,
/// against ₱45.07 published for the province".
/// </para>
/// <para>
/// The run is recorded as a <see cref="DatasetImport"/> exactly like a CSV upload, so provenance is
/// uniform: the Data page shows the PSA sync beside the local imports with its own provider string
/// and row counts. Existing figures are revised rather than duplicated, because PSA restates earlier
/// months as survey returns arrive.
/// </para>
/// </remarks>
internal sealed class Handler(
    AppDbContext dbContext,
    PsaOpenStatClient client,
    CurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<Command, Response>
{
    public async Task<Result<Response>> Handle(Command command, CancellationToken cancellationToken)
    {
        DateTime utcNow = timeProvider.GetUtcNow().UtcDateTime;

        List<Commodity> mapped = await dbContext.Commodities
            .Where(commodity => commodity.PsaTableId != null && commodity.PsaLabel != null)
            .ToListAsync(cancellationToken);

        if (mapped.Count == 0)
        {
            return Result<Response>.Failure(Error.Failure(
                "benchmark.no_mapped_commodities",
                "No commodity is mapped to a PSA OpenSTAT series, so there is nothing to sync."));
        }

        Dictionary<string, PsaSeriesRef> wanted = mapped.ToDictionary(
            commodity => commodity.Code,
            commodity => new PsaSeriesRef(commodity.PsaTableId!, commodity.PsaLabel!),
            StringComparer.Ordinal);

        IReadOnlyList<PsaSeriesResult> series = await client.ReadAsync(wanted, cancellationToken);

        var import = DatasetImport.Create(
            fileName: $"psa-openstat-surigao-del-sur-{utcNow:yyyyMMdd}",
            sourceProvider: PsaSeriesMap.ProviderName,
            datasetVersion: $"retrieved {utcNow:yyyy-MM-dd}",
            mode: ImportMode.Overwrite,
            checksumSha256: string.Empty,
            importedBy: currentUser.AuditName,
            utcNow: utcNow);

        dbContext.DatasetImports.Add(import);

        Dictionary<int, Commodity> byId = mapped.ToDictionary(commodity => commodity.Id);
        Dictionary<string, int> idByCode = mapped.ToDictionary(
            commodity => commodity.Code,
            commodity => commodity.Id,
            StringComparer.Ordinal);

        // One query for every existing benchmark row, rather than a lookup per point.
        Dictionary<(int CommodityId, DateOnly Period), BenchmarkObservation> existing =
            await dbContext.BenchmarkObservations
                .Where(observation => observation.Geography == PsaSeriesMap.SurigaoDelSurName)
                .ToDictionaryAsync(
                    observation => (observation.CommodityId, observation.Period),
                    cancellationToken);

        var outcomes = new List<SeriesOutcome>(series.Count);
        var totalAdded = 0;
        var totalRevised = 0;
        var periods = new List<DateOnly>();

        foreach (PsaSeriesResult result in series)
        {
            if (!idByCode.TryGetValue(result.CommodityCode, out int commodityId))
            {
                continue;
            }

            Commodity commodity = byId[commodityId];

            if (result.Problem is not null)
            {
                outcomes.Add(new SeriesOutcome(
                    result.CommodityCode, commodity.Name, result.Label, 0, 0, 0, result.Problem));

                continue;
            }

            var added = 0;
            var revised = 0;
            var unchanged = 0;

            foreach (PsaPoint point in result.Points)
            {
                periods.Add(point.Period);

                if (existing.TryGetValue((commodityId, point.Period), out BenchmarkObservation? current))
                {
                    if (current.Price == point.Price)
                    {
                        unchanged++;
                        continue;
                    }

                    current.Revise(point.Price, import.Id, utcNow);
                    revised++;
                    continue;
                }

                BenchmarkObservation observation = BenchmarkObservation.Create(
                    commodityId,
                    point.Period,
                    point.Price,
                    commodity.DefaultUnit,
                    PsaSeriesMap.SurigaoDelSurName,
                    import.Id,
                    utcNow);

                dbContext.BenchmarkObservations.Add(observation);

                // Added to the lookup so a duplicate period inside one response cannot insert twice.
                existing[(commodityId, point.Period)] = observation;
                added++;
            }

            totalAdded += added;
            totalRevised += revised;

            outcomes.Add(new SeriesOutcome(
                result.CommodityCode, commodity.Name, result.Label, added, revised, unchanged, null));
        }

        int withData = outcomes.Count(outcome => outcome.Problem is null);
        int unavailable = outcomes.Count - withData;

        import.Complete(
            totalRows: totalAdded + totalRevised,
            acceptedRows: totalAdded,
            // A series PSA does not publish for this province is not a broken row — it is an absent
            // cell, and counting it as rejected would make a healthy sync look like a failure.
            rejectedRows: 0,
            duplicateRows: 0,
            revisedRows: totalRevised,
            coverageStart: periods.Count == 0 ? null : periods.Min(),
            coverageEnd: periods.Count == 0 ? null : periods.Max());

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<Response>.Success(new Response(
            ImportId: import.Id,
            Provider: PsaSeriesMap.ProviderName,
            Geography: PsaSeriesMap.SurigaoDelSurName,
            SeriesRequested: wanted.Count,
            SeriesWithData: withData,
            SeriesUnavailable: unavailable,
            Added: totalAdded,
            Revised: totalRevised,
            CoverageStart: import.CoverageStart,
            CoverageEnd: import.CoverageEnd,
            Outcomes: [.. outcomes.OrderBy(outcome => outcome.CommodityName)]));
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("/api/benchmarks/psa/sync", async (
                ICommandHandler<Command, Response> handler,
                CancellationToken cancellationToken) =>
            {
                Result<Response> result = await handler.Handle(new Command(), cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("SyncPsaBenchmarks")
            .WithTags("Benchmarks")
            // A write that reaches an external service and stores its output: admin only.
            .RequireAuthorization(Policies.ManageData)
            .Produces<Response>()
            .ProducesProblem(StatusCodes.Status400BadRequest);
}
