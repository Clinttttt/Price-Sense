using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Municipalities.GetAll;

public sealed record Query : IQuery<IReadOnlyList<Response>>;

public sealed record Response(
    int Id,
    string Code,
    string Name,
    string Slug,
    string PsgcCode,
    int Population,
    int Households,
    decimal LandAreaSqKm,
    decimal PopulationDensity,
    int Barangays,
    string IncomeClass,
    decimal PovertyIncidencePercent,
    decimal PovertyIncidenceLower90,
    decimal PovertyIncidenceUpper90,
    string CoastalWaters,
    string? EconomicProfile,
    int ObservationCount,
    DateOnly? EarliestPeriod,
    DateOnly? LatestPeriod);

internal sealed class Handler(AppDbContext dbContext) : IQueryHandler<Query, IReadOnlyList<Response>>
{
    public async Task<Result<IReadOnlyList<Response>>> Handle(Query query, CancellationToken cancellationToken)
    {
        // Coverage is returned with each municipality so the UI can disable a selection that has no
        // data rather than letting a user pick it and receive an empty chart.
        var rows = await dbContext.Municipalities
            .AsNoTracking()
            .OrderBy(municipality => municipality.Id)
            .Select(municipality => new
            {
                municipality.Id,
                municipality.Code,
                municipality.Name,
                municipality.Slug,
                municipality.PsgcCode,
                municipality.Population,
                municipality.Households,
                municipality.LandAreaSqKm,
                municipality.Barangays,
                municipality.IncomeClass,
                municipality.PovertyIncidencePercent,
                municipality.PovertyIncidenceLower90,
                municipality.PovertyIncidenceUpper90,
                municipality.CoastalWaters,
                municipality.EconomicProfile,
                ObservationCount = municipality.Observations.Count,
                EarliestPeriod = municipality.Observations.Min(observation => (DateOnly?)observation.Period),
                LatestPeriod = municipality.Observations.Max(observation => (DateOnly?)observation.Period)
            })
            .ToListAsync(cancellationToken);

        // Density is derived, so it is computed here rather than pushed into SQL.
        IReadOnlyList<Response> municipalities =
        [
            .. rows.Select(row => new Response(
                row.Id,
                row.Code,
                row.Name,
                row.Slug,
                row.PsgcCode,
                row.Population,
                row.Households,
                row.LandAreaSqKm,
                row.LandAreaSqKm == 0m
                    ? 0m
                    : Math.Round(row.Population / row.LandAreaSqKm, 1, MidpointRounding.AwayFromZero),
                row.Barangays,
                row.IncomeClass,
                row.PovertyIncidencePercent,
                row.PovertyIncidenceLower90,
                row.PovertyIncidenceUpper90,
                row.CoastalWaters,
                row.EconomicProfile,
                row.ObservationCount,
                row.EarliestPeriod,
                row.LatestPeriod))
        ];

        return Result<IReadOnlyList<Response>>.Success(municipalities);
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/api/municipalities", async (
                IQueryHandler<Query, IReadOnlyList<Response>> handler,
                CancellationToken cancellationToken) =>
            {
                Result<IReadOnlyList<Response>> result = await handler.Handle(new Query(), cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("GetMunicipalities")
            .WithTags("Municipalities")
            .AllowAnonymous()
            .Produces<IReadOnlyList<Response>>();
}
