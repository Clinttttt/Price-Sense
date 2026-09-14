using PriceSense.Api.Domain.Analytics;

namespace PriceSense.Api.Tests.Domain.Analytics;

/// <summary>
/// Every expected value here is computed by hand from the definition, not read back from the
/// implementation. A test that copies the code's own output only proves self-consistency.
/// </summary>
public sealed class StatisticsTests
{
    [Fact]
    public void Mean_averages_the_values()
    {
        // (1 + 2 + 3 + 4) / 4 = 2.5
        Assert.Equal(2.5d, Statistics.Mean([1d, 2d, 3d, 4d]), 10);
    }

    [Fact]
    public void Mean_of_an_empty_series_is_zero()
    {
        Assert.Equal(0d, Statistics.Mean([]));
    }

    [Fact]
    public void Median_of_an_odd_count_is_the_middle_value_after_sorting()
    {
        Assert.Equal(2d, Statistics.Median([3d, 1d, 2d]), 10);
    }

    [Fact]
    public void Median_of_an_even_count_averages_the_two_middle_values()
    {
        // (2 + 3) / 2 = 2.5
        Assert.Equal(2.5d, Statistics.Median([1d, 2d, 3d, 4d]), 10);
    }

    [Fact]
    public void SampleStandardDeviation_uses_the_n_minus_one_denominator()
    {
        // Textbook series: mean 5, squared deviations sum to 32.
        // Sample: sqrt(32 / 7) = 2.13808993...   Population would be sqrt(32 / 8) = 2 exactly,
        // so this assertion is what distinguishes the two.
        double actual = Statistics.SampleStandardDeviation([2d, 4d, 4d, 4d, 5d, 5d, 7d, 9d]);

        Assert.Equal(Math.Sqrt(32d / 7d), actual, 10);
        Assert.NotEqual(2d, actual, 3);
    }

    [Fact]
    public void SampleStandardDeviation_of_fewer_than_two_values_is_zero()
    {
        Assert.Equal(0d, Statistics.SampleStandardDeviation([5d]));
    }

    [Fact]
    public void MedianAbsoluteDeviation_is_the_median_of_absolute_deviations_from_the_median()
    {
        // Median 3; deviations 2,1,0,1,2; sorted 0,1,1,2,2; median 1.
        Assert.Equal(1d, Statistics.MedianAbsoluteDeviation([1d, 2d, 3d, 4d, 5d]), 10);
    }

    [Fact]
    public void MedianAbsoluteDeviation_of_a_constant_series_is_zero()
    {
        Assert.Equal(0d, Statistics.MedianAbsoluteDeviation([7d, 7d, 7d, 7d]));
    }

    [Theory]
    // position = p/100 * (n-1); interpolate between the bracketing values.
    [InlineData(25d, 1.75d)]  // 0.75 of the way from 1 to 2
    [InlineData(50d, 2.5d)]   // 1.5  -> midway between 2 and 3
    [InlineData(75d, 3.25d)]  // 2.25 -> 0.25 of the way from 3 to 4
    [InlineData(0d, 1d)]
    [InlineData(100d, 4d)]
    public void Percentile_interpolates_linearly(double percentile, double expected)
    {
        Assert.Equal(expected, Statistics.Percentile([1d, 2d, 3d, 4d], percentile), 10);
    }

    [Fact]
    public void Quartiles_return_the_twenty_fifth_and_seventy_fifth_percentiles()
    {
        (double q1, double q3) = Statistics.Quartiles([1d, 2d, 3d, 4d]);

        Assert.Equal(1.75d, q1, 10);
        Assert.Equal(3.25d, q3, 10);
    }

    [Fact]
    public void PercentileRank_counts_observations_at_or_below_the_value()
    {
        // 10, 20 and 30 are <= 30, so 3 of 4 = 75%.
        Assert.Equal(75d, Statistics.PercentileRank([10d, 20d, 30d, 40d], 30d), 10);
    }

    [Fact]
    public void PercentileRank_of_the_maximum_is_one_hundred()
    {
        Assert.Equal(100d, Statistics.PercentileRank([10d, 20d, 30d], 30d), 10);
    }

    [Fact]
    public void OrdinaryLeastSquares_recovers_a_known_line()
    {
        // y = 100 + 2x for x = 0..3.
        double[] values = [100d, 102d, 104d, 106d];

        Assert.Equal(2d, Statistics.OrdinaryLeastSquaresSlope(values), 10);
        Assert.Equal(100d, Statistics.OrdinaryLeastSquaresIntercept(values), 10);
    }

    [Fact]
    public void OrdinaryLeastSquares_slope_of_a_flat_series_is_zero()
    {
        Assert.Equal(0d, Statistics.OrdinaryLeastSquaresSlope([50d, 50d, 50d]), 10);
    }

    [Fact]
    public void OrdinaryLeastSquares_slope_is_negative_for_a_falling_series()
    {
        Assert.Equal(-5d, Statistics.OrdinaryLeastSquaresSlope([120d, 115d, 110d, 105d]), 10);
    }

    [Fact]
    public void RoundMoney_rounds_half_away_from_zero()
    {
        // Banker's rounding would give 2.34 here, which would quietly bias a column of prices.
        Assert.Equal(2.35m, Statistics.RoundMoney(2.345m));
        Assert.Equal(-2.35m, Statistics.RoundMoney(-2.345m));
    }

    [Fact]
    public void Round_passes_null_through()
    {
        Assert.Null(Statistics.Round(null));
    }
}
