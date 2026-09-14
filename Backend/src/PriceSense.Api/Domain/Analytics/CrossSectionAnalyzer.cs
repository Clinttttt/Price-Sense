namespace PriceSense.Api.Domain.Analytics;

/// <summary>One municipality's price for one commodity in a single month.</summary>
public readonly record struct PriceQuote(int CommodityId, int MunicipalityId, decimal Price);

/// <summary>How far one municipality sits from the average for a commodity.</summary>
public sealed record QuoteDeviation(int MunicipalityId, decimal Price, double DeviationPercent);

/// <summary>The spread of one commodity's price across the municipalities that reported it.</summary>
public sealed record CommoditySpread(
    int CommodityId,
    decimal AveragePrice,
    int MunicipalitiesReporting,
    double SpreadPercent,
    IReadOnlyList<QuoteDeviation> Deviations);

/// <summary>How one municipality stands across every commodity compared.</summary>
public sealed record MunicipalityStanding(
    int MunicipalityId,
    int CheapestCount,
    int DearestCount,
    double? AverageDeviationPercent);

/// <summary>Every commodity compared across municipalities for one month.</summary>
public sealed record CrossSection(
    IReadOnlyList<CommoditySpread> Commodities,
    IReadOnlyList<MunicipalityStanding> Standings);

/// <summary>
/// Compares one month's prices across municipalities, commodity by commodity.
/// </summary>
/// <remarks>
/// Two decisions here carry the meaning of the whole view.
/// <para>
/// <strong>Deviation is measured on price levels, not on an index.</strong> Indexing each commodity to
/// its own base cancels the constant multiplier that separates the municipalities, so an index-based
/// matrix reads as near-identical everywhere. Levels keep the difference. The cost is that levels cannot
/// be averaged across commodities — a peso on rice is not a peso on shrimp — so the per-municipality
/// summary averages the <em>percentage</em> deviations instead of the prices.
/// </para>
/// <para>
/// <strong>A tie is not a win, and a sole reporter is not the cheapest.</strong> Counting either would
/// inflate a town's standing on the strength of missing data rather than low prices.
/// </para>
/// </remarks>
public static class CrossSectionAnalyzer
{
    /// <summary>Fewest municipalities that must report before "cheapest" means anything.</summary>
    public const int MinimumReportingForRanking = 2;

    /// <summary>
    /// Builds the comparison. <paramref name="municipalityIds"/> fixes the output order and includes
    /// municipalities that reported nothing, so the caller can render a stable grid.
    /// </summary>
    public static CrossSection Build(
        IEnumerable<PriceQuote> quotes,
        IReadOnlyList<int> municipalityIds)
    {
        ArgumentNullException.ThrowIfNull(quotes);
        ArgumentNullException.ThrowIfNull(municipalityIds);

        List<CommoditySpread> spreads = [];

        foreach (IGrouping<int, PriceQuote> group in quotes
            .Where(quote => quote.Price > 0m)
            .GroupBy(quote => quote.CommodityId))
        {
            // One quote per municipality. A duplicate would weight that town twice in the average.
            List<PriceQuote> reported = [.. group
                .GroupBy(quote => quote.MunicipalityId)
                .Select(byMunicipality => byMunicipality.First())];

            decimal average = reported.Average(quote => quote.Price);

            if (average <= 0m)
            {
                continue;
            }

            decimal lowest = reported.Min(quote => quote.Price);
            decimal highest = reported.Max(quote => quote.Price);

            spreads.Add(new CommoditySpread(
                group.Key,
                Statistics.RoundMoney(average),
                reported.Count,
                Statistics.Round(SeriesMath.PercentChange(lowest, highest)) ?? 0d,
                [.. reported
                    .OrderBy(quote => quote.MunicipalityId)
                    .Select(quote => new QuoteDeviation(
                        quote.MunicipalityId,
                        quote.Price,
                        Statistics.Round(SeriesMath.PercentChange(average, quote.Price)) ?? 0d))]));
        }

        List<CommoditySpread> ordered = [.. spreads.OrderBy(spread => spread.CommodityId)];

        return new CrossSection(ordered, [.. municipalityIds.Select(id => Stand(ordered, id))]);
    }

    private static MunicipalityStanding Stand(IReadOnlyList<CommoditySpread> spreads, int municipalityId)
    {
        List<double> deviations = [];
        int cheapest = 0;
        int dearest = 0;

        foreach (CommoditySpread spread in spreads)
        {
            QuoteDeviation? mine = spread.Deviations
                .FirstOrDefault(deviation => deviation.MunicipalityId == municipalityId);

            if (mine is null)
            {
                continue;
            }

            deviations.Add(mine.DeviationPercent);

            if (spread.MunicipalitiesReporting < MinimumReportingForRanking)
            {
                continue;
            }

            if (IsSoleHolder(spread, mine.Price, lowest: true))
            {
                cheapest++;
            }
            else if (IsSoleHolder(spread, mine.Price, lowest: false))
            {
                dearest++;
            }
        }

        return new MunicipalityStanding(
            municipalityId,
            cheapest,
            dearest,
            deviations.Count == 0 ? null : Statistics.Round(deviations.Average()));
    }

    /// <summary>Whether <paramref name="price"/> is the one and only lowest or highest in the spread.</summary>
    private static bool IsSoleHolder(CommoditySpread spread, decimal price, bool lowest)
    {
        decimal target = lowest
            ? spread.Deviations.Min(deviation => deviation.Price)
            : spread.Deviations.Max(deviation => deviation.Price);

        return price == target
            && spread.Deviations.Count(deviation => deviation.Price == target) == 1;
    }
}
