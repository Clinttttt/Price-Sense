namespace PriceSense.Api.Features.Municipalities.GetProfile;

/// <summary>A point on an indexed series, where the base period is 100.</summary>
public sealed record IndexPoint(DateOnly Period, double Index, int CommodityCount);

/// <summary>
/// One commodity group's indexed movement.
/// </summary>
public sealed record CategoryMovement(
    string Category,
    int CommodityCount,
    double LatestIndex,
    double ChangePercent,
    IReadOnlyList<IndexPoint> Points);

/// <summary>Where this municipality sits against the other four for a single commodity.</summary>
public sealed record CommodityStanding(
    int CommodityId,
    string CommodityName,
    string? LocalName,
    string Category,
    string Unit,
    decimal Price,
    int Rank,
    int OfMunicipalities,
    double DeviationFromClusterPercent,
    decimal? ProvincialPrice,
    double? DeviationFromProvincePercent);

/// <summary>How many commodities fall in each band. Reported as a distribution, not an average.</summary>
public sealed record BandCount(string Band, int Count);

public sealed record Mover(
    int CommodityId,
    string CommodityName,
    string Unit,
    decimal FirstPrice,
    decimal LatestPrice,
    double ChangePercent);

public sealed record VolatileEntry(
    int CommodityId,
    string CommodityName,
    double VolatilityPercent,
    string VolatilityClass);

public sealed record PressureEntry(
    int CommodityId,
    string CommodityName,
    double Score,
    string Classification);

public sealed record AnomalyEntry(
    int CommodityId,
    string CommodityName,
    DateOnly Period,
    decimal PreviousPrice,
    decimal Price,
    double ChangePercent,
    string Severity);

public sealed record MunicipalityFacts(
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
    string? EconomicProfile);

public sealed record Coverage(
    int ObservationCount,
    int CommoditiesCovered,
    int CommoditiesWithBenchmark,
    DateOnly? FirstPeriod,
    DateOnly? LatestPeriod,
    int MonthsCovered);

/// <summary>
/// Where this municipality sits against the cluster and the province, counted across commodities.
/// </summary>
/// <remarks>
/// Counts rather than a single rank, because "cheapest for 14 of 52 commodities" is actionable and a
/// bare rank is not. A municipality can be cheapest on fish and dearest on rice, and one number would
/// hide that entirely.
/// </remarks>
public sealed record Standing(
    int CommoditiesCompared,
    int CheapestCount,
    int DearestCount,
    double AverageDeviationFromClusterPercent,
    int BenchmarkCompared,
    int AboveProvinceCount,
    int BelowProvinceCount,
    double? AverageDeviationFromProvincePercent);

public sealed record Response(
    MunicipalityFacts Municipality,
    Coverage Coverage,
    DateOnly? RangeFrom,
    DateOnly? RangeTo,

    /// <summary>Base period the index is anchored to. Every index series shares it.</summary>
    DateOnly? IndexBasePeriod,

    /// <summary>
    /// The headline movement: the latest index against the same month a year earlier.
    /// </summary>
    /// <remarks>
    /// A same-month comparison, because base-to-latest would compare different calendar months and
    /// seasonality would contaminate it. In this dataset the base is January and the latest month is
    /// August, and most commodities peak in January — so a base-to-latest figure reads as a fall while
    /// January-to-January and August-to-August both show a rise of about the same size. Quoting the
    /// twelve-month change is the standard way to avoid exactly that error.
    /// </remarks>
    double? ChangeLast12MonthsPercent,

    /// <summary>
    /// Index movement from the base period to the latest. Only meaningful when both fall in the same
    /// calendar month; the UI must state which months it spans.
    /// </summary>
    double? ChangeSinceBasePercent,

    /// <summary>This municipality's unweighted average commodity index.</summary>
    IReadOnlyList<IndexPoint> PriceLevel,

    /// <summary>The same measure across all five municipalities, for context.</summary>
    IReadOnlyList<IndexPoint> ClusterPriceLevel,

    /// <summary>The same measure computed from the published provincial series.</summary>
    IReadOnlyList<IndexPoint> ProvincialPriceLevel,

    IReadOnlyList<CategoryMovement> Categories,
    Standing Standing,
    IReadOnlyList<CommodityStanding> Standings,
    IReadOnlyList<BandCount> VolatilityDistribution,
    IReadOnlyList<BandCount> PressureDistribution,
    IReadOnlyList<Mover> LargestIncreases,
    IReadOnlyList<Mover> LargestDecreases,
    IReadOnlyList<VolatileEntry> MostVolatile,
    IReadOnlyList<PressureEntry> UnderStrongPressure,
    IReadOnlyList<AnomalyEntry> RecentAnomalies,

    /// <summary>
    /// Measures that could not be computed for this municipality and range, each with the reason.
    /// Stated rather than silently omitted.
    /// </summary>
    IReadOnlyList<string> Unavailable);
