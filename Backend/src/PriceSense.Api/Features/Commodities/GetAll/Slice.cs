using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Extensions;
using PriceSense.Api.Features.Commodities.Shared;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Commodities.GetAll;

public sealed record Query(bool IncludeInactive) : IQuery<IReadOnlyList<CommodityResponse>>;

internal sealed class Handler(AppDbContext dbContext)
    : IQueryHandler<Query, IReadOnlyList<CommodityResponse>>
{
    public async Task<Result<IReadOnlyList<CommodityResponse>>> Handle(
        Query query,
        CancellationToken cancellationToken)
    {
        List<CommodityResponse> commodities = await dbContext.Commodities
            .AsNoTracking()
            .Where(commodity => query.IncludeInactive || commodity.IsActive)
            // Curated order, so a category reads the way the monitoring list does rather than by id.
            .OrderBy(commodity => commodity.Category)
            .ThenBy(commodity => commodity.DisplayOrder)
            .ThenBy(commodity => commodity.Name)
            .Select(commodity => new CommodityResponse(
                commodity.Id,
                commodity.Code,
                commodity.Name,
                commodity.LocalName,
                commodity.Category.ToString(),
                commodity.DefaultUnit,
                commodity.Tier.ToString(),
                commodity.Note,
                commodity.PsaLabel,
                commodity.IsActive,
                commodity.Observations.Count,
                commodity.Observations.Min(observation => (DateOnly?)observation.Period),
                commodity.Observations.Max(observation => (DateOnly?)observation.Period)))
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyList<CommodityResponse>>.Success(commodities);
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/api/commodities", async (
                bool? includeInactive,
                IQueryHandler<Query, IReadOnlyList<CommodityResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                Result<IReadOnlyList<CommodityResponse>> result =
                    await handler.Handle(new Query(includeInactive ?? false), cancellationToken);

                return result.ToHttpResult();
            })
            .WithName("GetCommodities")
            .WithTags("Commodities")
            .AllowAnonymous()
            .Produces<IReadOnlyList<CommodityResponse>>();
}
