namespace PriceSense.Api.Features.Commodities.Shared;

/// <summary>
/// Shared by the list, create, and update slices. Lives in <c>Shared</c> because three sibling
/// slices use it; a response used by one slice stays in that slice.
/// </summary>
public sealed record CommodityResponse(
    int Id,
    string Code,
    string Name,
    string? LocalName,
    string Category,
    string DefaultUnit,
    string Tier,
    string? Note,
    string? PsaLabel,
    bool IsActive,
    int ObservationCount,
    DateOnly? EarliestPeriod,
    DateOnly? LatestPeriod);
