using PriceSense.Api.Domain.Analytics;

namespace PriceSense.Api.Tests.Analytics;

/// <summary>
/// Cross-municipality comparison for a single month.
/// </summary>
/// <remarks>
/// Expected values are computed by hand in the comments so these check the arithmetic rather than the
/// code's agreement with itself.
/// </remarks>
public sealed class CrossSectionAnalyzerTests
{
    private static readonly int[] FiveTowns = [1, 2, 3, 4, 5];

    [Fact]
    public void Deviations_are_measured_against_the_average_of_reporting_municipalities()
    {
        // Prices 90, 100, 110 → average 100. Deviations −10%, 0%, +10%.
        PriceQuote[] quotes =
        [
            new(CommodityId: 7, MunicipalityId: 1, Price: 90m),
            new(CommodityId: 7, MunicipalityId: 2, Price: 100m),
            new(CommodityId: 7, MunicipalityId: 3, Price: 110m)
        ];

        CrossSection section = CrossSectionAnalyzer.Build(quotes, FiveTowns);
        CommoditySpread spread = Assert.Single(section.Commodities);

        Assert.Equal(100m, spread.AveragePrice);
        Assert.Equal(3, spread.MunicipalitiesReporting);
        Assert.Equal(-10d, spread.Deviations.Single(item => item.MunicipalityId == 1).DeviationPercent);
        Assert.Equal(0d, spread.Deviations.Single(item => item.MunicipalityId == 2).DeviationPercent);
        Assert.Equal(10d, spread.Deviations.Single(item => item.MunicipalityId == 3).DeviationPercent);
    }

    [Fact]
    public void Deviations_within_a_commodity_sum_to_zero()
    {
        // A property of deviation from the mean, and the cheapest check that the average is the average.
        PriceQuote[] quotes =
        [
            new(CommodityId: 1, MunicipalityId: 1, Price: 53.20m),
            new(CommodityId: 1, MunicipalityId: 2, Price: 58.20m),
            new(CommodityId: 1, MunicipalityId: 3, Price: 54.10m),
            new(CommodityId: 1, MunicipalityId: 4, Price: 56.70m),
            new(CommodityId: 1, MunicipalityId: 5, Price: 54.50m)
        ];

        CrossSection section = CrossSectionAnalyzer.Build(quotes, FiveTowns);

        double total = section.Commodities
            .Single()
            .Deviations
            .Sum(deviation => deviation.DeviationPercent);

        Assert.Equal(0d, total, precision: 1);
    }

    [Fact]
    public void Spread_is_the_gap_from_the_lowest_to_the_highest_reported_price()
    {
        // 40 → 50 is +25%.
        PriceQuote[] quotes =
        [
            new(CommodityId: 3, MunicipalityId: 1, Price: 40m),
            new(CommodityId: 3, MunicipalityId: 2, Price: 50m)
        ];

        CrossSection section = CrossSectionAnalyzer.Build(quotes, FiveTowns);

        Assert.Equal(25d, section.Commodities.Single().SpreadPercent);
    }

    [Fact]
    public void The_lowest_and_highest_municipality_are_counted()
    {
        PriceQuote[] quotes =
        [
            new(CommodityId: 1, MunicipalityId: 1, Price: 10m),
            new(CommodityId: 1, MunicipalityId: 2, Price: 20m),
            new(CommodityId: 2, MunicipalityId: 1, Price: 30m),
            new(CommodityId: 2, MunicipalityId: 2, Price: 15m)
        ];

        CrossSection section = CrossSectionAnalyzer.Build(quotes, FiveTowns);

        MunicipalityStanding first = section.Standings.Single(item => item.MunicipalityId == 1);
        MunicipalityStanding second = section.Standings.Single(item => item.MunicipalityId == 2);

        Assert.Equal(1, first.CheapestCount);
        Assert.Equal(1, first.DearestCount);
        Assert.Equal(1, second.CheapestCount);
        Assert.Equal(1, second.DearestCount);
    }

    [Fact]
    public void A_tie_makes_neither_municipality_cheapest()
    {
        // Both report 25. Calling either "the cheapest" would be an arbitrary choice presented as a fact.
        PriceQuote[] quotes =
        [
            new(CommodityId: 1, MunicipalityId: 1, Price: 25m),
            new(CommodityId: 1, MunicipalityId: 2, Price: 25m)
        ];

        CrossSection section = CrossSectionAnalyzer.Build(quotes, FiveTowns);

        Assert.All(section.Standings, standing =>
        {
            Assert.Equal(0, standing.CheapestCount);
            Assert.Equal(0, standing.DearestCount);
        });
    }

    [Fact]
    public void A_sole_reporter_is_not_the_cheapest_of_anything()
    {
        // One town reporting is not a comparison. Counting it would reward missing data.
        PriceQuote[] quotes = [new(CommodityId: 1, MunicipalityId: 3, Price: 42m)];

        CrossSection section = CrossSectionAnalyzer.Build(quotes, FiveTowns);
        MunicipalityStanding standing = section.Standings.Single(item => item.MunicipalityId == 3);

        Assert.Equal(1, section.Commodities.Single().MunicipalitiesReporting);
        Assert.Equal(0, standing.CheapestCount);
        Assert.Equal(0, standing.DearestCount);
        // It still has a deviation, which is zero: it is the only thing in its own average.
        Assert.Equal(0d, standing.AverageDeviationPercent);
    }

    [Fact]
    public void A_municipality_that_reported_nothing_has_no_average_deviation()
    {
        // Null rather than zero. Zero would read as "exactly average", which is a claim about a price
        // that was never collected.
        PriceQuote[] quotes =
        [
            new(CommodityId: 1, MunicipalityId: 1, Price: 10m),
            new(CommodityId: 1, MunicipalityId: 2, Price: 20m)
        ];

        CrossSection section = CrossSectionAnalyzer.Build(quotes, FiveTowns);

        Assert.Null(section.Standings.Single(item => item.MunicipalityId == 5).AverageDeviationPercent);
    }

    [Fact]
    public void Average_deviation_averages_percentages_not_prices()
    {
        // Town 1 is 20% under on a ₱10 item and 20% over on a ₱1,000 item, so it averages 0%.
        // Averaging pesos instead would be dominated entirely by the expensive commodity.
        PriceQuote[] quotes =
        [
            new(CommodityId: 1, MunicipalityId: 1, Price: 8m),
            new(CommodityId: 1, MunicipalityId: 2, Price: 12m),
            new(CommodityId: 2, MunicipalityId: 1, Price: 1_200m),
            new(CommodityId: 2, MunicipalityId: 2, Price: 800m)
        ];

        CrossSection section = CrossSectionAnalyzer.Build(quotes, FiveTowns);

        Assert.Equal(0d, section.Standings.Single(item => item.MunicipalityId == 1).AverageDeviationPercent);
    }

    [Fact]
    public void Every_commodity_yields_exactly_one_cheapest_and_one_dearest_when_prices_differ()
    {
        // The aggregate check that caught nothing but would catch a double count: across all towns, the
        // cheapest and dearest tallies must each equal the number of commodities compared.
        PriceQuote[] quotes =
        [
            new(CommodityId: 1, MunicipalityId: 1, Price: 10m),
            new(CommodityId: 1, MunicipalityId: 2, Price: 11m),
            new(CommodityId: 1, MunicipalityId: 3, Price: 12m),
            new(CommodityId: 2, MunicipalityId: 1, Price: 30m),
            new(CommodityId: 2, MunicipalityId: 2, Price: 20m),
            new(CommodityId: 2, MunicipalityId: 3, Price: 25m)
        ];

        CrossSection section = CrossSectionAnalyzer.Build(quotes, FiveTowns);

        Assert.Equal(2, section.Standings.Sum(standing => standing.CheapestCount));
        Assert.Equal(2, section.Standings.Sum(standing => standing.DearestCount));
    }

    [Fact]
    public void A_duplicate_quote_does_not_weight_a_municipality_twice()
    {
        // Two rows for town 1 must not pull the average toward it. Average of 10 and 20 is 15, not
        // (10 + 10 + 20) / 3 = 13.33.
        PriceQuote[] quotes =
        [
            new(CommodityId: 1, MunicipalityId: 1, Price: 10m),
            new(CommodityId: 1, MunicipalityId: 1, Price: 10m),
            new(CommodityId: 1, MunicipalityId: 2, Price: 20m)
        ];

        CrossSection section = CrossSectionAnalyzer.Build(quotes, FiveTowns);
        CommoditySpread spread = section.Commodities.Single();

        Assert.Equal(15m, spread.AveragePrice);
        Assert.Equal(2, spread.MunicipalitiesReporting);
    }

    [Fact]
    public void Non_positive_prices_are_discarded_rather_than_averaged_in()
    {
        // A zero is a missing figure that reached the table, not a free commodity.
        PriceQuote[] quotes =
        [
            new(CommodityId: 1, MunicipalityId: 1, Price: 0m),
            new(CommodityId: 1, MunicipalityId: 2, Price: 20m),
            new(CommodityId: 1, MunicipalityId: 3, Price: 30m)
        ];

        CrossSection section = CrossSectionAnalyzer.Build(quotes, FiveTowns);
        CommoditySpread spread = section.Commodities.Single();

        Assert.Equal(25m, spread.AveragePrice);
        Assert.Equal(2, spread.MunicipalitiesReporting);
        Assert.DoesNotContain(spread.Deviations, deviation => deviation.MunicipalityId == 1);
    }

    [Fact]
    public void An_empty_month_produces_no_commodities_and_a_standing_for_every_municipality()
    {
        CrossSection section = CrossSectionAnalyzer.Build([], FiveTowns);

        Assert.Empty(section.Commodities);
        Assert.Equal(5, section.Standings.Count);
        Assert.All(section.Standings, standing => Assert.Null(standing.AverageDeviationPercent));
    }
}
