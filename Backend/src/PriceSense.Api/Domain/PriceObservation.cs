namespace PriceSense.Api.Domain;

/// <summary>
/// One observed price for one commodity in one municipality in one month.
/// <para>
/// <see cref="Period"/> is always pinned to the first day of its month. Every analytic depends on
/// that invariant to align series, so normalisation happens here rather than being repeated —
/// and eventually forgotten — at each call site.
/// </para>
/// </summary>
public sealed class PriceObservation
{
    private PriceObservation() => Unit = string.Empty;

    public long Id { get; private set; }

    public int CommodityId { get; private set; }

    public Commodity? Commodity { get; private set; }

    public int MunicipalityId { get; private set; }

    public Municipality? Municipality { get; private set; }

    /// <summary>Observation month, pinned to day 1.</summary>
    public DateOnly Period { get; private set; }

    public decimal Price { get; private set; }

    public string Unit { get; private set; }

    /// <summary>The import that produced this row. Null for rows entered manually.</summary>
    public Guid? DatasetImportId { get; private set; }

    public DatasetImport? DatasetImport { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    public static PriceObservation Create(
        int commodityId,
        int municipalityId,
        DateOnly period,
        decimal price,
        string unit,
        Guid? datasetImportId,
        DateTime utcNow)
    {
        if (price <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(price),
                price,
                "An observed price must be greater than zero.");
        }

        return new PriceObservation
        {
            CommodityId = commodityId,
            MunicipalityId = municipalityId,
            Period = NormalizePeriod(period),
            Price = price,
            Unit = unit.Trim(),
            DatasetImportId = datasetImportId,
            CreatedAt = utcNow
        };
    }

    /// <summary>
    /// Corrects an existing observation. Used both by manual edits and by an import running in
    /// overwrite mode against revised source data.
    /// </summary>
    public void Revise(decimal price, string unit, Guid? datasetImportId, DateTime utcNow)
    {
        if (price <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(price),
                price,
                "An observed price must be greater than zero.");
        }

        Price = price;
        Unit = unit.Trim();
        DatasetImportId = datasetImportId ?? DatasetImportId;
        UpdatedAt = utcNow;
    }

    /// <summary>Pins any date to the first day of its month.</summary>
    public static DateOnly NormalizePeriod(DateOnly period) => new(period.Year, period.Month, 1);
}
