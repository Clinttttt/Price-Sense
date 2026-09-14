using System.Globalization;
using System.Text.RegularExpressions;

namespace PriceSense.Api.Features.Benchmarks.SyncDaCaraga;

/// <summary>One commodity row read from a Bantay Presyo bulletin.</summary>
/// <param name="Label">The commodity and specification text exactly as the bulletin printed it.</param>
/// <param name="Unit">The unit the bulletin priced it in.</param>
/// <param name="Low">Lowest price seen in the market that day.</param>
/// <param name="High">Highest price seen.</param>
/// <param name="Prevailing">The price the monitor recorded as prevailing.</param>
/// <param name="Average">The bulletin's own average, which is the figure this platform stores.</param>
public sealed record BulletinRow(
    string Label,
    string Unit,
    decimal Low,
    decimal High,
    decimal Prevailing,
    decimal Average);

/// <summary>Everything one bulletin states about itself, plus the rows it carries.</summary>
public sealed record Bulletin(
    string? Province,
    string? Municipality,
    string? Market,
    DateOnly? MonitoredOn,
    IReadOnlyList<BulletinRow> Rows);

/// <summary>
/// Reads a DA Bantay Presyo retail price bulletin from its extracted text.
/// </summary>
/// <remarks>
/// Split deliberately from the PDF handling. Turning a PDF into lines needs a library; turning those
/// lines into figures is the part that can be wrong in ways nobody notices, so it is a pure function
/// with tests over fixed input, exactly like the PSA CSV reader.
/// <para>
/// A bulletin prints every commodity DA monitors and leaves the price columns blank where a commodity
/// was not traded or not surveyed that day. Those rows are skipped rather than recorded as zero: a
/// blank means "not observed", and the difference matters to every statistic downstream.
/// </para>
/// </remarks>
public static partial class BantayPresyoParser
{
    /// <summary>Units a bulletin is allowed to price in, matched case-insensitively.</summary>
    private static readonly HashSet<string> Units = new(StringComparer.OrdinalIgnoreCase)
    {
        "kg", "pc", "pcs", "piece", "pieces", "litre", "liter", "bundle", "tray", "dozen"
    };

    /// <summary>Parses one bulletin from the lines extracted from its pages, in reading order.</summary>
    public static Bulletin Parse(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        string? province = null;
        string? municipality = null;
        string? market = null;
        DateOnly? monitoredOn = null;
        List<BulletinRow> rows = [];

        foreach (string raw in lines)
        {
            string line = Collapse(raw);

            if (line.Length == 0)
            {
                continue;
            }

            Match header = HeaderField().Match(line);

            if (header.Success)
            {
                string value = header.Groups["value"].Value;

                switch (header.Groups["field"].Value.ToLowerInvariant())
                {
                    case "province":
                        province = value;
                        break;
                    case "municipality/city":
                        municipality = value;
                        break;
                    case "market monitored":
                        market = value;
                        break;
                    case "date of monitoring":
                        monitoredOn = ParseDate(value);
                        break;
                }

                continue;
            }

            if (TryReadRow(line, out BulletinRow? row) && row is not null)
            {
                rows.Add(row);
            }
        }

        return new Bulletin(province, municipality, market, monitoredOn, rows);
    }

    /// <summary>Reads one priced row, or reports false for a heading, a blank row, or noise.</summary>
    public static bool TryReadRow(string line, out BulletinRow? row)
    {
        row = null;

        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        Match match = PricedRow().Match(Collapse(line));

        if (!match.Success)
        {
            return false;
        }

        string unit = match.Groups["unit"].Value;

        if (!Units.Contains(unit))
        {
            return false;
        }

        string label = Collapse(match.Groups["label"].Value);

        if (label.Length == 0)
        {
            return false;
        }

        decimal[] prices = [.. match.Groups["prices"].Value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(token => decimal.Parse(
                token.Replace(",", string.Empty, StringComparison.Ordinal),
                CultureInfo.InvariantCulture))];

        // A bulletin prints low, high, prevailing and average. Anything short of four columns is a
        // partially filled row, and the last figure printed is still the most representative one.
        decimal average = prices[^1];

        if (average <= 0m)
        {
            return false;
        }

        row = new BulletinRow(
            label,
            unit.ToLowerInvariant(),
            prices.Length >= 4 ? prices[0] : average,
            prices.Length >= 4 ? prices[1] : average,
            prices.Length >= 4 ? prices[2] : average,
            average);

        return true;
    }

    /// <summary>
    /// Reads the monitoring date, which the bulletins write in long form.
    /// </summary>
    /// <remarks>
    /// Only the date inside the document is trusted. The file names on DA's server are inconsistent —
    /// one September file is named <c>September-72026</c> — so deriving the date from the URL would
    /// silently misfile observations.
    /// </remarks>
    public static DateOnly? ParseDate(string value)
    {
        string[] formats =
        [
            "MMMM d, yyyy",
            "MMMM dd, yyyy",
            "MMM d, yyyy",
            "MMM dd, yyyy",
            "d MMMM yyyy"
        ];

        return DateOnly.TryParseExact(
            Collapse(value),
            formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateOnly parsed)
            ? parsed
            : null;
    }

    private static string Collapse(string? value) =>
        WhitespaceRun().Replace(value ?? string.Empty, " ").Trim();

    /// <summary>
    /// A data row: a label, then a unit, then between one and four money columns.
    /// </summary>
    /// <remarks>
    /// Anchored on the trailing numbers rather than on column positions, because the extracted text has
    /// no reliable columns — a long specification wraps and pushes everything along. What does hold is
    /// that a priced row ends in numbers and the token before them is the unit.
    /// </remarks>
    [GeneratedRegex(
        @"^(?<label>.*?)\s+(?<unit>[A-Za-z]+)(?<prices>(?:\s+[\d,]+(?:\.\d+)?){1,4})\s*$",
        RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant)]
    private static partial Regex PricedRow();

    [GeneratedRegex(
        @"^(?<field>Province|Municipality/City|Market Monitored|Date of Monitoring)\s*:\s*(?<value>.+?)$",
        RegexOptions.ExplicitCapture | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HeaderField();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceRun();
}
