namespace PriceSense.Api.Domain.Analytics;

public enum ForecastMethod
{
    SimpleMovingAverage = 0,
    WeightedMovingAverage = 1,
    ExponentialSmoothing = 2,
    LinearTrend = 3
}

public sealed record ForecastPoint(
    DateOnly Period,
    decimal Projected,
    decimal? LowerBound,
    decimal? UpperBound);

public sealed record MethodAccuracy(
    ForecastMethod Method,
    string MethodName,
    int EvaluatedOrigins,
    double? MeanAbsoluteError,
    double? RootMeanSquaredError,
    double? MeanAbsolutePercentageError,
    bool IsSelected);

public sealed record ForecastResult(
    bool HasResult,
    int ObservationCount,
    int RequiredObservations,
    int Horizon,
    ForecastMethod? SelectedMethod,
    string? SelectedMethodName,
    double? ResidualStandardDeviation,
    IReadOnlyList<ForecastPoint> Points,
    IReadOnlyList<MethodAccuracy> Accuracy)
{
    public static ForecastResult Insufficient(int observationCount, int horizon) =>
        new(false, observationCount, AnalyticsGates.Forecast, horizon, null, null, null, [], []);
}

/// <summary>
/// Short-horizon statistical projection. Development plan section 3.9.
/// </summary>
/// <remarks>
/// Four transparent methods, and the one used is <em>earned</em> by a rolling one-step-ahead
/// backtest rather than chosen in advance. The full accuracy comparison is returned alongside the
/// projection, because a forecast without its historical error is a guess wearing a number.
/// <para>
/// Results are projections, never predictions. Callers must present them as such.
/// </para>
/// </remarks>
public static class Forecaster
{
    public const double SmoothingAlpha = 0.3d;

    /// <summary>z for a 95% interval, applied to the backtest residual standard deviation.</summary>
    public const double IntervalZScore = 1.96d;

    public const int MaxHorizon = 3;
    public const int MaxBacktestOrigins = 6;

    public static readonly IReadOnlyList<ForecastMethod> AllMethods =
    [
        ForecastMethod.SimpleMovingAverage,
        ForecastMethod.WeightedMovingAverage,
        ForecastMethod.ExponentialSmoothing,
        ForecastMethod.LinearTrend
    ];

    public static int MinimumObservations(ForecastMethod method) => method switch
    {
        ForecastMethod.SimpleMovingAverage => 3,
        ForecastMethod.WeightedMovingAverage => 3,
        ForecastMethod.ExponentialSmoothing => 4,
        ForecastMethod.LinearTrend => 6,
        _ => int.MaxValue
    };

    public static string Describe(ForecastMethod method) => method switch
    {
        ForecastMethod.SimpleMovingAverage => "3-month simple moving average",
        ForecastMethod.WeightedMovingAverage => "3-month weighted moving average (3:2:1)",
        ForecastMethod.ExponentialSmoothing => $"Exponential smoothing (alpha {SmoothingAlpha:0.0#})",
        ForecastMethod.LinearTrend => "Linear trend projection",
        _ => method.ToString()
    };

    public static ForecastResult Forecast(IEnumerable<PricePoint> observations, int horizon = 3)
    {
        horizon = Math.Clamp(horizon, 1, MaxHorizon);

        IReadOnlyList<PricePoint> points = SeriesMath.Normalize(observations);

        if (points.Count < AnalyticsGates.Forecast)
        {
            return ForecastResult.Insufficient(points.Count, horizon);
        }

        decimal[] prices = [.. points.Select(point => point.Price)];

        IReadOnlyList<MethodAccuracy> accuracy = Backtest(prices, out Dictionary<ForecastMethod, List<double>> residuals);

        MethodAccuracy? best = accuracy
            .Where(item => item is { EvaluatedOrigins: > 0, MeanAbsolutePercentageError: not null })
            .OrderBy(item => item.MeanAbsolutePercentageError)
            .ThenBy(item => item.RootMeanSquaredError)
            // Final tie-break on the enum value keeps selection deterministic when two methods
            // score identically, which happens on short flat series.
            .ThenBy(item => (int)item.Method)
            .FirstOrDefault();

        // If no method could be backtested, fall back to the simplest method that the data supports
        // rather than returning nothing.
        ForecastMethod selected = best?.Method
            ?? AllMethods.First(method => prices.Length >= MinimumObservations(method));

        double? residualStdDev = residuals.TryGetValue(selected, out List<double>? selectedResiduals) &&
                                 selectedResiduals.Count >= 2
            ? Statistics.SampleStandardDeviation(selectedResiduals)
            : null;

        decimal? margin = residualStdDev is null
            ? null
            : (decimal)(IntervalZScore * residualStdDev.Value);

        var projected = new List<ForecastPoint>(horizon);
        var working = new List<decimal>(prices);
        DateOnly latestPeriod = points[^1].Period;

        for (int step = 1; step <= horizon; step++)
        {
            decimal next = OneStepAhead(working, selected);
            working.Add(next);

            // The interval widens with the horizon: a three-month projection carries the
            // accumulated uncertainty of three steps, not one.
            decimal? stepMargin = margin is null ? null : margin.Value * (decimal)Math.Sqrt(step);

            projected.Add(new ForecastPoint(
                Period: latestPeriod.AddMonths(step),
                Projected: Statistics.RoundMoney(next),
                LowerBound: stepMargin is null ? null : Statistics.RoundMoney(Math.Max(0m, next - stepMargin.Value)),
                UpperBound: stepMargin is null ? null : Statistics.RoundMoney(next + stepMargin.Value)));
        }

        return new ForecastResult(
            HasResult: true,
            ObservationCount: points.Count,
            RequiredObservations: AnalyticsGates.Forecast,
            Horizon: horizon,
            SelectedMethod: selected,
            SelectedMethodName: Describe(selected),
            ResidualStandardDeviation: Statistics.Round(residualStdDev),
            Points: projected,
            Accuracy: [.. accuracy.Select(item => item with { IsSelected = item.Method == selected })]);
    }

    /// <summary>
    /// Rolling one-step-ahead backtest. Each origin trains only on data strictly before the month
    /// being predicted, so no method is scored on information it would not have had.
    /// </summary>
    private static IReadOnlyList<MethodAccuracy> Backtest(
        decimal[] prices,
        out Dictionary<ForecastMethod, List<double>> residualsByMethod)
    {
        int originCount = Math.Clamp(prices.Length / 3, 1, MaxBacktestOrigins);
        int firstOrigin = prices.Length - originCount;

        residualsByMethod = AllMethods.ToDictionary(method => method, _ => new List<double>());
        var percentageErrors = AllMethods.ToDictionary(method => method, _ => new List<double>());

        for (int index = firstOrigin; index < prices.Length; index++)
        {
            var training = new List<decimal>(prices[..index]);
            decimal actual = prices[index];

            foreach (ForecastMethod method in AllMethods)
            {
                if (training.Count < MinimumObservations(method))
                {
                    continue;
                }

                decimal predicted = OneStepAhead(training, method);
                double error = (double)(actual - predicted);

                residualsByMethod[method].Add(error);

                if (actual != 0m)
                {
                    percentageErrors[method].Add(Math.Abs(error / (double)actual) * 100d);
                }
            }
        }

        var accuracy = new List<MethodAccuracy>(AllMethods.Count);

        foreach (ForecastMethod method in AllMethods)
        {
            List<double> residuals = residualsByMethod[method];
            List<double> mape = percentageErrors[method];

            accuracy.Add(new MethodAccuracy(
                Method: method,
                MethodName: Describe(method),
                EvaluatedOrigins: residuals.Count,
                MeanAbsoluteError: residuals.Count == 0
                    ? null
                    : Statistics.Round(Statistics.Mean([.. residuals.Select(Math.Abs)])),
                RootMeanSquaredError: residuals.Count == 0
                    ? null
                    : Statistics.Round(Math.Sqrt(Statistics.Mean([.. residuals.Select(value => value * value)]))),
                MeanAbsolutePercentageError: mape.Count == 0
                    ? null
                    : Statistics.Round(Statistics.Mean(mape)),
                IsSelected: false));
        }

        return accuracy;
    }

    /// <summary>
    /// The single next value under one method. Backtesting and forecasting both call this, so a
    /// method can never be scored by one formula and applied by another.
    /// </summary>
    public static decimal OneStepAhead(IReadOnlyList<decimal> prices, ForecastMethod method)
    {
        int count = prices.Count;

        switch (method)
        {
            case ForecastMethod.SimpleMovingAverage:
            {
                int window = Math.Min(3, count);
                decimal sum = 0m;

                for (int i = count - window; i < count; i++)
                {
                    sum += prices[i];
                }

                return sum / window;
            }

            case ForecastMethod.WeightedMovingAverage:
            {
                if (count < 3)
                {
                    goto case ForecastMethod.SimpleMovingAverage;
                }

                return ((3m * prices[count - 1]) + (2m * prices[count - 2]) + prices[count - 3]) / 6m;
            }

            case ForecastMethod.ExponentialSmoothing:
            {
                decimal level = prices[0];
                var alpha = (decimal)SmoothingAlpha;

                for (int i = 1; i < count; i++)
                {
                    level = (alpha * prices[i]) + ((1m - alpha) * level);
                }

                return level;
            }

            case ForecastMethod.LinearTrend:
            {
                double[] values = [.. prices.Select(price => (double)price)];
                double slope = Statistics.OrdinaryLeastSquaresSlope(values);
                double intercept = Statistics.OrdinaryLeastSquaresIntercept(values);

                // x = count is the next index after the end of the fitted series.
                double projection = intercept + (slope * count);

                return (decimal)Math.Max(0d, projection);
            }

            default:
                throw new ArgumentOutOfRangeException(nameof(method), method, "Unknown forecast method.");
        }
    }
}
