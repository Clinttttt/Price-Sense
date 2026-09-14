namespace PriceSense.Api.Domain.Analytics;

public enum TrendDirection
{
    /// <summary>Fewer than <see cref="AnalyticsGates.TrendDirection"/> observations.</summary>
    Unknown = 0,
    Downward = 1,
    Flat = 2,
    Upward = 3
}

public sealed record TrendStatistics(
    int ObservationCount,
    DateOnly FirstPeriod,
    DateOnly LatestPeriod,
    decimal LatestPrice,
    decimal? PreviousPeriodPrice,
    double? MonthOverMonthPercent,
    decimal? SameMonthLastYearPrice,
    double? YearOverYearPercent,
    decimal AveragePrice,
    decimal MedianPrice,
    decimal MinimumPrice,
    DateOnly MinimumPeriod,
    decimal MaximumPrice,
    DateOnly MaximumPeriod,
    decimal? RollingAverage3,
    decimal? RollingAverage6,
    decimal? RollingAverage12,
    double PercentileRank,
    TrendDirection ThreeMonthTrend,
    double? ThreeMonthSlopePercentPerMonth);

/// <summary>
/// Level statistics and directional trend for one commodity in one municipality.
/// Development plan sections 3.2 to 3.4.
/// </summary>
public static class TrendAnalyzer
{
    /// <summary>
    /// Dead-band, in percent of the window mean per month, inside which a slope is reported Flat.
    /// Without it, rounding noise in a stable series reads as a trend and the UI cries wolf.
    /// </summary>
    public const double FlatSlopeThresholdPercent = 0.5d;

    public const int TrendWindow = 3;

    public static TrendStatistics? Analyze(IEnumerable<PricePoint> observations)
    {
        IReadOnlyList<PricePoint> points = SeriesMath.Normalize(observations);

        if (points.Count == 0)
        {
            return null;
        }

        PricePoint latest = points[^1];
        double[] prices = [.. points.Select(point => (double)point.Price)];

        Dictionary<DateOnly, decimal> byPeriod = points.ToDictionary(
            point => point.Period,
            point => point.Price);

        decimal? previousPeriodPrice = byPeriod.TryGetValue(latest.Period.AddMonths(-1), out decimal previous)
            ? previous
            : null;

        decimal? sameMonthLastYearPrice = byPeriod.TryGetValue(latest.Period.AddYears(-1), out decimal lastYear)
            ? lastYear
            : null;

        PricePoint minimum = points.MinBy(point => point.Price);
        PricePoint maximum = points.MaxBy(point => point.Price);

        (TrendDirection direction, double? slopePercent) = ThreeMonthTrend(points);

        return new TrendStatistics(
            ObservationCount: points.Count,
            FirstPeriod: points[0].Period,
            LatestPeriod: latest.Period,
            LatestPrice: latest.Price,
            PreviousPeriodPrice: previousPeriodPrice,
            MonthOverMonthPercent: Statistics.Round(SeriesMath.PercentChange(previousPeriodPrice, latest.Price)),
            SameMonthLastYearPrice: sameMonthLastYearPrice,
            YearOverYearPercent: Statistics.Round(SeriesMath.PercentChange(sameMonthLastYearPrice, latest.Price)),
            AveragePrice: Statistics.RoundMoney((decimal)Statistics.Mean(prices)),
            MedianPrice: Statistics.RoundMoney((decimal)Statistics.Median(prices)),
            MinimumPrice: minimum.Price,
            MinimumPeriod: minimum.Period,
            MaximumPrice: maximum.Price,
            MaximumPeriod: maximum.Period,
            RollingAverage3: Round(SeriesMath.TrailingAverage(points, 3)),
            RollingAverage6: Round(SeriesMath.TrailingAverage(points, 6)),
            RollingAverage12: Round(SeriesMath.TrailingAverage(points, 12)),
            PercentileRank: Math.Round(Statistics.PercentileRank(prices, (double)latest.Price), 1),
            ThreeMonthTrend: direction,
            ThreeMonthSlopePercentPerMonth: Statistics.Round(slopePercent));
    }

    private static (TrendDirection Direction, double? SlopePercent) ThreeMonthTrend(
        IReadOnlyList<PricePoint> points)
    {
        if (points.Count < AnalyticsGates.TrendDirection)
        {
            return (TrendDirection.Unknown, null);
        }

        double[] window = [.. points
            .Skip(points.Count - TrendWindow)
            .Select(point => (double)point.Price)];

        double windowMean = Statistics.Mean(window);

        if (windowMean == 0d)
        {
            return (TrendDirection.Flat, 0d);
        }

        // Normalising by the window mean makes the threshold comparable across a 50-peso and a
        // 500-peso commodity; a raw slope would not be.
        double slopePercent = Statistics.OrdinaryLeastSquaresSlope(window) / windowMean * 100d;

        TrendDirection direction = slopePercent switch
        {
            > FlatSlopeThresholdPercent => TrendDirection.Upward,
            < -FlatSlopeThresholdPercent => TrendDirection.Downward,
            _ => TrendDirection.Flat
        };

        return (direction, slopePercent);
    }

    private static decimal? Round(decimal? value) =>
        value is null ? null : Statistics.RoundMoney(value.Value);
}
