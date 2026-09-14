namespace PriceSense.Api.Domain.Analytics;

public enum AnomalySeverity
{
    Moderate = 0,
    High = 1,
    Severe = 2
}

public sealed record PriceAnomaly(
    DateOnly Period,
    decimal PreviousPrice,
    decimal Price,
    double ChangePercent,
    double ModifiedZScore,
    AnomalySeverity Severity,
    bool IsIqrOutlier);

public sealed record AnomalyResult(
    bool HasResult,
    int ObservationCount,
    int ReturnCount,
    int RequiredObservations,
    double? MedianChangePercent,
    double? MedianAbsoluteDeviation,
    bool UsedStandardDeviationFallback,
    IReadOnlyList<PriceAnomaly> Anomalies)
{
    public static AnomalyResult Insufficient(int observationCount, int returnCount) =>
        new(false, observationCount, returnCount, AnalyticsGates.Anomalies, null, null, false, []);
}

/// <summary>
/// Flags month-over-month moves that differ from a commodity's own normal behaviour.
/// Development plan section 3.7.
/// </summary>
/// <remarks>
/// Uses the median/MAD modified Z-score rather than a mean/standard-deviation Z-score. With the
/// sample sizes available here, a single spike drags the mean towards itself and inflates the
/// standard deviation it would be measured against, so the classic Z-score systematically
/// under-detects exactly the case it exists for.
/// </remarks>
public static class AnomalyDetector
{
    /// <summary>Iglewicz-Hoaglin consistency constant for the modified Z-score.</summary>
    public const double MadScaleConstant = 0.6745d;

    public const double ModifiedZThreshold = 3.5d;
    public const double HighSeverityThreshold = 5.0d;
    public const double SevereSeverityThreshold = 8.0d;

    /// <summary>
    /// Minimum absolute move, in percentage points, before anything can be called an anomaly.
    /// </summary>
    /// <remarks>
    /// On a near-constant series the MAD approaches zero, which sends the Z-score of any move
    /// towards infinity. Without this floor, a 50-centavo change on a commodity that has sat at 50
    /// pesos for two years is reported as a severe anomaly — statistically defensible, practically
    /// useless, and it destroys trust in every other alert.
    /// </remarks>
    public const double MaterialityFloorPercent = 5.0d;

    public const double IqrFenceMultiplier = 1.5d;

    public static AnomalyResult Analyze(IEnumerable<PricePoint> observations)
    {
        IReadOnlyList<PricePoint> points = SeriesMath.Normalize(observations);
        IReadOnlyList<PeriodReturn> returns = SeriesMath.MonthOverMonthReturns(points);

        if (points.Count < AnalyticsGates.Anomalies || returns.Count < 2)
        {
            return AnomalyResult.Insufficient(points.Count, returns.Count);
        }

        double[] changes = [.. returns.Select(item => item.ChangePercent)];
        double median = Statistics.Median(changes);
        double mad = Statistics.MedianAbsoluteDeviation(changes);

        bool usedFallback = false;
        double scale = mad;

        if (scale == 0d)
        {
            // A perfectly regular series: fall back to the standard deviation so a genuine
            // step change is still detectable.
            scale = Statistics.SampleStandardDeviation(changes) / MadScaleConstant;
            usedFallback = true;
        }

        if (scale == 0d)
        {
            // Every change is identical, so nothing deviates from anything. Not an error.
            return new AnomalyResult(
                HasResult: true,
                ObservationCount: points.Count,
                ReturnCount: returns.Count,
                RequiredObservations: AnalyticsGates.Anomalies,
                MedianChangePercent: Statistics.Round(median),
                MedianAbsoluteDeviation: 0d,
                UsedStandardDeviationFallback: usedFallback,
                Anomalies: []);
        }

        (double q1, double q3) = Statistics.Quartiles(changes);
        double iqr = q3 - q1;
        double lowerFence = q1 - (IqrFenceMultiplier * iqr);
        double upperFence = q3 + (IqrFenceMultiplier * iqr);

        var anomalies = new List<PriceAnomaly>();

        foreach (PeriodReturn item in returns)
        {
            double modifiedZ = MadScaleConstant * (item.ChangePercent - median) / scale;
            double absoluteZ = Math.Abs(modifiedZ);

            if (absoluteZ < ModifiedZThreshold ||
                Math.Abs(item.ChangePercent) < MaterialityFloorPercent)
            {
                continue;
            }

            anomalies.Add(new PriceAnomaly(
                Period: item.Period,
                PreviousPrice: item.PreviousPrice,
                Price: item.Price,
                ChangePercent: Statistics.Round(item.ChangePercent) ?? 0d,
                ModifiedZScore: Statistics.Round(modifiedZ) ?? 0d,
                Severity: ClassifySeverity(absoluteZ),
                IsIqrOutlier: item.ChangePercent < lowerFence || item.ChangePercent > upperFence));
        }

        return new AnomalyResult(
            HasResult: true,
            ObservationCount: points.Count,
            ReturnCount: returns.Count,
            RequiredObservations: AnalyticsGates.Anomalies,
            MedianChangePercent: Statistics.Round(median),
            MedianAbsoluteDeviation: Statistics.Round(mad),
            UsedStandardDeviationFallback: usedFallback,
            Anomalies: anomalies);
    }

    public static AnomalySeverity ClassifySeverity(double absoluteModifiedZ) =>
        absoluteModifiedZ switch
        {
            >= SevereSeverityThreshold => AnomalySeverity.Severe,
            >= HighSeverityThreshold => AnomalySeverity.High,
            _ => AnomalySeverity.Moderate
        };
}
