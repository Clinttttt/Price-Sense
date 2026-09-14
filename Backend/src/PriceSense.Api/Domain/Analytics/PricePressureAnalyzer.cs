namespace PriceSense.Api.Domain.Analytics;

public enum PressureClassification
{
    Declining = 0,
    Stable = 1,
    ModerateUpward = 2,
    StrongUpward = 3
}

/// <summary>
/// One contributing measure. Both the raw value and the normalised value are exposed so a user can
/// see why a classification came out the way it did.
/// </summary>
public sealed record PressureComponent(
    string Key,
    string Label,
    string Explanation,
    double? RawValue,
    string RawUnit,
    double? Normalized,
    double Weight,
    bool IsAvailable);

public sealed record PricePressureResult(
    bool HasResult,
    int ObservationCount,
    int RequiredObservations,
    double? Score,
    PressureClassification? Classification,
    IReadOnlyList<PressureComponent> Components)
{
    public IReadOnlyList<string> UnavailableComponents =>
        [.. Components.Where(component => !component.IsAvailable).Select(component => component.Label)];

    public static PricePressureResult Insufficient(int observationCount, IReadOnlyList<PressureComponent> components) =>
        new(false, observationCount, AnalyticsGates.PricePressure, null, null, components);
}

/// <summary>
/// Combines recent trend, year-over-year change, rolling average, volatility, and seasonality into a
/// directional classification. Development plan section 3.8.
/// </summary>
/// <remarks>
/// Deliberately a weighted rubric with every input published, not a hidden score. The concept is
/// explicit that the contributing metrics must stay visible, and a number a user cannot interrogate
/// is a number they are right not to trust.
/// </remarks>
public static class PricePressureAnalyzer
{
    public const double MonthOverMonthWeight = 30d;
    public const double MomentumWeight = 25d;
    public const double YearOverYearWeight = 25d;
    public const double SeasonalWeight = 10d;
    public const double VolatilityWeight = 10d;

    // Divisors that map a raw percentage onto -1..1. Each is roughly the move that should count as
    // "fully in that direction" for its measure.
    private const double MonthOverMonthFullScale = 5d;
    private const double MomentumFullScale = 5d;
    private const double YearOverYearFullScale = 12d;
    private const double SeasonalFullScale = 10d;
    private const double VolatilityFullScale = 10d;

    public const double DecliningUpperBound = -10d;
    public const double StableUpperBound = 10d;
    public const double ModerateUpperBound = 35d;

    public static PricePressureResult Analyze(
        IEnumerable<PricePoint> observations,
        TrendStatistics? trend = null,
        VolatilityResult? volatility = null,
        SeasonalityResult? seasonality = null)
    {
        IReadOnlyList<PricePoint> points = SeriesMath.Normalize(observations);

        trend ??= TrendAnalyzer.Analyze(points);
        volatility ??= VolatilityAnalyzer.Analyze(points);
        seasonality ??= SeasonalityAnalyzer.Analyze(points);

        double? momentum = null;

        if (trend?.RollingAverage3 is { } rolling3 && rolling3 != 0m)
        {
            momentum = ((double)(trend.LatestPrice / rolling3) - 1d) * 100d;
        }

        double? seasonalExpectation = null;

        if (trend is not null)
        {
            int nextMonth = trend.LatestPeriod.AddMonths(1).Month;
            double? index = SeasonalityAnalyzer.IndexFor(seasonality, nextMonth);

            if (index is not null)
            {
                seasonalExpectation = index.Value - 100d;
            }
        }

        var components = new List<PressureComponent>
        {
            Component(
                "month_over_month",
                "Month-over-month change",
                "How the latest month compares with the month before it.",
                trend?.MonthOverMonthPercent,
                "%",
                MonthOverMonthFullScale,
                MonthOverMonthWeight,
                allowNegative: true),

            Component(
                "momentum",
                "3-month momentum",
                "How far the latest price sits above or below its own 3-month average.",
                momentum,
                "%",
                MomentumFullScale,
                MomentumWeight,
                allowNegative: true),

            Component(
                "year_over_year",
                "Year-over-year change",
                "How the latest month compares with the same month last year.",
                trend?.YearOverYearPercent,
                "%",
                YearOverYearFullScale,
                YearOverYearWeight,
                allowNegative: true),

            Component(
                "seasonal",
                "Seasonal expectation",
                "Whether the coming month is historically above or below its year's typical level.",
                seasonalExpectation,
                "index points",
                SeasonalFullScale,
                SeasonalWeight,
                allowNegative: true),

            Component(
                "volatility",
                "Volatility amplifier",
                "Unstable prices are more likely to keep moving, so instability adds upward risk.",
                volatility.HasResult ? volatility.MonthlyReturnStdDevPercent : null,
                "%",
                VolatilityFullScale,
                VolatilityWeight,
                allowNegative: false)
        };

        if (points.Count < AnalyticsGates.PricePressure ||
            !components.Any(component => component is { IsAvailable: true, Key: "month_over_month" }))
        {
            return PricePressureResult.Insufficient(points.Count, components);
        }

        // Renormalise over available components only. Treating a missing component as zero would
        // quietly drag every short series towards Stable.
        double weightedSum = 0d;
        double availableWeight = 0d;

        foreach (PressureComponent component in components.Where(component => component.IsAvailable))
        {
            weightedSum += component.Weight * component.Normalized!.Value;
            availableWeight += component.Weight;
        }

        double score = availableWeight == 0d ? 0d : weightedSum / availableWeight * 100d;

        return new PricePressureResult(
            HasResult: true,
            ObservationCount: points.Count,
            RequiredObservations: AnalyticsGates.PricePressure,
            Score: Statistics.Round(score, 1),
            Classification: Classify(score),
            Components: components);
    }

    public static PressureClassification Classify(double score) => score switch
    {
        < DecliningUpperBound => PressureClassification.Declining,
        <= StableUpperBound => PressureClassification.Stable,
        <= ModerateUpperBound => PressureClassification.ModerateUpward,
        _ => PressureClassification.StrongUpward
    };

    private static PressureComponent Component(
        string key,
        string label,
        string explanation,
        double? rawValue,
        string rawUnit,
        double fullScale,
        double weight,
        bool allowNegative)
    {
        double? normalized = rawValue is null
            ? null
            : Math.Clamp(rawValue.Value / fullScale, allowNegative ? -1d : 0d, 1d);

        return new PressureComponent(
            Key: key,
            Label: label,
            Explanation: explanation,
            RawValue: Statistics.Round(rawValue),
            RawUnit: rawUnit,
            Normalized: Statistics.Round(normalized, 3),
            Weight: weight,
            IsAvailable: rawValue is not null);
    }
}
