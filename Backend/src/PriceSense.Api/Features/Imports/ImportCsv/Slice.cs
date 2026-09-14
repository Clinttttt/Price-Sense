using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Domain.Errors;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Authentication;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Imports.ImportCsv;

/// <summary>
/// The file arrives as bytes rather than an <c>IFormFile</c>, keeping the command free of ASP.NET
/// Core types. Bytes rather than a stream because the content is both hashed and parsed, and files
/// are capped well below any size where buffering matters.
/// </summary>
public sealed record Command(
    byte[] Content,
    string FileName,
    string SourceProvider,
    string DatasetVersion,
    ImportMode Mode) : ICommand<Response>;

public sealed record RowErrorResponse(int RowNumber, string Column, string RawValue, string Message);

public sealed record Response(
    Guid ImportId,
    string Status,
    int TotalRows,
    int AcceptedRows,
    int RevisedRows,
    int DuplicateRows,
    int RejectedRows,
    DateOnly? CoverageStart,
    DateOnly? CoverageEnd,
    string ChecksumSha256,
    IReadOnlyList<RowErrorResponse> Errors);

internal sealed class Handler(
    AppDbContext dbContext,
    CurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<Command, Response>
{
    /// <summary>Only the first errors are returned; the rest are persisted for the detail view.</summary>
    private const int MaxReturnedErrors = 50;

    public async Task<Result<Response>> Handle(Command command, CancellationToken cancellationToken)
    {
        string checksum = Convert.ToHexStringLower(SHA256.HashData(command.Content));
        DateTime utcNow = timeProvider.GetUtcNow().UtcDateTime;

        DatasetImport import = DatasetImport.Create(
            command.FileName,
            command.SourceProvider,
            command.DatasetVersion,
            command.Mode,
            checksum,
            currentUser.AuditName,
            utcNow);

        var errors = new List<ImportRowError>();
        List<CsvRow> rows;

        try
        {
            rows = Parse(command.Content, errors);
        }
        catch (Exception exception) when (exception is CsvHelperException or BadDataException)
        {
            import.Fail($"The file could not be read as CSV: {exception.Message}");
            dbContext.DatasetImports.Add(import);
            await dbContext.SaveChangesAsync(cancellationToken);

            return Result<Response>.Failure(DatasetImportErrors.MissingColumns(["a readable CSV header"]));
        }

        if (rows.Count == 0 && errors.Count == 0)
        {
            return Result<Response>.Failure(DatasetImportErrors.NoDataRows);
        }

        Dictionary<string, Commodity> commodities = await LoadCommodityLookupAsync(cancellationToken);
        Dictionary<string, int> municipalities = await LoadMunicipalityLookupAsync(cancellationToken);

        var resolved = new List<(CsvRow Row, Commodity Commodity, int MunicipalityId)>();
        DateOnly currentMonth = DateOnly.FromDateTime(utcNow);
        currentMonth = new DateOnly(currentMonth.Year, currentMonth.Month, 1);

        foreach (CsvRow row in rows)
        {
            if (!commodities.TryGetValue(Normalize(row.CommodityKey), out Commodity? commodity))
            {
                errors.Add(ImportRowError.Create(
                    row.RowNumber, "commodity", row.CommodityKey,
                    "No active commodity matches this code or name. Add the commodity first."));
                continue;
            }

            if (!municipalities.TryGetValue(Normalize(row.MunicipalityKey), out int municipalityId))
            {
                errors.Add(ImportRowError.Create(
                    row.RowNumber, "municipality", row.MunicipalityKey,
                    "Not one of the five CARCANMADCARLAN municipalities."));
                continue;
            }

            if (row.Period > currentMonth)
            {
                errors.Add(ImportRowError.Create(
                    row.RowNumber, "period", row.Period.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                    "An observed price cannot be recorded for a future month."));
                continue;
            }

            // A unit that disagrees with the commodity means the number means something different
            // from the rest of the series, so it is rejected rather than silently stored.
            if (!string.IsNullOrWhiteSpace(row.Unit) &&
                !row.Unit.Trim().Equals(commodity.DefaultUnit, StringComparison.OrdinalIgnoreCase))
            {
                errors.Add(ImportRowError.Create(
                    row.RowNumber, "unit", row.Unit,
                    $"Expected '{commodity.DefaultUnit}' for {commodity.Name}."));
                continue;
            }

            resolved.Add((row, commodity, municipalityId));
        }

        // Later rows win within one file, so a corrected line further down the sheet takes effect.
        var deduplicated = resolved
            .GroupBy(item => (item.Commodity.Id, item.MunicipalityId, item.Row.Period))
            .Select(group => group.Last())
            .ToArray();

        int inFileDuplicates = resolved.Count - deduplicated.Length;

        int accepted = 0;
        int revised = 0;
        int existingDuplicates = 0;

        if (deduplicated.Length > 0)
        {
            DateOnly from = deduplicated.Min(item => item.Row.Period);
            DateOnly to = deduplicated.Max(item => item.Row.Period);

            // One query for the whole window rather than a lookup per row: the unique index makes
            // this a range scan, and it keeps the import a single round trip regardless of file size.
            Dictionary<(int, int, DateOnly), PriceObservation> existing = await dbContext.PriceObservations
                .Where(observation => observation.Period >= from && observation.Period <= to)
                .ToDictionaryAsync(
                    observation => (observation.CommodityId, observation.MunicipalityId, observation.Period),
                    cancellationToken);

            foreach ((CsvRow row, Commodity commodity, int municipalityId) in deduplicated)
            {
                var key = (commodity.Id, municipalityId, row.Period);

                if (existing.TryGetValue(key, out PriceObservation? match))
                {
                    if (command.Mode == ImportMode.Overwrite)
                    {
                        match.Revise(row.Price, row.Unit ?? commodity.DefaultUnit, import.Id, utcNow);
                        revised++;
                    }
                    else
                    {
                        // Counted, never inserted twice. Incremental import is the default so a
                        // monthly upload that overlaps previous periods is harmless.
                        existingDuplicates++;
                    }

                    continue;
                }

                dbContext.PriceObservations.Add(PriceObservation.Create(
                    commodity.Id,
                    municipalityId,
                    row.Period,
                    row.Price,
                    row.Unit ?? commodity.DefaultUnit,
                    import.Id,
                    utcNow));

                accepted++;
            }
        }

        foreach (ImportRowError error in errors)
        {
            import.RowErrors.Add(error);
        }

        DateOnly[] acceptedPeriods = [.. deduplicated.Select(item => item.Row.Period)];

        import.Complete(
            totalRows: rows.Count + errors.Count(error => error.ColumnName == "row"),
            acceptedRows: accepted,
            rejectedRows: errors.Count,
            duplicateRows: existingDuplicates + inFileDuplicates,
            revisedRows: revised,
            coverageStart: acceptedPeriods.Length == 0 ? null : acceptedPeriods.Min(),
            coverageEnd: acceptedPeriods.Length == 0 ? null : acceptedPeriods.Max());

        dbContext.DatasetImports.Add(import);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<Response>.Success(new Response(
            ImportId: import.Id,
            Status: import.Status.ToString(),
            TotalRows: import.TotalRows,
            AcceptedRows: accepted,
            RevisedRows: revised,
            DuplicateRows: import.DuplicateRows,
            RejectedRows: errors.Count,
            CoverageStart: import.CoverageStart,
            CoverageEnd: import.CoverageEnd,
            ChecksumSha256: checksum,
            Errors: [.. errors
                .Take(MaxReturnedErrors)
                .Select(error => new RowErrorResponse(
                    error.RowNumber, error.ColumnName, error.RawValue, error.Message))]));
    }

    private static List<CsvRow> Parse(byte[] content, List<ImportRowError> errors)
    {
        using var stream = new MemoryStream(content);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            // Whitespace and casing in headers vary between sources; the shape of the data does not.
            PrepareHeaderForMatch = args => CsvSchema.NormalizeHeader(args.Header),
            MissingFieldFound = null,
            BadDataFound = null,
            TrimOptions = TrimOptions.Trim,
            DetectDelimiter = true
        });

        csv.Read();
        csv.ReadHeader();

        string[] headers = csv.HeaderRecord ?? [];

        string? periodColumn = Match(headers, CsvSchema.PeriodAliases);
        string? commodityColumn = Match(headers, CsvSchema.CommodityAliases);
        string? municipalityColumn = Match(headers, CsvSchema.MunicipalityAliases);
        string? priceColumn = Match(headers, CsvSchema.PriceAliases);
        string? unitColumn = Match(headers, CsvSchema.UnitAliases);

        var missing = new List<string>();

        if (periodColumn is null) { missing.Add("period/date"); }
        if (commodityColumn is null) { missing.Add("commodity"); }
        if (municipalityColumn is null) { missing.Add("municipality"); }
        if (priceColumn is null) { missing.Add("price"); }

        if (missing.Count > 0)
        {
            throw new CsvHelperException(
                csv.Context,
                $"Missing required column(s): {string.Join(", ", missing)}.");
        }

        var rows = new List<CsvRow>();
        int rowNumber = 0;

        while (csv.Read())
        {
            rowNumber++;

            string? periodRaw = csv.GetField(periodColumn!);
            string? commodityRaw = csv.GetField(commodityColumn!);
            string? municipalityRaw = csv.GetField(municipalityColumn!);
            string? priceRaw = csv.GetField(priceColumn!);
            string? unitRaw = unitColumn is null ? null : csv.GetField(unitColumn);

            // A completely blank line is skipped silently: trailing empty rows are an artefact of
            // spreadsheet exports, not a data error worth reporting.
            if (string.IsNullOrWhiteSpace(periodRaw) &&
                string.IsNullOrWhiteSpace(commodityRaw) &&
                string.IsNullOrWhiteSpace(municipalityRaw) &&
                string.IsNullOrWhiteSpace(priceRaw))
            {
                continue;
            }

            if (!CsvSchema.TryParsePeriod(periodRaw, out DateOnly period))
            {
                errors.Add(ImportRowError.Create(
                    rowNumber, "period", periodRaw,
                    "Could not be read as a month. Use a format such as 2024-01 or January 2024."));
                continue;
            }

            if (!CsvSchema.TryParsePrice(priceRaw, out decimal price))
            {
                errors.Add(ImportRowError.Create(
                    rowNumber, "price", priceRaw,
                    "Could not be read as a price greater than zero."));
                continue;
            }

            if (string.IsNullOrWhiteSpace(commodityRaw))
            {
                errors.Add(ImportRowError.Create(rowNumber, "commodity", commodityRaw, "Required."));
                continue;
            }

            if (string.IsNullOrWhiteSpace(municipalityRaw))
            {
                errors.Add(ImportRowError.Create(rowNumber, "municipality", municipalityRaw, "Required."));
                continue;
            }

            rows.Add(new CsvRow(rowNumber, commodityRaw, municipalityRaw, period, price, unitRaw));
        }

        return rows;
    }

    private static string? Match(string[] headers, string[] aliases) =>
        headers.FirstOrDefault(header => aliases.Contains(CsvSchema.NormalizeHeader(header)));

    private async Task<Dictionary<string, Commodity>> LoadCommodityLookupAsync(CancellationToken cancellationToken)
    {
        List<Commodity> commodities = await dbContext.Commodities
            .Where(commodity => commodity.IsActive)
            .ToListAsync(cancellationToken);

        var lookup = new Dictionary<string, Commodity>();

        // Matched on either the code or the display name, because source files use both.
        foreach (Commodity commodity in commodities)
        {
            lookup.TryAdd(Normalize(commodity.Code), commodity);
            lookup.TryAdd(Normalize(commodity.Name), commodity);
        }

        return lookup;
    }

    private async Task<Dictionary<string, int>> LoadMunicipalityLookupAsync(CancellationToken cancellationToken)
    {
        List<Municipality> municipalities = await dbContext.Municipalities
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var lookup = new Dictionary<string, int>();

        foreach (Municipality municipality in municipalities)
        {
            lookup.TryAdd(Normalize(municipality.Code), municipality.Id);
            lookup.TryAdd(Normalize(municipality.Name), municipality.Id);
            lookup.TryAdd(Normalize(municipality.Slug), municipality.Id);
        }

        return lookup;
    }

    private static string Normalize(string value) =>
        new string([.. value.Where(char.IsLetterOrDigit)]).ToUpperInvariant();
}

internal sealed class Endpoint : IEndpoint
{
    private const long MaxUploadBytes = 5 * 1024 * 1024;

    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("/api/imports/csv", async (
                IFormFile file,
                string? sourceProvider,
                string? datasetVersion,
                string? mode,
                ICommandHandler<Command, Response> handler,
                CancellationToken cancellationToken) =>
            {
                if (file is null || file.Length == 0)
                {
                    return Results.Problem(
                        title: "Validation failed",
                        detail: DatasetImportErrors.FileMissing.Description,
                        statusCode: StatusCodes.Status400BadRequest);
                }

                if (file.Length > MaxUploadBytes)
                {
                    return Results.Problem(
                        title: "Validation failed",
                        detail: DatasetImportErrors.FileTooLarge(MaxUploadBytes).Description,
                        statusCode: StatusCodes.Status400BadRequest);
                }

                string extension = Path.GetExtension(file.FileName);

                if (!extension.Equals(".csv", StringComparison.OrdinalIgnoreCase))
                {
                    return Results.Problem(
                        title: "Validation failed",
                        detail: DatasetImportErrors.UnsupportedExtension(extension).Description,
                        statusCode: StatusCodes.Status400BadRequest);
                }

                using var buffer = new MemoryStream();
                await file.CopyToAsync(buffer, cancellationToken);

                var command = new Command(
                    Content: buffer.ToArray(),
                    FileName: Path.GetFileName(file.FileName),
                    SourceProvider: string.IsNullOrWhiteSpace(sourceProvider) ? "Unspecified" : sourceProvider,
                    DatasetVersion: string.IsNullOrWhiteSpace(datasetVersion) ? "n/a" : datasetVersion,
                    Mode: Enum.TryParse(mode, ignoreCase: true, out ImportMode parsed)
                        ? parsed
                        : ImportMode.SkipDuplicates);

                Result<Response> result = await handler.Handle(command, cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("ImportCsv")
            .WithTags("Imports")
            .RequireAuthorization(Policies.ManageData)
            .DisableAntiforgery()
            .Produces<Response>()
            .ProducesProblem(StatusCodes.Status400BadRequest);
}
