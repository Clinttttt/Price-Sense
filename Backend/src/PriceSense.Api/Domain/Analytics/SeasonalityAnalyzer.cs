using System.Globalization;

namespace PriceSense.Api.Domain.Analytics;

public sealed record SeasonalMonth(
    int Month,
    string MonthName,
    double Index,
    int ObservationCount,
    int YearCount);

public sealed record SeasonalityResult(
    bool HasResult,
    int ObservationCount,
    int RequiredObservations,
    int QualifyingYears,
    int RatioCount,
    IReadOnlyList<SeasonalMonth> Months,
    int? PeakMonth,
    int? TroughMonth,
    double? StrengthIndexPoints)
{
    public static SeasonalityResult Insufficient(int observationCount, int qualifyingYears, int ratioCount) =>
        new(
            HasResult: false,
            ObservationCount: observationCount,
            RequiredObservations: AnalyticsGates.Seasonality,
            QualifyingYears: qualifyingYears,
            RatioCount: ratioCount,
            Months: [],
            PeakMonth: null,
            TroughMonth: null,
            StrengthIndexPoints: null);
}

/// <summary>
/// Recurring within-year behaviour, as a seasonal index around a base of 100.
/// Development plan section 3.6.
/// </summary>
/// <remarks>
/// Classical multiplicative decomposition: each observation is divided by a centred 12-month moving
/// average, and the resulting ratios are averaged per calendar month.
/// <para>
/// The centred moving average is what makes this trustworthy, and the reason two simpler approaches
/// were rejected. Averaging raw prices per month reports that December is expensive on any rising
/// series, because December is late. Dividing by the year's own mean fixes the level shift between
/// years but still leaves the within-year climb, so it too invents a seasonal pattern where there is
/// only a trend. A centred symmetric moving average of a straight line equals the line at its
/// centre, so on a purely linear series every ratio is exactly 1 and every index is exactly 100 —
/// no seasonality is reported because none exists. On a series that repeats identically each year,
/// the same average is exactly constant and the ratios reproduce the real pattern.
/// </para>
/// <para>
/// An index of 118 for December means December has historically run 18% above the trend level around
/// it.
/// </para>
/// </remarks>
public static class SeasonalityAnalyzer
{
    /// <summary>Months in the moving-average window: 12, centred using a 13-point half-weighted span.</summary>
    public const int Period = 12;

    public static SeasonalityResult Analyze(IEnumerable<PricePoint> observations)
    {
        IReadOnlyList<PricePoint> points = SeriesMath.Normalize(observations);
        int qualifyingYears = points.Select(point => point.Period.Year).Distinct().Count();

        if (points.Count < AnalyticsGates.Seasonality)
        {
            return SeasonalityResult.Insufficient(points.Count, qualifyingYears, 0);
        }

        IReadOnlyList<(DateOnly Period, double Ratio)> ratios = TrendRatios(points);

        if (ratios.Count == 0)
        {
            return SeasonalityResult.Insufficient(points.Count, qualifyingYears, 0);
        }

        var byMonth = new Dictionary<int, List<(int Year, double Ratio)>>();

        foreach ((DateOnly period, double ratio) in ratios)
        {
            if (!byMonth.TryGetValue(period.Month, out List<(int Year, double Ratio)>? bucket))
            {
                bucket = [];
                byMonth[period.Month] = bucket;
            }

            bucket.Add((period.Year, ratio));
        }

        var raw = new List<(int Month, double Index, int Count, int Years)>(Period);

        foreach ((int month, List<(int Year, double Ratio)> bucket) in byMonth.OrderBy(pair => pair.Key))
        {
            if (bucket.Count < AnalyticsGates.SeasonalityRatiosPerMonth)
            {
                continue;
            }

            raw.Add((
                month,
                Statistics.Mean([.. bucket.Select(item => item.Ratio)]) * 100d,
                bucket.Count,
                bucket.Select(item => item.Year).Distinct().Count()));
        }

        if (raw.Count == 0)
        {
            return SeasonalityResult.Insufficient(points.Count, qualifyingYears, ratios.Count);
        }

        // Normalise so the published indices average exactly 100. Without this the whole set can
        // drift off the base and the numbers stop being comparable between commodities.
        double mean = Statistics.Mean([.. raw.Select(item => item.Index)]);
        double scale = mean == 0d ? 1d : 100d / mean;

        var months = raw
            .Select(item => new SeasonalMonth(
                Month: item.Month,
                MonthName: MonthName(item.Month),
                Index: Math.Round(item.Index * scale, 1, MidpointRounding.AwayFromZero),
                ObservationCount: item.Count,
                YearCount: item.Years))
            .ToArray();

        SeasonalMonth peak = months.MaxBy(month => month.Index)!;
        SeasonalMonth trough = months.MinBy(month => month.Index)!;

        return new SeasonalityResult(
            HasResult: true,
            ObservationCount: points.Count,
            RequiredObservations: AnalyticsGates.Seasonality,
            QualifyingYears: qualifyingYears,
            RatioCount: ratios.Count,
            Months: months,
            PeakMonth: peak.Month,
            TroughMonth: trough.Month,
            StrengthIndexPoints: Math.Round(peak.Index - trough.Index, 1, MidpointRounding.AwayFromZero));
    }

    /// <summary>
    /// Ratio of each observation to the centred 12-month moving average around it. Produced only
    /// where all 13 consecutive calendar months of the window are present, so a gap yields no ratio
    /// rather than one computed across it.
    /// </summary>
    private static IReadOnlyList<(DateOnly Period, double Ratio)> TrendRatios(IReadOnlyList<PricePoint> points)
    {
        Dictionary<DateOnly, decimal> byPeriod = points.ToDictionary(
            point => point.Period,
            point => point.Price);

        const int half = Period / 2;
        var ratios = new List<(DateOnly Period, double Ratio)>();

        foreach (PricePoint point in points)
        {
            double sum = 0d;
            bool complete = true;

            // 13 points, the two ends half-weighted: the standard centring correction for an
            // even-length period, which keeps the window symmetric about the observation.
            for (int offset = -half; offset <= half; offset++)
            {
                if (!byPeriod.TryGetValue(point.Period.AddMonths(offset), out decimal price))
                {
                    complete = false;
                    break;
                }

                double weight = offset == -half || offset == half ? 0.5d : 1d;
                sum += weight * (double)price;
            }

            if (!complete)
            {
                continue;
            }

            double movingAverage = sum / Period;

            if (movingAverage <= 0d)
            {
                continue;
            }

            ratios.Add((point.Period, (double)point.Price / movingAverage));
        }

        return ratios;
    }

    /// <summary>The index for a given calendar month, or null if that month has none.</summary>
    public static double? IndexFor(SeasonalityResult result, int month) =>
        result.HasResult
            ? result.Months.FirstOrDefault(candidate => candidate.Month == month)?.Index
            : null;

    /// <summary>Invariant culture so the same data yields the same label on every machine.</summary>
    public static string MonthName(int month) =>
        CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(month);
}
