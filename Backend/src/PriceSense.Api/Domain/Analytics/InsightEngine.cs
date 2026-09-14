using System.Globalization;

namespace PriceSense.Api.Domain.Analytics;

public enum InsightSeverity
{
    Info = 0,
    Watch = 1,
    Alert = 2
}

/// <summary>
/// A single generated statement. <see cref="Evidence"/> carries the named figures the sentence was
/// built from, so any claim on screen can be traced back to the numbers behind it.
/// </summary>
public sealed record Insight(
    string Code,
    InsightSeverity Severity,
    string Title,
    string Detail,
    IReadOnlyDictionary<string, string> Evidence);

/// <summary>
/// Turns computed statistics into explainable statements using fixed rules.
/// Development plan section 3.10.
/// </summary>
/// <remarks>
/// Every sentence comes from a rule and a threshold, so the same data always produces the same
/// wording. Nothing here is generated text; there is no model in this path and there must not be.
/// </remarks>
public static class InsightEngine
{
    public const int ConsecutiveRunLength = 3;
    public const double MultiYearAverageThresholdPercent = 5d;
    public const double SeasonalPeakAheadIndex = 105d;

    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static IReadOnlyList<Insight> Generate(
        IEnumerable<PricePoint> observations,
        TrendStatistics? trend,
        VolatilityResult volatility,
        SeasonalityResult seasonality,
        AnomalyResult anomalies,
        PricePressureResult pressure)
    {
        if (trend is null)
        {
            return [];
        }

        IReadOnlyList<PricePoint> points = SeriesMath.Normalize(observations);
        IReadOnlyList<PeriodReturn> returns = SeriesMath.MonthOverMonthReturns(points);

        var insights = new List<Insight>();

        AddConsecutiveRun(insights, returns);
        AddPeriodExtremes(insights, trend);
        AddMultiYearComparison(insights, trend);
        AddPercentilePosition(insights, trend);
        AddSeasonalOutlook(insights, trend, seasonality);
        AddLatestAnomaly(insights, trend, anomalies);
        AddVolatility(insights, volatility);
        AddSustainedPressure(insights, pressure);

        return [.. insights.OrderByDescending(insight => insight.Severity)];
    }

    private static void AddConsecutiveRun(List<Insight> insights, IReadOnlyList<PeriodReturn> returns)
    {
        if (returns.Count == 0)
        {
            return;
        }

        int rising = CountTrailing(returns, change => change > 0d);
        int falling = CountTrailing(returns, change => change < 0d);

        if (rising >= ConsecutiveRunLength)
        {
            IReadOnlyList<PeriodReturn> run = [.. returns.Skip(returns.Count - rising)];
            double total = TotalChange(run);

            insights.Add(new Insight(
                Code: "consecutive_increase",
                Severity: InsightSeverity.Watch,
                Title: $"{rising} consecutive monthly increases",
                Detail: $"The price has risen every month since {Month(run[0].Period)}, " +
                        $"a cumulative increase of {total.ToString("0.0", Invariant)}%.",
                Evidence: new Dictionary<string, string>
                {
                    ["consecutiveMonths"] = rising.ToString(Invariant),
                    ["runStart"] = Month(run[0].Period),
                    ["cumulativeChangePercent"] = total.ToString("0.00", Invariant)
                }));
        }
        else if (falling >= ConsecutiveRunLength)
        {
            IReadOnlyList<PeriodReturn> run = [.. returns.Skip(returns.Count - falling)];
            double total = TotalChange(run);

            insights.Add(new Insight(
                Code: "consecutive_decrease",
                Severity: InsightSeverity.Info,
                Title: $"{falling} consecutive monthly decreases",
                Detail: $"The price has fallen every month since {Month(run[0].Period)}, " +
                        $"a cumulative decrease of {Math.Abs(total).ToString("0.0", Invariant)}%.",
                Evidence: new Dictionary<string, string>
                {
                    ["consecutiveMonths"] = falling.ToString(Invariant),
                    ["runStart"] = Month(run[0].Period),
                    ["cumulativeChangePercent"] = total.ToString("0.00", Invariant)
                }));
        }
    }

    private static void AddPeriodExtremes(List<Insight> insights, TrendStatistics trend)
    {
        if (trend.ObservationCount < 3)
        {
            return;
        }

        if (trend.LatestPrice == trend.MaximumPrice)
        {
            insights.Add(new Insight(
                Code: "new_period_high",
                Severity: InsightSeverity.Alert,
                Title: "Highest price in the selected period",
                Detail: $"At {Money(trend.LatestPrice)}, {Month(trend.LatestPeriod)} is the highest " +
                        $"recorded month across the {trend.ObservationCount} observations in range.",
                Evidence: Extremes(trend)));
        }
        else if (trend.LatestPrice == trend.MinimumPrice)
        {
            insights.Add(new Insight(
                Code: "new_period_low",
                Severity: InsightSeverity.Info,
                Title: "Lowest price in the selected period",
                Detail: $"At {Money(trend.LatestPrice)}, {Month(trend.LatestPeriod)} is the lowest " +
                        $"recorded month across the {trend.ObservationCount} observations in range.",
                Evidence: Extremes(trend)));
        }
    }

    private static void AddMultiYearComparison(List<Insight> insights, TrendStatistics trend)
    {
        double? difference = SeriesMath.PercentChange(trend.AveragePrice, trend.LatestPrice);

        if (difference is null || Math.Abs(difference.Value) <= MultiYearAverageThresholdPercent)
        {
            return;
        }

        bool above = difference.Value > 0d;

        insights.Add(new Insight(
            Code: above ? "above_multi_year_average" : "below_multi_year_average",
            Severity: above ? InsightSeverity.Watch : InsightSeverity.Info,
            Title: above ? "Above its historical average" : "Below its historical average",
            Detail: $"The current price of {Money(trend.LatestPrice)} is " +
                    $"{Math.Abs(difference.Value).ToString("0.0", Invariant)}% " +
                    $"{(above ? "above" : "below")} the {Money(trend.AveragePrice)} average " +
                    $"for {Month(trend.FirstPeriod)} to {Month(trend.LatestPeriod)}.",
            Evidence: new Dictionary<string, string>
            {
                ["latestPrice"] = Money(trend.LatestPrice),
                ["averagePrice"] = Money(trend.AveragePrice),
                ["differencePercent"] = difference.Value.ToString("0.00", Invariant),
                ["coverage"] = $"{Month(trend.FirstPeriod)} – {Month(trend.LatestPeriod)}"
            }));
    }

    private static void AddPercentilePosition(List<Insight> insights, TrendStatistics trend)
    {
        if (trend.ObservationCount < AnalyticsGates.PercentileInsight)
        {
            return;
        }

        insights.Add(new Insight(
            Code: "percentile_position",
            Severity: InsightSeverity.Info,
            Title: "Position within its own history",
            Detail: $"The current price is at or above {trend.PercentileRank.ToString("0.#", Invariant)}% " +
                    $"of the {trend.ObservationCount} recorded monthly prices in the selected period.",
            Evidence: new Dictionary<string, string>
            {
                ["percentileRank"] = trend.PercentileRank.ToString("0.0", Invariant),
                ["observationCount"] = trend.ObservationCount.ToString(Invariant)
            }));
    }

    private static void AddSeasonalOutlook(
        List<Insight> insights,
        TrendStatistics trend,
        SeasonalityResult seasonality)
    {
        if (!seasonality.HasResult)
        {
            return;
        }

        DateOnly nextPeriod = trend.LatestPeriod.AddMonths(1);
        double? index = SeasonalityAnalyzer.IndexFor(seasonality, nextPeriod.Month);

        if (index is null || index.Value < SeasonalPeakAheadIndex)
        {
            return;
        }

        insights.Add(new Insight(
            Code: "seasonal_peak_ahead",
            Severity: InsightSeverity.Watch,
            Title: $"{SeasonalityAnalyzer.MonthName(nextPeriod.Month)} is historically a high month",
            Detail: $"Across {seasonality.QualifyingYears} years of records, " +
                    $"{SeasonalityAnalyzer.MonthName(nextPeriod.Month)} has averaged " +
                    $"{(index.Value - 100d).ToString("0.0", Invariant)}% above its year's typical level.",
            Evidence: new Dictionary<string, string>
            {
                ["month"] = SeasonalityAnalyzer.MonthName(nextPeriod.Month),
                ["seasonalIndex"] = index.Value.ToString("0.0", Invariant),
                ["qualifyingYears"] = seasonality.QualifyingYears.ToString(Invariant)
            }));
    }

    private static void AddLatestAnomaly(
        List<Insight> insights,
        TrendStatistics trend,
        AnomalyResult anomalies)
    {
        PriceAnomaly? latest = anomalies.Anomalies
            .FirstOrDefault(anomaly => anomaly.Period == trend.LatestPeriod);

        if (latest is null)
        {
            return;
        }

        string direction = latest.ChangePercent > 0d ? "increase" : "decrease";

        insights.Add(new Insight(
            Code: "anomaly_detected",
            Severity: InsightSeverity.Alert,
            Title: $"{latest.Severity} abnormal price movement",
            Detail: $"{Month(latest.Period)} shows a " +
                    $"{Math.Abs(latest.ChangePercent).ToString("0.0", Invariant)}% {direction} " +
                    $"from {Money(latest.PreviousPrice)} to {Money(latest.Price)}, " +
                    $"which is well outside this commodity's normal month-to-month movement " +
                    $"(modified Z-score {latest.ModifiedZScore.ToString("0.0", Invariant)}).",
            Evidence: new Dictionary<string, string>
            {
                ["period"] = Month(latest.Period),
                ["previousPrice"] = Money(latest.PreviousPrice),
                ["price"] = Money(latest.Price),
                ["changePercent"] = latest.ChangePercent.ToString("0.00", Invariant),
                ["modifiedZScore"] = latest.ModifiedZScore.ToString("0.00", Invariant),
                ["threshold"] = AnomalyDetector.ModifiedZThreshold.ToString("0.0", Invariant)
            }));
    }

    private static void AddVolatility(List<Insight> insights, VolatilityResult volatility)
    {
        if (!volatility.HasResult ||
            volatility.Class is not (VolatilityClass.High or VolatilityClass.VeryHigh))
        {
            return;
        }

        insights.Add(new Insight(
            Code: "high_volatility",
            Severity: InsightSeverity.Watch,
            Title: $"{Label(volatility.Class.Value)} volatility",
            Detail: $"Month-to-month changes have a standard deviation of " +
                    $"{volatility.MonthlyReturnStdDevPercent?.ToString("0.0", Invariant)}% " +
                    $"across {volatility.ReturnCount} monthly changes, so prices for this " +
                    $"commodity have historically been unstable.",
            Evidence: new Dictionary<string, string>
            {
                ["volatilityClass"] = Label(volatility.Class.Value),
                ["monthlyReturnStdDevPercent"] = volatility.MonthlyReturnStdDevPercent?.ToString("0.00", Invariant) ?? "-",
                ["bands"] = VolatilityAnalyzer.DescribeBands()
            }));
    }

    private static void AddSustainedPressure(List<Insight> insights, PricePressureResult pressure)
    {
        if (!pressure.HasResult || pressure.Classification != PressureClassification.StrongUpward)
        {
            return;
        }

        string contributors = string.Join(
            ", ",
            pressure.Components
                .Where(component => component is { IsAvailable: true, Normalized: > 0.2d })
                .Select(component => component.Label.ToLowerInvariant()));

        insights.Add(new Insight(
            Code: "sustained_pressure",
            Severity: InsightSeverity.Alert,
            Title: "Strong upward price pressure",
            Detail: $"The combined pressure score is " +
                    $"{pressure.Score?.ToString("0.0", Invariant)} out of 100" +
                    (contributors.Length == 0 ? "." : $", driven mainly by {contributors}."),
            Evidence: new Dictionary<string, string>
            {
                ["score"] = pressure.Score?.ToString("0.0", Invariant) ?? "-",
                ["classification"] = "Strong Upward Pressure",
                ["threshold"] = PricePressureAnalyzer.ModerateUpperBound.ToString("0", Invariant)
            }));
    }

    private static int CountTrailing(IReadOnlyList<PeriodReturn> returns, Func<double, bool> predicate)
    {
        int count = 0;

        for (int i = returns.Count - 1; i >= 0; i--)
        {
            if (!predicate(returns[i].ChangePercent))
            {
                break;
            }

            count++;
        }

        return count;
    }

    private static double TotalChange(IReadOnlyList<PeriodReturn> run)
    {
        if (run.Count == 0 || run[0].PreviousPrice == 0m)
        {
            return 0d;
        }

        return (double)((run[^1].Price - run[0].PreviousPrice) / run[0].PreviousPrice) * 100d;
    }

    private static Dictionary<string, string> Extremes(TrendStatistics trend) => new()
    {
        ["latestPrice"] = Money(trend.LatestPrice),
        ["minimumPrice"] = Money(trend.MinimumPrice),
        ["minimumPeriod"] = Month(trend.MinimumPeriod),
        ["maximumPrice"] = Money(trend.MaximumPrice),
        ["maximumPeriod"] = Month(trend.MaximumPeriod),
        ["observationCount"] = trend.ObservationCount.ToString(Invariant)
    };

    private static string Label(VolatilityClass value) =>
        value == VolatilityClass.VeryHigh ? "Very high" : value.ToString();

    private static string Month(DateOnly period) => period.ToString("MMMM yyyy", Invariant);

    private static string Money(decimal value) => value.ToString("₱#,##0.00", Invariant);
}
