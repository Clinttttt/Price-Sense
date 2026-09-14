using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Domain.Analytics;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Domain.Errors;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Analytics.Shared;

/// <summary>Identity of the series an analytic was computed over, echoed back with every response.</summary>
public sealed record SeriesContext(
    int CommodityId,
    string CommodityCode,
    string CommodityName,
    string Unit,
    int MunicipalityId,
    string MunicipalityName,
    DateOnly FirstPeriod,
    DateOnly LatestPeriod,
    int ObservationCount);

/// <summary>
/// Loads a single commodity-and-municipality price series.
/// </summary>
/// <remarks>
/// Shared by every analytics slice, which is why it sits in <c>Shared</c> rather than being copied.
/// It only loads and shapes data — no statistic is computed here, so the pure functions in
/// <c>Domain.Analytics</c> stay the single place any number comes from.
/// </remarks>
internal static class SeriesLoader
{
    public static async Task<Result<(SeriesContext Context, IReadOnlyList<PricePoint> Points)>> LoadAsync(
        AppDbContext dbContext,
        int commodityId,
        int municipalityId,
        DateOnly? from,
        DateOnly? to,
        CancellationToken cancellationToken)
    {
        var reference = await dbContext.Commodities
            .AsNoTracking()
            .Where(commodity => commodity.Id == commodityId)
            .Select(commodity => new { commodity.Code, commodity.Name, commodity.DefaultUnit })
            .FirstOrDefaultAsync(cancellationToken);

        if (reference is null)
        {
            return Result<(SeriesContext, IReadOnlyList<PricePoint>)>.Failure(
                CommodityErrors.NotFound(commodityId));
        }

        string? municipalityName = await dbContext.Municipalities
            .AsNoTracking()
            .Where(municipality => municipality.Id == municipalityId)
            .Select(municipality => municipality.Name)
            .FirstOrDefaultAsync(cancellationToken);

        if (municipalityName is null)
        {
            return Result<(SeriesContext, IReadOnlyList<PricePoint>)>.Failure(
                MunicipalityErrors.NotFound(municipalityId));
        }

        IQueryable<Domain.PriceObservation> query = dbContext.PriceObservations
            .AsNoTracking()
            .Where(observation => observation.CommodityId == commodityId
                                  && observation.MunicipalityId == municipalityId);

        if (from is not null)
        {
            query = query.Where(observation => observation.Period >= from);
        }

        if (to is not null)
        {
            query = query.Where(observation => observation.Period <= to);
        }

        List<PricePoint> points = await query
            .OrderBy(observation => observation.Period)
            .Select(observation => new PricePoint(observation.Period, observation.Price))
            .ToListAsync(cancellationToken);

        if (points.Count == 0)
        {
            // Distinct from insufficient data: there is nothing here at all, which the UI states
            // differently from "some rows exist but too few to compute this".
            return Result<(SeriesContext, IReadOnlyList<PricePoint>)>.Failure(
                AnalyticsErrors.NoObservations(reference.Name, municipalityName));
        }

        var context = new SeriesContext(
            CommodityId: commodityId,
            CommodityCode: reference.Code,
            CommodityName: reference.Name,
            Unit: reference.DefaultUnit,
            MunicipalityId: municipalityId,
            MunicipalityName: municipalityName,
            FirstPeriod: points[0].Period,
            LatestPeriod: points[^1].Period,
            ObservationCount: points.Count);

        return Result<(SeriesContext, IReadOnlyList<PricePoint>)>.Success((context, points));
    }
}
