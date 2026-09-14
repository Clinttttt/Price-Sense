using System.Globalization;

namespace PriceSense.Api.Features.Imports.ImportCsv;

/// <summary>One parsed source row, before it is matched against reference data.</summary>
internal sealed record CsvRow(
    int RowNumber,
    string CommodityKey,
    string MunicipalityKey,
    DateOnly Period,
    decimal Price,
    string? Unit);

/// <summary>
/// Normalises the shapes a real spreadsheet arrives in.
/// </summary>
/// <remarks>
/// Column names, month formats, and thousands separators all vary between offices, and rejecting a
/// file because a header said "Date" instead of "Period" would make the importer unusable. What is
/// <em>not</em> flexible is the set of required fields and the requirement that a price be a positive
/// number — silent coercion there would corrupt the history.
/// </remarks>
internal static class CsvSchema
{
    public static readonly string[] PeriodAliases = ["period", "date", "month", "monthyear", "yearmonth"];
    public static readonly string[] CommodityAliases = ["commodity", "commoditycode", "item", "product"];
    public static readonly string[] MunicipalityAliases = ["municipality", "municipalitycode", "lgu", "town", "location"];
    public static readonly string[] PriceAliases = ["price", "amount", "value", "retailprice", "unitprice"];
    public static readonly string[] UnitAliases = ["unit", "uom", "measure"];

    /// <summary>Accepted month formats, most specific first.</summary>
    private static readonly string[] PeriodFormats =
    [
        "yyyy-MM-dd", "yyyy/MM/dd", "yyyy-MM", "yyyy/MM", "yyyyMM",
        "MMM yyyy", "MMMM yyyy", "MMM-yyyy", "MMMM-yyyy",
        "MM-yyyy", "MM/yyyy", "M/yyyy",
        "dd/MM/yyyy", "d/M/yyyy", "MM/dd/yyyy"
    ];

    /// <summary>Strips case, spaces, and punctuation so header matching is forgiving.</summary>
    public static string NormalizeHeader(string header) =>
        new string([.. header.Where(char.IsLetterOrDigit)]).ToLowerInvariant();

    public static bool TryParsePeriod(string? value, out DateOnly period)
    {
        period = default;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        string trimmed = value.Trim();

        if (DateOnly.TryParseExact(
                trimmed,
                PeriodFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateOnly exact))
        {
            period = new DateOnly(exact.Year, exact.Month, 1);
            return true;
        }

        // "Jan 2024" and similar land here when the culture's abbreviation differs slightly.
        if (DateTime.TryParse(
                trimmed,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime parsed))
        {
            period = new DateOnly(parsed.Year, parsed.Month, 1);
            return true;
        }

        return false;
    }

    public static bool TryParsePrice(string? value, out decimal price)
    {
        price = 0m;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        // Currency symbols and thousands separators are common in exported spreadsheets.
        string cleaned = new([.. value.Where(character =>
            char.IsDigit(character) || character is '.' or '-')]);

        return decimal.TryParse(
                   cleaned,
                   NumberStyles.Number,
                   CultureInfo.InvariantCulture,
                   out price)
               && price > 0m;
    }
}
