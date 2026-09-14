namespace PriceSense.Api.Domain;

/// <summary>
/// A published retail price for a commodity at <em>provincial</em> granularity.
/// </summary>
/// <remarks>
/// Deliberately a separate entity from <see cref="PriceObservation"/> rather than a flag on it.
/// <para>
/// The two are not the same kind of measurement. A <see cref="PriceObservation"/> is one municipality
/// in one month, locally collected; a benchmark is the whole province in one month, published by the
/// Philippine Statistics Authority. Storing them in one table with a discriminator would let a
/// forgotten <c>WHERE</c> clause silently mix provincial figures into a municipal series — and every
/// trend, volatility and anomaly figure downstream would be wrong in a way nothing would catch.
/// Separate tables make that mistake impossible rather than merely discouraged.
/// </para>
/// <para>
/// Benchmarks are never used to fill a gap in municipal data. They sit alongside it for comparison,
/// because a substituted figure would break the platform's rule that every number is reproducible
/// from the observations actually recorded.
/// </para>
/// </remarks>
public sealed class BenchmarkObservation
{
    private BenchmarkObservation()
    {
        Geography = string.Empty;
        Unit = string.Empty;
    }

    public long Id { get; private set; }

    public int CommodityId { get; private set; }

    public Commodity? Commodity { get; private set; }

    /// <summary>Observation month, pinned to day 1.</summary>
    public DateOnly Period { get; private set; }

    public decimal Price { get; private set; }

    public string Unit { get; private set; }

    /// <summary>The geography the figure covers, e.g. <c>Surigao del Sur</c>.</summary>
    public string Geography { get; private set; }

    /// <summary>The import that produced this row, for provenance.</summary>
    public Guid? DatasetImportId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    public static BenchmarkObservation Create(
        int commodityId,
        DateOnly period,
        decimal price,
        string unit,
        string geography,
        Guid? datasetImportId,
        DateTime utcNow)
    {
        if (price <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(price),
                price,
                "A published price must be greater than zero.");
        }

        return new BenchmarkObservation
        {
            CommodityId = commodityId,
            Period = PriceObservation.NormalizePeriod(period),
            Price = price,
            Unit = unit.Trim(),
            Geography = geography.Trim(),
            DatasetImportId = datasetImportId,
            CreatedAt = utcNow
        };
    }

    /// <summary>
    /// Applies a revised published figure. PSA revises earlier months as returns arrive, so a resync
    /// must be able to correct a stored value rather than only insert new ones.
    /// </summary>
    public void Revise(decimal price, Guid? datasetImportId, DateTime utcNow)
    {
        if (price <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(price),
                price,
                "A published price must be greater than zero.");
        }

        Price = price;
        DatasetImportId = datasetImportId ?? DatasetImportId;
        UpdatedAt = utcNow;
    }
}
