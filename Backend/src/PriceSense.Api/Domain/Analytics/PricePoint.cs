namespace PriceSense.Api.Domain.Analytics;

/// <summary>One observed price in one month. <c>Period</c> is always the first of its month.</summary>
public readonly record struct PricePoint(DateOnly Period, decimal Price);

/// <summary>
/// A month-over-month percent change between two <em>consecutive calendar months</em>.
/// </summary>
/// <remarks>
/// Changes are never computed across a gap. Treating a March-to-June move as one month's change
/// would inflate volatility and manufacture anomalies, so a missing month simply produces no
/// return for that step and <see cref="SeriesMath.MonthOverMonthReturns"/> reports how many it found.
/// </remarks>
public readonly record struct PeriodReturn(
    DateOnly Period,
    decimal PreviousPrice,
    decimal Price,
    double ChangePercent);

/// <summary>
/// Minimum observation counts, from the development plan section 3. These are the single source of
/// truth: analytics read them, tests assert both sides of them, and the API reports them to the UI
/// so a gated panel can say exactly how much more data it needs.
/// </summary>
public static class AnalyticsGates
{
    public const int DescriptiveStatistics = 2;
    public const int TrendDirection = 3;

    /// <summary>Volatility needs 6 observations, i.e. 5 month-over-month returns.</summary>
    public const int Volatility = 6;
    public const int VolatilityReturns = Volatility - 1;

    /// <summary>
    /// Observations required for a seasonal index. Two full years: the centred 12-month moving
    /// average consumes six months at each end of the series, so 24 observations is the point at
    /// which every calendar month receives at least one detrended ratio.
    /// </summary>
    public const int Seasonality = 24;

    /// <summary>Detrended ratios a calendar month needs before it receives an index.</summary>
    public const int SeasonalityRatiosPerMonth = 1;

    public const int Anomalies = 8;
    public const int PricePressure = 2;
    public const int Forecast = 6;
    public const int PercentileInsight = 12;
}

/// <summary>
/// Series-shaped helpers used by more than one analytic. Pure and deterministic: no clock, no
/// randomness, no I/O.
/// </summary>
public static class SeriesMath
{
    /// <summary>
    /// Orders by period and collapses any duplicate period to its last value. Every analytic starts
    /// here so none of them has to assume the caller ordered the input.
    /// </summary>
    public static IReadOnlyList<PricePoint> Normalize(IEnumerable<PricePoint> points) =>
        points
            .GroupBy(point => point.Period)
            .Select(group => group.Last())
            .OrderBy(point => point.Period)
            .ToArray();

    /// <summary>
    /// Percent changes between consecutive calendar months only. Gaps are skipped, not bridged.
    /// </summary>
    public static IReadOnlyList<PeriodReturn> MonthOverMonthReturns(IReadOnlyList<PricePoint> points)
    {
        var returns = new List<PeriodReturn>(Math.Max(0, points.Count - 1));

        for (int i = 1; i < points.Count; i++)
        {
            PricePoint previous = points[i - 1];
            PricePoint current = points[i];

            if (previous.Period.AddMonths(1) != current.Period || previous.Price == 0m)
            {
                continue;
            }

            double change = (double)((current.Price - previous.Price) / previous.Price) * 100d;
            returns.Add(new PeriodReturn(current.Period, previous.Price, current.Price, change));
        }

        return returns;
    }

    /// <summary>Trailing mean of the last <paramref name="window"/> observations, or null.</summary>
    public static decimal? TrailingAverage(IReadOnlyList<PricePoint> points, int window)
    {
        if (points.Count < window || window <= 0)
        {
            return null;
        }

        decimal sum = 0m;

        for (int i = points.Count - window; i < points.Count; i++)
        {
            sum += points[i].Price;
        }

        return sum / window;
    }

    /// <summary>
    /// Percent difference of <paramref name="current"/> against <paramref name="baseline"/>.
    /// Null when the baseline is absent or zero, never a silently substituted comparison.
    /// </summary>
    public static double? PercentChange(decimal? baseline, decimal current)
    {
        if (baseline is null || baseline.Value == 0m)
        {
            return null;
        }

        return (double)((current - baseline.Value) / baseline.Value) * 100d;
    }
}
