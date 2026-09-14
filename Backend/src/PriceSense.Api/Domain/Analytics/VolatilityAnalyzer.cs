namespace PriceSense.Api.Domain.Analytics;

public enum VolatilityClass
{
    Low = 0,
    Moderate = 1,
    High = 2,
    VeryHigh = 3
}

public sealed record VolatilityResult(
    bool HasResult,
    int ObservationCount,
    int ReturnCount,
    int RequiredObservations,
    double? MonthlyReturnStdDevPercent,
    double? MeanAbsoluteMonthlyChangePercent,
    double? LargestMonthlyIncreasePercent,
    double? LargestMonthlyDecreasePercent,
    VolatilityClass? Class)
{
    public static VolatilityResult Insufficient(int observationCount, int returnCount) =>
        new(false, observationCount, returnCount, AnalyticsGates.Volatility, null, null, null, null, null);
}

/// <summary>
/// How aggressively a price moves. Development plan section 3.5.
/// </summary>
/// <remarks>
/// Measured on month-over-month percent changes rather than on price levels. Standard deviation of
/// levels is denominated in pesos, so it would rank a 200-peso commodity as more volatile than a
/// 50-peso one at identical instability — which is the wrong answer to the question being asked.
/// </remarks>
public static class VolatilityAnalyzer
{
    /// <summary>Published band edges, in percentage points of monthly change.</summary>
    public const double LowUpperBound = 2.0d;
    public const double ModerateUpperBound = 5.0d;
    public const double HighUpperBound = 10.0d;

    public static VolatilityResult Analyze(IEnumerable<PricePoint> observations)
    {
        IReadOnlyList<PricePoint> points = SeriesMath.Normalize(observations);
        IReadOnlyList<PeriodReturn> returns = SeriesMath.MonthOverMonthReturns(points);

        if (points.Count < AnalyticsGates.Volatility || returns.Count < AnalyticsGates.VolatilityReturns)
        {
            return VolatilityResult.Insufficient(points.Count, returns.Count);
        }

        double[] changes = [.. returns.Select(item => item.ChangePercent)];
        double stdDev = Statistics.SampleStandardDeviation(changes);

        return new VolatilityResult(
            HasResult: true,
            ObservationCount: points.Count,
            ReturnCount: returns.Count,
            RequiredObservations: AnalyticsGates.Volatility,
            MonthlyReturnStdDevPercent: Statistics.Round(stdDev),
            MeanAbsoluteMonthlyChangePercent: Statistics.Round(Statistics.Mean([.. changes.Select(Math.Abs)])),
            LargestMonthlyIncreasePercent: Statistics.Round(changes.Max()),
            LargestMonthlyDecreasePercent: Statistics.Round(changes.Min()),
            Class: Classify(stdDev));
    }

    public static VolatilityClass Classify(double monthlyReturnStdDevPercent) =>
        monthlyReturnStdDevPercent switch
        {
            < LowUpperBound => VolatilityClass.Low,
            < ModerateUpperBound => VolatilityClass.Moderate,
            < HighUpperBound => VolatilityClass.High,
            _ => VolatilityClass.VeryHigh
        };

    /// <summary>The band definition, for display next to a classification.</summary>
    public static string DescribeBands() =>
        $"Standard deviation of month-over-month change: " +
        $"Low below {LowUpperBound:0.#}%, " +
        $"Moderate below {ModerateUpperBound:0.#}%, " +
        $"High below {HighUpperBound:0.#}%, " +
        $"Very High at or above {HighUpperBound:0.#}%.";
}
