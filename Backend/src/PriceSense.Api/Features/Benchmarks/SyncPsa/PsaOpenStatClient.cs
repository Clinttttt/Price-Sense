using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using PriceSense.Api.Infrastructure.Persistence.Seed;

namespace PriceSense.Api.Features.Benchmarks.SyncPsa;

/// <summary>One published provincial figure.</summary>
internal readonly record struct PsaPoint(DateOnly Period, decimal Price);

/// <summary>The outcome of reading one commodity's series.</summary>
internal sealed record PsaSeriesResult(
    string CommodityCode,
    string Label,
    IReadOnlyList<PsaPoint> Points,
    string? Problem);

/// <summary>
/// Reads provincial retail price series from PSA OpenSTAT.
/// </summary>
/// <remarks>
/// <para>
/// OpenSTAT runs PxWeb. Table metadata comes from a <c>GET</c>, data from a <c>POST</c> carrying a
/// dimension query. Three properties of that API shape this client:
/// </para>
/// <list type="bullet">
/// <item>
/// A commodity is addressed by its <em>position</em> in the table's value list, and positions shift if
/// PSA inserts a commodity. So the client resolves the configured label against live metadata on every
/// run and reports a commodity whose label no longer matches, rather than reading whatever now sits at
/// the remembered index.
/// </item>
/// <item>
/// A query is capped at 1,000 cells. One commodity across 9 years and 12 months is 108 cells, so
/// commodities are batched — conservatively, to leave headroom if PSA extends the year range.
/// </item>
/// <item>
/// Rate limit is 10 calls per 10 seconds. The client paces itself rather than relying on retry, since
/// a 429 midway through a sync leaves a partial dataset.
/// </item>
/// </list>
/// <para>
/// It lives beside its only consumer, the sync slice, per the provider-ownership rule. It moves to
/// <c>Infrastructure</c> the day a second feature needs it.
/// </para>
/// </remarks>
internal sealed class PsaOpenStatClient(HttpClient http, ILogger<PsaOpenStatClient> logger)
{
    private const string BasePath = "PXWeb/api/v1/en/DB/2M/2018NEW";

    /// <summary>Commodities per request. 8 × 108 cells leaves room under the 1,000-cell cap.</summary>
    private const int CommoditiesPerRequest = 8;

    /// <summary>Pacing gap. The documented limit is 10 calls per 10 seconds.</summary>
    private static readonly TimeSpan RequestGap = TimeSpan.FromMilliseconds(1_200);

    /// <summary>
    /// Reads every requested series, grouped into as few calls as the cell cap allows.
    /// </summary>
    public async Task<IReadOnlyList<PsaSeriesResult>> ReadAsync(
        IReadOnlyDictionary<string, PsaSeriesRef> wanted,
        CancellationToken cancellationToken)
    {
        var results = new List<PsaSeriesResult>();

        foreach (IGrouping<string, KeyValuePair<string, PsaSeriesRef>> tableGroup in
                 wanted.GroupBy(pair => pair.Value.TableId).OrderBy(group => group.Key))
        {
            PsaTableMetadata? metadata;

            try
            {
                metadata = await ReadMetadataAsync(tableGroup.Key, cancellationToken);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                logger.LogWarning(exception, "PSA table {Table} metadata could not be read.", tableGroup.Key);

                results.AddRange(tableGroup.Select(pair => new PsaSeriesResult(
                    pair.Key, pair.Value.Label, [], $"PSA table {tableGroup.Key} was unreachable.")));

                continue;
            }

            if (metadata is null)
            {
                results.AddRange(tableGroup.Select(pair => new PsaSeriesResult(
                    pair.Key, pair.Value.Label, [], $"PSA table {tableGroup.Key} returned no metadata.")));

                continue;
            }

            // Resolve labels to indices, and separate out the ones PSA no longer publishes under
            // that exact name so they are reported rather than silently skipped.
            var resolved = new List<(string Code, string Label, string Index)>();

            foreach ((string code, PsaSeriesRef reference) in tableGroup)
            {
                string? index = metadata.IndexOfCommodity(reference.Label);

                if (index is null)
                {
                    results.Add(new PsaSeriesResult(
                        code,
                        reference.Label,
                        [],
                        "This commodity label is no longer published in the PSA table. The mapping needs updating."));

                    continue;
                }

                resolved.Add((code, reference.Label, index));
            }

            foreach ((string Code, string Label, string Index)[] batch in resolved.Chunk(CommoditiesPerRequest))
            {
                await Task.Delay(RequestGap, cancellationToken);

                try
                {
                    results.AddRange(await ReadBatchAsync(tableGroup.Key, metadata, batch, cancellationToken));
                }
                catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
                {
                    logger.LogWarning(
                        exception, "PSA data request failed for table {Table}.", tableGroup.Key);

                    results.AddRange(batch.Select(item => new PsaSeriesResult(
                        item.Code, item.Label, [], "The PSA data request failed.")));
                }
            }
        }

        return results;
    }

    private async Task<PsaTableMetadata?> ReadMetadataAsync(string tableId, CancellationToken cancellationToken)
    {
        PsaTableMetadata? metadata = await http.GetFromJsonAsync<PsaTableMetadata>(
            $"{BasePath}/{tableId}.px",
            cancellationToken);

        return metadata;
    }

    private async Task<IReadOnlyList<PsaSeriesResult>> ReadBatchAsync(
        string tableId,
        PsaTableMetadata metadata,
        IReadOnlyList<(string Code, string Label, string Index)> batch,
        CancellationToken cancellationToken)
    {
        // Annual is a separate Period value and must be excluded, or it would be stored as if it
        // were a thirteenth month.
        string[] monthValues = [.. metadata.MonthlyPeriodValues()];
        string[] yearValues = [.. metadata.YearValues()];

        var request = new PsaQueryRequest(
            [
                new PsaQueryItem("Geolocation", new PsaSelection("item", [PsaSeriesMap.SurigaoDelSurCode])),
                new PsaQueryItem("Commodity", new PsaSelection("item", [.. batch.Select(item => item.Index)])),
                new PsaQueryItem("Year", new PsaSelection("item", yearValues)),
                new PsaQueryItem("Period", new PsaSelection("item", monthValues))
            ],
            new PsaResponseFormat("csv"));

        using HttpResponseMessage response = await http.PostAsJsonAsync(
            $"{BasePath}/{tableId}.px",
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        // Read bytes and decode here rather than calling ReadAsStringAsync.
        //
        // PSA declares `charset=Windows-1252`, which .NET Core does not carry by default, so letting
        // HttpClient honour the header throws before a single row is parsed. Latin-1 is byte-identical
        // to Windows-1252 across the printable ASCII range that PSA's labels and numbers occupy, and
        // decoding explicitly means a future encoding change degrades to a mangled label — visible as
        // an unmatched series — rather than a hard failure of the whole sync.
        byte[] bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        string csv = System.Text.Encoding.Latin1.GetString(bytes);

        return PsaCsvReader.Parse(csv, batch);
    }
}

/// <summary>PxWeb table metadata. Only the parts this client needs are modelled.</summary>
internal sealed record PsaTableMetadata(
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("variables")] IReadOnlyList<PsaVariable> Variables)
{
    /// <summary>The value code for a commodity label, or null when the label is not published.</summary>
    public string? IndexOfCommodity(string label)
    {
        PsaVariable? commodity = Variables.FirstOrDefault(variable => variable.Code == "Commodity");

        if (commodity is null)
        {
            return null;
        }

        for (var i = 0; i < commodity.ValueTexts.Count && i < commodity.Values.Count; i++)
        {
            // Ordinal and case-insensitive: PSA labels are stable in wording but have varied in
            // casing between releases.
            if (string.Equals(commodity.ValueTexts[i], label, StringComparison.OrdinalIgnoreCase))
            {
                return commodity.Values[i];
            }
        }

        return null;
    }

    public IEnumerable<string> YearValues() =>
        Variables.FirstOrDefault(variable => variable.Code == "Year")?.Values ?? [];

    /// <summary>Every Period value except the annual aggregate.</summary>
    public IEnumerable<string> MonthlyPeriodValues()
    {
        PsaVariable? period = Variables.FirstOrDefault(variable => variable.Code == "Period");

        if (period is null)
        {
            return [];
        }

        var monthly = new List<string>(12);

        for (var i = 0; i < period.ValueTexts.Count && i < period.Values.Count; i++)
        {
            if (PsaCsvReader.MonthNumber(period.ValueTexts[i]) is not null)
            {
                monthly.Add(period.Values[i]);
            }
        }

        return monthly;
    }
}

internal sealed record PsaVariable(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("values")] IReadOnlyList<string> Values,
    [property: JsonPropertyName("valueTexts")] IReadOnlyList<string> ValueTexts);

internal sealed record PsaQueryRequest(
    [property: JsonPropertyName("query")] IReadOnlyList<PsaQueryItem> Query,
    [property: JsonPropertyName("response")] PsaResponseFormat Response);

internal sealed record PsaQueryItem(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("selection")] PsaSelection Selection);

internal sealed record PsaSelection(
    [property: JsonPropertyName("filter")] string Filter,
    [property: JsonPropertyName("values")] IReadOnlyList<string> Values);

internal sealed record PsaResponseFormat(
    [property: JsonPropertyName("format")] string Format);

/// <summary>
/// Parses PxWeb's wide CSV: two label columns, then one column per year-and-month.
/// </summary>
/// <remarks>
/// The header carries the period as text — <c>"2025 January"</c> — which is what makes this format
/// worth using over the JSON alternatives: the mapping from column to month is stated in the payload
/// rather than inferred from dimension ordering, so a change in PSA's dimension order cannot silently
/// shift every figure by a month.
/// </remarks>
internal static class PsaCsvReader
{
    public static IReadOnlyList<PsaSeriesResult> Parse(
        string csv,
        IReadOnlyList<(string Code, string Label, string Index)> batch)
    {
        string[] lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        if (lines.Length < 2)
        {
            return [.. batch.Select(item => new PsaSeriesResult(
                item.Code, item.Label, [], "PSA returned no rows for this commodity."))];
        }

        string[] header = SplitCsvLine(lines[0]);

        // Columns 0 and 1 are Geolocation and Commodity; the rest are periods.
        var periods = new DateOnly?[header.Length];

        for (var column = 2; column < header.Length; column++)
        {
            periods[column] = ParsePeriodHeader(header[column]);
        }

        var byLabel = new Dictionary<string, List<PsaPoint>>(StringComparer.OrdinalIgnoreCase);

        for (var row = 1; row < lines.Length; row++)
        {
            string[] cells = SplitCsvLine(lines[row]);

            if (cells.Length < 3)
            {
                continue;
            }

            string label = cells[1];

            if (!byLabel.TryGetValue(label, out List<PsaPoint>? points))
            {
                points = [];
                byLabel[label] = points;
            }

            for (var column = 2; column < cells.Length && column < periods.Length; column++)
            {
                if (periods[column] is not { } period)
                {
                    continue;
                }

                // PSA writes ".." for a cell it does not publish. Skipped, never coerced to zero:
                // a zero price would be read as a real observation by every analytic downstream.
                if (!decimal.TryParse(
                        cells[column],
                        NumberStyles.Number,
                        CultureInfo.InvariantCulture,
                        out decimal price) || price <= 0m)
                {
                    continue;
                }

                points.Add(new PsaPoint(period, price));
            }
        }

        return
        [
            .. batch.Select(item =>
            {
                if (!byLabel.TryGetValue(item.Label, out List<PsaPoint>? points) || points.Count == 0)
                {
                    return new PsaSeriesResult(
                        item.Code,
                        item.Label,
                        [],
                        "PSA publishes no figures for this commodity in Surigao del Sur.");
                }

                return new PsaSeriesResult(
                    item.Code,
                    item.Label,
                    [.. points.OrderBy(point => point.Period)],
                    null);
            })
        ];
    }

    /// <summary>Turns a header like <c>2025 January</c> into the first of that month.</summary>
    private static DateOnly? ParsePeriodHeader(string header)
    {
        string[] parts = header.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length != 2 || !int.TryParse(parts[0], out int year))
        {
            return null;
        }

        int? month = MonthNumber(parts[1]);

        return month is null ? null : new DateOnly(year, month.Value, 1);
    }

    /// <summary>
    /// Month number for an English month name, or null for anything else — which is how the
    /// <c>Annual</c> column is excluded.
    /// </summary>
    public static int? MonthNumber(string name) => name.Trim().ToLowerInvariant() switch
    {
        "january" => 1,
        "february" => 2,
        "march" => 3,
        "april" => 4,
        "may" => 5,
        "june" => 6,
        "july" => 7,
        "august" => 8,
        "september" => 9,
        "october" => 10,
        "november" => 11,
        "december" => 12,
        _ => null
    };

    /// <summary>Minimal RFC 4180 split. PSA quotes the label columns, which contain commas.</summary>
    private static string[] SplitCsvLine(string line)
    {
        var cells = new List<string>();
        var current = new System.Text.StringBuilder();
        var inQuotes = false;

        foreach (char character in line.Trim('\r', '\n'))
        {
            switch (character)
            {
                case '"':
                    inQuotes = !inQuotes;
                    break;

                case ',' when !inQuotes:
                    cells.Add(current.ToString().Trim());
                    current.Clear();
                    break;

                default:
                    current.Append(character);
                    break;
            }
        }

        cells.Add(current.ToString().Trim());

        return [.. cells];
    }
}
