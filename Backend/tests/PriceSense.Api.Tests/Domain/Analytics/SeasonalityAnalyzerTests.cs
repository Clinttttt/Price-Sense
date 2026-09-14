using PriceSense.Api.Domain.Analytics;

namespace PriceSense.Api.Tests.Domain.Analytics;

public sealed class SeasonalityAnalyzerTests
{
    [Fact]
    public void Analyze_is_insufficient_one_observation_below_the_gate()
    {
        SeasonalityResult result = SeasonalityAnalyzer.Analyze(Series.Linear(2023, 1, 100m, 1m, 23));

        Assert.False(result.HasResult);
        Assert.Equal(23, result.ObservationCount);
        Assert.Equal(AnalyticsGates.Seasonality, result.RequiredObservations);
        Assert.Empty(result.Months);
        Assert.Null(result.StrengthIndexPoints);
    }

    [Fact]
    public void Analyze_produces_a_result_at_the_gate()
    {
        SeasonalityResult result = SeasonalityAnalyzer.Analyze(Series.Linear(2023, 1, 100m, 1m, 24));

        Assert.True(result.HasResult);
        Assert.Equal(24, result.ObservationCount);

        // The centred window consumes six months at each end, leaving exactly one ratio per month.
        Assert.Equal(12, result.RatioCount);
        Assert.Equal(12, result.Months.Count);
    }

    /// <summary>
    /// The test that justifies the whole method. A purely linear series has no seasonality
    /// whatsoever, so every index must be exactly 100 and the strength exactly zero. Averaging raw
    /// prices per month, or dividing by the year's own mean, both fail this — they would report the
    /// later months as expensive simply because they are later.
    /// </summary>
    [Fact]
    public void A_purely_linear_series_reports_no_seasonality_at_all()
    {
        SeasonalityResult result = SeasonalityAnalyzer.Analyze(Series.Linear(2023, 1, 100m, 1m, 24));

        Assert.True(result.HasResult);
        Assert.All(result.Months, month => Assert.Equal(100.0d, month.Index, 10));
        Assert.Equal(0d, result.StrengthIndexPoints!.Value, 10);
    }

    [Fact]
    public void A_steeply_linear_series_still_reports_no_seasonality()
    {
        // A much larger slope must not change the conclusion; the removal of trend is exact,
        // not approximate.
        SeasonalityResult result = SeasonalityAnalyzer.Analyze(Series.Linear(2023, 1, 100m, 25m, 30));

        Assert.True(result.HasResult);
        Assert.All(result.Months, month => Assert.Equal(100.0d, month.Index, 10));
        Assert.Equal(0d, result.StrengthIndexPoints!.Value, 10);
    }

    /// <summary>
    /// A pattern that repeats identically each year. The centred average is exactly constant at
    /// (11 * 100 + 120) / 12 = 101.666..., so every figure below is hand-computable.
    /// </summary>
    [Fact]
    public void A_repeating_pattern_reproduces_the_real_seasonal_shape()
    {
        decimal[] pattern = [100m, 100m, 100m, 100m, 100m, 100m, 100m, 100m, 100m, 100m, 100m, 120m];

        SeasonalityResult result = SeasonalityAnalyzer.Analyze(Series.Repeating(2022, 3, pattern));

        Assert.True(result.HasResult);
        Assert.Equal(36, result.ObservationCount);
        Assert.Equal(24, result.RatioCount);
        Assert.Equal(3, result.QualifyingYears);

        // December: 120 / 101.666... = 1.180327..., so index 118.0
        Assert.Equal(12, result.PeakMonth);
        Assert.Equal(118.0d, SeasonalityAnalyzer.IndexFor(result, 12)!.Value, 1);

        // Every other month: 100 / 101.666... = 0.983606..., so index 98.4
        for (int month = 1; month <= 11; month++)
        {
            Assert.Equal(98.4d, SeasonalityAnalyzer.IndexFor(result, month)!.Value, 1);
        }

        // 118.0 - 98.4 = 19.6 index points
        Assert.Equal(19.6d, result.StrengthIndexPoints!.Value, 1);

        // Two full years of detrended ratios back every month.
        Assert.All(result.Months, month => Assert.Equal(2, month.YearCount));
    }

    [Fact]
    public void Published_indices_average_one_hundred()
    {
        decimal[] pattern = [90m, 92m, 95m, 100m, 105m, 110m, 115m, 112m, 108m, 102m, 96m, 120m];

        SeasonalityResult result = SeasonalityAnalyzer.Analyze(Series.Repeating(2022, 3, pattern));

        Assert.True(result.HasResult);

        // Rebasing is what keeps the index comparable between commodities.
        double mean = result.Months.Average(month => month.Index);
        Assert.Equal(100d, mean, 1);
    }

    [Fact]
    public void Seasonality_survives_an_underlying_trend()
    {
        // A rising series with a genuine December peak: the trend must not mask the pattern,
        // and the pattern must not be an artefact of the trend.
        var prices = new List<decimal>();

        for (int index = 0; index < 36; index++)
        {
            decimal baseline = 100m + index;
            bool isDecember = (index % 12) + 1 == 12;
            prices.Add(isDecember ? baseline * 1.20m : baseline);
        }

        SeasonalityResult result = SeasonalityAnalyzer.Analyze(Series.Monthly(2022, 1, [.. prices]));

        Assert.True(result.HasResult);
        Assert.Equal(12, result.PeakMonth);
        Assert.True(SeasonalityAnalyzer.IndexFor(result, 12)!.Value > 110d);
        Assert.True(result.StrengthIndexPoints!.Value > 15d);
    }

    [Fact]
    public void A_gap_yields_no_ratio_rather_than_one_computed_across_it()
    {
        PricePoint[] complete = Series.Linear(2022, 1, 100m, 1m, 36);
        SeasonalityResult gapFree = SeasonalityAnalyzer.Analyze(complete);

        // Remove one month from the middle. Every 13-month window spanning it becomes unusable.
        PricePoint[] gappy = [.. complete.Where(point => point.Period != new DateOnly(2023, 6, 1))];
        SeasonalityResult withGap = SeasonalityAnalyzer.Analyze(gappy);

        Assert.Equal(24, gapFree.RatioCount);
        Assert.True(withGap.RatioCount < gapFree.RatioCount);
    }

    [Fact]
    public void A_flat_series_reports_a_completely_flat_index()
    {
        SeasonalityResult result = SeasonalityAnalyzer.Analyze(Series.Flat(2022, 1, 75m, 36));

        Assert.True(result.HasResult);
        Assert.All(result.Months, month => Assert.Equal(100d, month.Index, 10));
        Assert.Equal(0d, result.StrengthIndexPoints!.Value, 10);
    }

    [Fact]
    public void IndexFor_returns_null_when_there_is_no_result()
    {
        SeasonalityResult result = SeasonalityAnalyzer.Analyze(Series.Linear(2024, 1, 100m, 1m, 6));

        Assert.False(result.HasResult);
        Assert.Null(SeasonalityAnalyzer.IndexFor(result, 1));
    }

    [Fact]
    public void MonthName_is_culture_invariant()
    {
        Assert.Equal("January", SeasonalityAnalyzer.MonthName(1));
        Assert.Equal("December", SeasonalityAnalyzer.MonthName(12));
    }
}
