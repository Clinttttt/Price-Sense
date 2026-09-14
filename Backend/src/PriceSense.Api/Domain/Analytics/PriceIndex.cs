namespace PriceSense.Api.Domain.Analytics;

/// <summary>One period of an unweighted average commodity index.</summary>
public readonly record struct IndexValue(DateOnly Period, double Index, int CommodityCount);

/// <summary>
/// An unweighted average commodity price index.
/// </summary>
/// <remarks>
/// <para>
/// Each commodity is indexed to its own price in the base period, then those relative values are
/// averaged. So an index of 123 reads as "the average monitored commodity costs 23% more than in the
/// base month".
/// </para>
/// <para>
/// <strong>This is deliberately not a consumer price index.</strong> A CPI weights each item by its
/// share of household consumption, and no consumption basket is published for these municipalities.
/// Inventing weights would produce a figure that looks official and cannot be reproduced from the
/// stored observations, so the average is left unweighted and every caller is expected to label it as
/// such.
/// </para>
/// <para>
/// Averaging <em>relatives</em> rather than prices is what makes the figure meaningful: a mean of raw
/// prices would be dominated by whichever commodity happens to be expensive per unit, so a ₱500 shrimp
/// would swamp a ₱8 egg and the index would track shrimp alone.
/// </para>
/// </remarks>
public static class PriceIndex
{
    /// <summary>Commodities needed before an index is published.</summary>
    public const int MinimumCommodities = 3;

    /// <summary>
    /// Builds the index from per-commodity series.
    /// </summary>
    /// <param name="seriesByCommodity">
    /// One ascending series per commodity. A commodity contributes to a period only if it has a price
    /// in both that period and the base period, so the basket cannot silently change composition
    /// mid-series.
    /// </param>
    public static IReadOnlyList<IndexValue> Build(
        IReadOnlyDictionary<int, IReadOnlyList<PricePoint>> seriesByCommodity)
    {
        if (seriesByCommodity.Count == 0)
        {
            return [];
        }

        // The base is the earliest period for which enough commodities have a price. Choosing the
        // earliest period overall would let one early-reporting commodity define the base and drop
        // every other commodity out of the index.
        var byPeriod = new SortedDictionary<DateOnly, Dictionary<int, decimal>>();

        foreach ((int commodityId, IReadOnlyList<PricePoint> series) in seriesByCommodity)
        {
            foreach (PricePoint point in series)
            {
                if (!byPeriod.TryGetValue(point.Period, out Dictionary<int, decimal>? prices))
                {
                    prices = [];
                    byPeriod[point.Period] = prices;
                }

                prices[commodityId] = point.Price;
            }
        }

        DateOnly? basePeriod = byPeriod
            .Where(entry => entry.Value.Count >= MinimumCommodities)
            .Select(entry => (DateOnly?)entry.Key)
            .FirstOrDefault();

        if (basePeriod is null)
        {
            return [];
        }

        Dictionary<int, decimal> baseline = byPeriod[basePeriod.Value];
        var values = new List<IndexValue>(byPeriod.Count);

        foreach ((DateOnly period, Dictionary<int, decimal> prices) in byPeriod)
        {
            double sum = 0d;
            var counted = 0;

            foreach ((int commodityId, decimal price) in prices)
            {
                // Only commodities present in the base period contribute, so the index is always a
                // like-for-like comparison against the same set.
                if (!baseline.TryGetValue(commodityId, out decimal basePrice) || basePrice <= 0m)
                {
                    continue;
                }

                sum += (double)(price / basePrice) * 100d;
                counted++;
            }

            if (counted < MinimumCommodities)
            {
                continue;
            }

            values.Add(new IndexValue(
                period,
                Math.Round(sum / counted, 2, MidpointRounding.AwayFromZero),
                counted));
        }

        return values;
    }

    /// <summary>The base period the index would be anchored to, or null when there is too little data.</summary>
    public static DateOnly? BasePeriodOf(IReadOnlyList<IndexValue> index) =>
        index.Count == 0 ? null : index[0].Period;

    /// <summary>Percent change between the first and last index values.</summary>
    public static double? TotalChangePercent(IReadOnlyList<IndexValue> index)
    {
        if (index.Count < 2 || index[0].Index == 0d)
        {
            return null;
        }

        return Statistics.Round((index[^1].Index - index[0].Index) / index[0].Index * 100d);
    }

    /// <summary>
    /// Change from the latest index value to the same calendar month a year earlier.
    /// </summary>
    /// <remarks>
    /// The figure to quote as a headline. Comparing the base period to the latest one compares two
    /// different calendar months, so a seasonal commodity set makes that number meaningless — it can
    /// read as a fall during a sustained rise purely because the base month is a seasonal peak. A
    /// same-month comparison cancels the seasonal component instead of hoping it is small.
    /// </remarks>
    public static double? YearOnYearChangePercent(IReadOnlyList<IndexValue> index)
    {
        if (index.Count == 0)
        {
            return null;
        }

        IndexValue latest = index[^1];
        DateOnly ayearEarlier = latest.Period.AddYears(-1);

        foreach (IndexValue value in index)
        {
            if (value.Period == ayearEarlier && value.Index != 0d)
            {
                return Statistics.Round((latest.Index - value.Index) / value.Index * 100d);
            }
        }

        // No figure for the same month last year: reported as absent rather than substituted with a
        // nearby month, which would reintroduce the seasonal error this exists to avoid.
        return null;
    }
}
