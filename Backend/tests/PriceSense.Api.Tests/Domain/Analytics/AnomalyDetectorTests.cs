using PriceSense.Api.Domain.Analytics;

namespace PriceSense.Api.Tests.Domain.Analytics;

public sealed class AnomalyDetectorTests
{
    [Fact]
    public void Analyze_is_insufficient_one_observation_below_the_gate()
    {
        AnomalyResult result = AnomalyDetector.Analyze(Series.Linear(2024, 1, 100m, 1m, 7));

        Assert.False(result.HasResult);
        Assert.Equal(7, result.ObservationCount);
        Assert.Equal(AnalyticsGates.Anomalies, result.RequiredObservations);
        Assert.Empty(result.Anomalies);
    }

    [Fact]
    public void Analyze_produces_a_result_at_the_gate()
    {
        AnomalyResult result = AnomalyDetector.Analyze(Series.Linear(2024, 1, 100m, 1m, 8));

        Assert.True(result.HasResult);
        Assert.Equal(8, result.ObservationCount);
    }

    [Fact]
    public void A_clear_spike_is_flagged_as_severe()
    {
        // Eleven months creeping up about 1% each, then a 40% jump from 110 to 154.
        // Median monthly change is 0.96%, MAD is 0.027, so the modified Z-score of the jump is
        // enormous while every ordinary month stays under 1.
        AnomalyResult result = AnomalyDetector.Analyze(Series.Monthly(
            2024, 1,
            100m, 101m, 102m, 103m, 104m, 105m, 106m, 107m, 108m, 109m, 110m, 154m));

        PriceAnomaly anomaly = Assert.Single(result.Anomalies);

        Assert.Equal(new DateOnly(2024, 12, 1), anomaly.Period);
        Assert.Equal(110m, anomaly.PreviousPrice);
        Assert.Equal(154m, anomaly.Price);
        Assert.Equal(40d, anomaly.ChangePercent, 10);
        Assert.Equal(AnomalySeverity.Severe, anomaly.Severity);
        Assert.True(anomaly.ModifiedZScore > AnomalyDetector.ModifiedZThreshold);
        Assert.True(anomaly.IsIqrOutlier);
    }

    [Fact]
    public void A_downward_spike_is_flagged_too()
    {
        AnomalyResult result = AnomalyDetector.Analyze(Series.Monthly(
            2024, 1,
            100m, 101m, 102m, 103m, 104m, 105m, 106m, 107m, 108m, 109m, 110m, 66m));

        PriceAnomaly anomaly = Assert.Single(result.Anomalies);

        Assert.Equal(-40d, anomaly.ChangePercent, 10);
        Assert.True(anomaly.ModifiedZScore < -AnomalyDetector.ModifiedZThreshold);
    }

    /// <summary>
    /// The materiality floor. The 4% move here has a modified Z-score of about 9.4 — statistically
    /// extreme against a series whose changes are always 1.0% or 1.2% — but 4% is not a movement
    /// anyone needs warning about. Without the floor, stable commodities generate constant noise and
    /// every other alert stops being believed.
    /// </summary>
    [Fact]
    public void A_statistically_extreme_but_immaterial_move_is_not_flagged()
    {
        AnomalyResult result = AnomalyDetector.Analyze(Series.FromReturns(
            2024, 1, 100m,
            1.0d, 1.2d, 1.0d, 1.2d, 1.0d, 1.2d, 1.0d, 1.2d, 1.0d, 1.2d, 4.0d));

        Assert.True(result.HasResult);
        Assert.Empty(result.Anomalies);
        Assert.True(AnomalyDetector.MaterialityFloorPercent > 4.0d);
    }

    [Fact]
    public void The_same_series_with_a_material_move_is_flagged()
    {
        // Identical shape, but the final move clears the 5% floor.
        AnomalyResult result = AnomalyDetector.Analyze(Series.FromReturns(
            2024, 1, 100m,
            1.0d, 1.2d, 1.0d, 1.2d, 1.0d, 1.2d, 1.0d, 1.2d, 1.0d, 1.2d, 6.0d));

        PriceAnomaly anomaly = Assert.Single(result.Anomalies);

        Assert.Equal(6d, anomaly.ChangePercent, 6);
        Assert.Equal(AnomalySeverity.Severe, anomaly.Severity);
    }

    [Fact]
    public void A_constant_series_reports_no_anomalies_and_is_not_an_error()
    {
        AnomalyResult result = AnomalyDetector.Analyze(Series.Flat(2024, 1, 50m, 12));

        Assert.True(result.HasResult);
        Assert.Empty(result.Anomalies);
        Assert.Equal(0d, result.MedianAbsoluteDeviation!.Value, 10);
    }

    [Fact]
    public void A_zero_deviation_series_falls_back_to_standard_deviation()
    {
        // Every change is identical, so the MAD is zero and the median-based scale is unusable.
        AnomalyResult result = AnomalyDetector.Analyze(Series.FromReturns(
            2024, 1, 100m,
            2d, 2d, 2d, 2d, 2d, 2d, 2d, 2d, 2d, 2d, 2d));

        Assert.True(result.HasResult);
        Assert.True(result.UsedStandardDeviationFallback);
        Assert.Empty(result.Anomalies);
    }

    [Fact]
    public void MedianChange_reports_the_series_typical_monthly_movement()
    {
        AnomalyResult result = AnomalyDetector.Analyze(Series.FromReturns(
            2024, 1, 100m,
            2d, 2d, 2d, 2d, 2d, 2d, 2d, 2d, 2d, 2d, 2d));

        Assert.Equal(2d, result.MedianChangePercent!.Value, 6);
    }

    [Theory]
    // Both sides of every published severity edge.
    [InlineData(3.5d, AnomalySeverity.Moderate)]
    [InlineData(4.99d, AnomalySeverity.Moderate)]
    [InlineData(5.0d, AnomalySeverity.High)]
    [InlineData(7.99d, AnomalySeverity.High)]
    [InlineData(8.0d, AnomalySeverity.Severe)]
    [InlineData(50d, AnomalySeverity.Severe)]
    public void ClassifySeverity_matches_the_published_bands(double absoluteZ, AnomalySeverity expected)
    {
        Assert.Equal(expected, AnomalyDetector.ClassifySeverity(absoluteZ));
    }

    [Fact]
    public void Anomalies_are_not_detected_across_a_gap()
    {
        // The jump from 110 to 154 spans a missing month, so it is not a month-over-month move and
        // must not be reported as one.
        PricePoint[] points =
        [
            .. Series.Monthly(2024, 1, 100m, 101m, 102m, 103m, 104m, 105m, 106m, 107m, 108m, 109m, 110m),
            new(new DateOnly(2025, 1, 1), 154m)
        ];

        AnomalyResult result = AnomalyDetector.Analyze(points);

        Assert.True(result.HasResult);
        Assert.DoesNotContain(result.Anomalies, anomaly => anomaly.Period == new DateOnly(2025, 1, 1));
    }
}
