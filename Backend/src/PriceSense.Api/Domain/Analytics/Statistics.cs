namespace PriceSense.Api.Domain.Analytics;

/// <summary>
/// Elementary statistics, written out rather than pulled from a package so every formula used by
/// the platform is inspectable in one place.
/// </summary>
public static class Statistics
{
    public static double Mean(IReadOnlyList<double> values)
    {
        if (values.Count == 0)
        {
            return 0d;
        }

        double sum = 0d;

        foreach (double value in values)
        {
            sum += value;
        }

        return sum / values.Count;
    }

    public static double Median(IReadOnlyList<double> values)
    {
        if (values.Count == 0)
        {
            return 0d;
        }

        double[] sorted = [.. values.Order()];
        int middle = sorted.Length / 2;

        return sorted.Length % 2 == 1
            ? sorted[middle]
            : (sorted[middle - 1] + sorted[middle]) / 2d;
    }

    /// <summary>
    /// Sample standard deviation, <c>n-1</c> denominator. Bessel's correction is the right choice
    /// here because a price history is a sample of an ongoing process, not a closed population.
    /// </summary>
    public static double SampleStandardDeviation(IReadOnlyList<double> values)
    {
        if (values.Count < 2)
        {
            return 0d;
        }

        double mean = Mean(values);
        double sumOfSquares = 0d;

        foreach (double value in values)
        {
            double deviation = value - mean;
            sumOfSquares += deviation * deviation;
        }

        return Math.Sqrt(sumOfSquares / (values.Count - 1));
    }

    /// <summary>
    /// Median absolute deviation: the median of absolute deviations from the median. Used instead of
    /// standard deviation for outlier detection, because an outlier inflates the standard deviation
    /// it is supposed to be measured against.
    /// </summary>
    public static double MedianAbsoluteDeviation(IReadOnlyList<double> values)
    {
        if (values.Count == 0)
        {
            return 0d;
        }

        double median = Median(values);
        double[] deviations = [.. values.Select(value => Math.Abs(value - median))];

        return Median(deviations);
    }

    /// <summary>
    /// Linear-interpolation percentile (the method used by <c>PERCENTILE.INC</c> and R type 7).
    /// </summary>
    /// <param name="percentile">0 to 100.</param>
    public static double Percentile(IReadOnlyList<double> values, double percentile)
    {
        if (values.Count == 0)
        {
            return 0d;
        }

        double[] sorted = [.. values.Order()];

        if (sorted.Length == 1)
        {
            return sorted[0];
        }

        double position = percentile / 100d * (sorted.Length - 1);
        int lowerIndex = (int)Math.Floor(position);
        int upperIndex = (int)Math.Ceiling(position);

        if (lowerIndex == upperIndex)
        {
            return sorted[lowerIndex];
        }

        double fraction = position - lowerIndex;

        return sorted[lowerIndex] + ((sorted[upperIndex] - sorted[lowerIndex]) * fraction);
    }

    public static (double Q1, double Q3) Quartiles(IReadOnlyList<double> values) =>
        (Percentile(values, 25d), Percentile(values, 75d));

    /// <summary>
    /// Percentage of observations at or below <paramref name="value"/>. This is what produces the
    /// concept's "higher than X% of recorded monthly prices" statement.
    /// </summary>
    public static double PercentileRank(IReadOnlyList<double> values, double value)
    {
        if (values.Count == 0)
        {
            return 0d;
        }

        int atOrBelow = values.Count(item => item <= value);

        return atOrBelow / (double)values.Count * 100d;
    }

    /// <summary>
    /// Ordinary-least-squares slope of <paramref name="values"/> against its own index, i.e. change
    /// in value per one step of the series.
    /// </summary>
    public static double OrdinaryLeastSquaresSlope(IReadOnlyList<double> values)
    {
        if (values.Count < 2)
        {
            return 0d;
        }

        double meanX = (values.Count - 1) / 2d;
        double meanY = Mean(values);
        double covariance = 0d;
        double varianceX = 0d;

        for (int i = 0; i < values.Count; i++)
        {
            double deviationX = i - meanX;
            covariance += deviationX * (values[i] - meanY);
            varianceX += deviationX * deviationX;
        }

        return varianceX == 0d ? 0d : covariance / varianceX;
    }

    /// <summary>OLS intercept matching <see cref="OrdinaryLeastSquaresSlope"/>.</summary>
    public static double OrdinaryLeastSquaresIntercept(IReadOnlyList<double> values)
    {
        if (values.Count == 0)
        {
            return 0d;
        }

        double meanX = (values.Count - 1) / 2d;

        return Mean(values) - (OrdinaryLeastSquaresSlope(values) * meanX);
    }

    /// <summary>Rounds to 2 decimals, half away from zero, for money at the response boundary.</summary>
    public static decimal RoundMoney(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>Rounds a statistic to <paramref name="decimals"/> places, or passes null through.</summary>
    public static double? Round(double? value, int decimals = 2) =>
        value is null ? null : Math.Round(value.Value, decimals, MidpointRounding.AwayFromZero);
}
