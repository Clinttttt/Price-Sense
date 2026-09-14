using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Dataset.GetCoverageMatrix;

public sealed record Query(DateOnly? Period) : IQuery<Response>;

/// <summary>How much of one commodity group one municipality reported in the period.</summary>
public sealed record CellCoverage(
    string Category,
    int Reported,
    int Monitored)
{
    /// <summary>Reported as a percentage of monitored, rounded to the nearest whole percent.</summary>
    public int CompletenessPercent => Monitored == 0
        ? 0
        : (int)Math.Round(Reported * 100d / Monitored, MidpointRounding.AwayFromZero);
}

public sealed record MunicipalityCoverage(
    int MunicipalityId,
    string MunicipalityName,
    string MunicipalitySlug,
    IReadOnlyList<CellCoverage> Cells,
    int Reported,
    int Monitored)
{
    public int CompletenessPercent => Monitored == 0
        ? 0
        : (int)Math.Round(Reported * 100d / Monitored, MidpointRounding.AwayFromZero);
}

public sealed record Response(
    DateOnly? Period,
    IReadOnlyList<string> Categories,
    IReadOnlyList<MunicipalityCoverage> Municipalities,
    int Reported,
    int Monitored,
    bool IsComplete);

/// <summary>
/// Whether the five municipalities are actually comparable in a given month.
/// </summary>
/// <remarks>
/// Every cross-municipality figure this platform produces silently assumes the towns reported roughly
/// the same things. That assumption is usually unstated and occasionally wrong: a town that skipped its
/// fish prices will still appear in a comparison, just measured on a different basket. This answers the
/// question directly, per municipality and per commodity group, so a reader can see whether a gap
/// explains a difference before attributing it to the market.
/// <para>
/// The denominator is the count of <em>active</em> commodities in the group. A commodity retired from
/// monitoring is not a gap, so counting it as one would make full coverage unreachable.
/// </para>
/// </remarks>
internal sealed class Handler(AppDbContext dbContext) : IQueryHandler<Query, Response>
{
    public async Task<Result<Response>> Handle(Query query, CancellationToken cancellationToken)
    {
        DateOnly? period = query.Period ?? await dbContext.PriceObservations
            .AsNoTracking()
            .MaxAsync(observation => (DateOnly?)observation.Period, cancellationToken);

        var monitored = await dbContext.Commodities
            .AsNoTracking()
            .Where(commodity => commodity.IsActive)
            .GroupBy(commodity => commodity.Category)
            .Select(group => new { Category = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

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

        // Distinct commodities reported, because one commodity cannot count twice towards its group
        // even if the same month were somehow recorded under two imports.
        var reported = period is null
            ? []
            : await dbContext.PriceObservations
                .AsNoTracking()
                .Where(observation => observation.Period == period)
                .GroupBy(observation => new
                {
                    observation.MunicipalityId,
                    observation.Commodity!.Category
                })
                .Select(group => new
                {
                    group.Key.MunicipalityId,
                    group.Key.Category,
                    Count = group.Select(observation => observation.CommodityId).Distinct().Count()
                })
                .ToListAsync(cancellationToken);

        // Ordered by the enum so the columns read in the same sequence everywhere in the interface.
        List<CommodityCategory> categories = [.. monitored
            .Select(entry => entry.Category)
            .OrderBy(category => category)];

        Dictionary<CommodityCategory, int> monitoredByCategory = monitored
            .ToDictionary(entry => entry.Category, entry => entry.Count);

        List<MunicipalityCoverage> rows = [];

        foreach (var municipality in municipalities)
        {
            List<CellCoverage> cells = [];

            foreach (CommodityCategory category in categories)
            {
                int count = reported
                    .FirstOrDefault(entry =>
                        entry.MunicipalityId == municipality.Id && entry.Category == category)
                    ?.Count ?? 0;

                cells.Add(new CellCoverage(
                    category.ToString(),
                    count,
                    monitoredByCategory[category]));
            }

            rows.Add(new MunicipalityCoverage(
                municipality.Id,
                municipality.Name,
                municipality.Slug,
                cells,
                cells.Sum(cell => cell.Reported),
                cells.Sum(cell => cell.Monitored)));
        }

        int totalReported = rows.Sum(row => row.Reported);
        int totalMonitored = rows.Sum(row => row.Monitored);

        return Result.Success(new Response(
            period,
            [.. categories.Select(category => category.ToString())],
            rows,
            totalReported,
            totalMonitored,
            totalMonitored > 0 && totalReported == totalMonitored));
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/dataset/coverage-matrix", async (
                DateOnly? period,
                IQueryHandler<Query, Response> handler,
                CancellationToken cancellationToken) =>
            {
                Result<Response> result = await handler.Handle(new Query(period), cancellationToken);

                return result.ToHttpResult();
            })
            .WithName("GetCoverageMatrix")
            .WithTags("Dataset")
            .WithSummary("Reports how completely each municipality reported each commodity group in a month.")
            .AllowAnonymous();
    }
}
