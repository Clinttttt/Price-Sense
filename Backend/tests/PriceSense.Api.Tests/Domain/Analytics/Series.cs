using PriceSense.Api.Domain.Analytics;

namespace PriceSense.Api.Tests.Domain.Analytics;

/// <summary>
/// Builders for literal price series. Tests state data inline so an expected value can be checked
/// by hand against the formula rather than against the implementation's own output.
/// </summary>
internal static class Series
{
    /// <summary>Consecutive monthly observations starting at the given year and month.</summary>
    public static PricePoint[] Monthly(int startYear, int startMonth, params decimal[] prices)
    {
        var start = new DateOnly(startYear, startMonth, 1);

        return [.. prices.Select((price, index) => new PricePoint(start.AddMonths(index), price))];
    }

    /// <summary>
    /// Repeats a 12-value calendar-year pattern for <paramref name="years"/> years, starting in
    /// January of <paramref name="startYear"/>.
    /// </summary>
    public static PricePoint[] Repeating(int startYear, int years, params decimal[] twelveMonths)
    {
        if (twelveMonths.Length != 12)
        {
            throw new ArgumentException("A calendar-year pattern needs exactly 12 values.", nameof(twelveMonths));
        }

        var points = new List<PricePoint>(years * 12);

        for (int year = 0; year < years; year++)
        {
            for (int month = 1; month <= 12; month++)
            {
                points.Add(new PricePoint(new DateOnly(startYear + year, month, 1), twelveMonths[month - 1]));
            }
        }

        return [.. points];
    }

    /// <summary>An arithmetic ramp: <paramref name="count"/> months rising by <paramref name="step"/>.</summary>
    public static PricePoint[] Linear(int startYear, int startMonth, decimal first, decimal step, int count)
    {
        var start = new DateOnly(startYear, startMonth, 1);

        return [.. Enumerable
            .Range(0, count)
            .Select(index => new PricePoint(start.AddMonths(index), first + (step * index)))];
    }

    /// <summary>A flat series, for degenerate-case tests.</summary>
    public static PricePoint[] Flat(int startYear, int startMonth, decimal price, int count) =>
        Linear(startYear, startMonth, price, 0m, count);

    /// <summary>
    /// Builds a series from an explicit sequence of month-over-month percent changes, so a test can
    /// state the exact return distribution an analytic will see rather than reverse-engineering it
    /// from prices. Full decimal precision is kept, so the derived returns match the inputs.
    /// </summary>
    public static PricePoint[] FromReturns(
        int startYear,
        int startMonth,
        decimal startPrice,
        params double[] percentChanges)
    {
        var start = new DateOnly(startYear, startMonth, 1);
        var points = new List<PricePoint>(percentChanges.Length + 1) { new(start, startPrice) };
        decimal price = startPrice;

        for (int index = 0; index < percentChanges.Length; index++)
        {
            price *= 1m + ((decimal)percentChanges[index] / 100m);
            points.Add(new PricePoint(start.AddMonths(index + 1), price));
        }

        return [.. points];
    }
}
