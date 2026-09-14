using PriceSense.Api.Domain.Analytics;

namespace PriceSense.Api.Tests.Domain.Analytics;

public sealed class VolatilityAnalyzerTests
{
    [Fact]
    public void Analyze_is_insufficient_one_observation_below_the_gate()
    {
        VolatilityResult result = VolatilityAnalyzer.Analyze(Series.Linear(2024, 1, 100m, 1m, 5));

        Assert.False(result.HasResult);
        Assert.Equal(5, result.ObservationCount);
        Assert.Equal(AnalyticsGates.Volatility, result.RequiredObservations);
        Assert.Null(result.Class);
        Assert.Null(result.MonthlyReturnStdDevPercent);
    }

    [Fact]
    public void Analyze_produces_a_result_at_the_gate()
    {
        VolatilityResult result = VolatilityAnalyzer.Analyze(Series.Linear(2024, 1, 100m, 1m, 6));

        Assert.True(result.HasResult);
        Assert.Equal(6, result.ObservationCount);
        Assert.Equal(5, result.ReturnCount);
        Assert.NotNull(result.Class);
    }

    [Fact]
    public void A_steadily_creeping_series_is_Low_volatility()
    {
        // 100..105: monthly changes are all near 1%, so their spread is tiny.
        VolatilityResult result = VolatilityAnalyzer.Analyze(Series.Linear(2024, 1, 100m, 1m, 6));

        Assert.Equal(VolatilityClass.Low, result.Class);
        Assert.True(result.MonthlyReturnStdDevPercent < 0.1d);
    }

    [Fact]
    public void A_flat_series_has_zero_volatility()
    {
        VolatilityResult result = VolatilityAnalyzer.Analyze(Series.Flat(2024, 1, 50m, 12));

        Assert.Equal(VolatilityClass.Low, result.Class);
        Assert.Equal(0d, result.MonthlyReturnStdDevPercent!.Value, 10);
        Assert.Equal(0d, result.MeanAbsoluteMonthlyChangePercent!.Value, 10);
    }

    [Fact]
    public void An_alternating_series_is_Moderate_volatility()
    {
        // 100, 103 alternating: changes are +3.00 and -2.9126 repeating.
        // mean 0.83496; sample stddev = 3.2457 -> Moderate (>= 2, < 5).
        VolatilityResult result = VolatilityAnalyzer.Analyze(
            Series.Monthly(2024, 1, 100m, 103m, 100m, 103m, 100m, 103m));

        Assert.Equal(VolatilityClass.Moderate, result.Class);
        Assert.Equal(3.25d, result.MonthlyReturnStdDevPercent!.Value, 1);
    }

    [Fact]
    public void A_violently_swinging_series_is_VeryHigh_volatility()
    {
        // 100, 130 alternating: changes are +30.00 and -23.0769 repeating,
        // sample stddev = 29.07 -> Very High (>= 10).
        VolatilityResult result = VolatilityAnalyzer.Analyze(
            Series.Monthly(2024, 1, 100m, 130m, 100m, 130m, 100m, 130m));

        Assert.Equal(VolatilityClass.VeryHigh, result.Class);
        Assert.Equal(30d, result.LargestMonthlyIncreasePercent!.Value, 10);
        Assert.Equal(-23.08d, result.LargestMonthlyDecreasePercent!.Value, 1);
    }

    [Theory]
    // Both sides of every published band edge.
    [InlineData(0d, VolatilityClass.Low)]
    [InlineData(1.99d, VolatilityClass.Low)]
    [InlineData(2.0d, VolatilityClass.Moderate)]
    [InlineData(4.99d, VolatilityClass.Moderate)]
    [InlineData(5.0d, VolatilityClass.High)]
    [InlineData(9.99d, VolatilityClass.High)]
    [InlineData(10.0d, VolatilityClass.VeryHigh)]
    [InlineData(45d, VolatilityClass.VeryHigh)]
    public void Classify_matches_the_published_bands(double stdDev, VolatilityClass expected)
    {
        Assert.Equal(expected, VolatilityAnalyzer.Classify(stdDev));
    }

    [Fact]
    public void Analyze_is_insufficient_when_gaps_leave_too_few_monthly_changes()
    {
        // Six observations, but every other month is missing, so only three adjacent-month changes
        // exist. Counting observations alone would wrongly pass the gate here.
        PricePoint[] gappy =
        [
            new(new DateOnly(2024, 1, 1), 100m),
            new(new DateOnly(2024, 2, 1), 105m),
            new(new DateOnly(2024, 4, 1), 110m),
            new(new DateOnly(2024, 5, 1), 115m),
            new(new DateOnly(2024, 7, 1), 120m),
            new(new DateOnly(2024, 8, 1), 125m)
        ];

        VolatilityResult result = VolatilityAnalyzer.Analyze(gappy);

        Assert.False(result.HasResult);
        Assert.Equal(6, result.ObservationCount);
        Assert.Equal(3, result.ReturnCount);
    }

    [Fact]
    public void DescribeBands_states_every_edge_so_a_classification_is_never_a_black_box()
    {
        string description = VolatilityAnalyzer.DescribeBands();

        Assert.Contains("2", description);
        Assert.Contains("5", description);
        Assert.Contains("10", description);
    }
}
