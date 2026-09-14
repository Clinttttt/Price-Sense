using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Domain.Errors;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Imports.GetTemplate;

public enum TemplateVariant
{
    /// <summary>
    /// Every active commodity for the chosen municipality and month, pre-filled except the price.
    /// </summary>
    CollectionSheet = 0,

    /// <summary>Header row plus a few worked example rows, for building a file from scratch.</summary>
    Blank = 1
}

public sealed record Query(
    DateOnly? Period,
    int? MunicipalityId,
    TemplateVariant Variant) : IQuery<Response>;

public sealed record Response(string FileName, string Csv);

/// <summary>
/// Produces a CSV that the importer is guaranteed to accept.
/// </summary>
/// <remarks>
/// The importer is deliberately forgiving about column names and month formats, but "forgiving" still
/// leaves an encoder guessing which commodity codes and municipality names exist, and a rejected row
/// costs a round trip to find out. Handing back a sheet with the commodity, municipality, period and
/// unit already filled and only the price column empty removes that whole class of error: the format
/// cannot drift because the platform generated it, and the commodity list cannot be wrong because it
/// came from the same table the importer matches against.
/// <para>
/// It doubles as the field collection sheet — one row per commodity in market order, which is the
/// order someone actually walks a market in.
/// </para>
/// </remarks>
internal sealed class Handler(AppDbContext dbContext, TimeProvider timeProvider)
    : IQueryHandler<Query, Response>
{
    public async Task<Result<Response>> Handle(Query query, CancellationToken cancellationToken)
    {
        if (query.Variant == TemplateVariant.Blank)
        {
            return Result<Response>.Success(new Response(
                "pricesense-import-template.csv",
                BlankTemplate()));
        }

        DateOnly period = query.Period is null
            ? DefaultPeriod()
            : PriceObservation.NormalizePeriod(query.Period.Value);

        List<Municipality> municipalities = await dbContext.Municipalities
            .AsNoTracking()
            .Where(municipality => query.MunicipalityId == null || municipality.Id == query.MunicipalityId)
            .OrderBy(municipality => municipality.Id)
            .ToListAsync(cancellationToken);

        if (municipalities.Count == 0)
        {
            return Result<Response>.Failure(MunicipalityErrors.NotFound(query.MunicipalityId ?? 0));
        }

        var commodities = await dbContext.Commodities
            .AsNoTracking()
            .Where(commodity => commodity.IsActive)
            .OrderBy(commodity => commodity.Category)
            .ThenBy(commodity => commodity.DisplayOrder)
            .Select(commodity => new
            {
                commodity.Code,
                commodity.Name,
                commodity.LocalName,
                commodity.Category,
                commodity.DefaultUnit
            })
            .ToListAsync(cancellationToken);

        if (commodities.Count == 0)
        {
            return Result<Response>.Failure(
                AnalyticsErrors.NoObservations("any commodity", "the catalogue"));
        }

        var csv = new StringBuilder();

        // Reference columns come after the four the importer reads, so they are ignored on upload but
        // still visible to whoever fills the sheet in.
        csv.AppendLine("Period,Commodity,Municipality,Price,Unit,CommodityName,LocalName,Category");

        foreach (Municipality municipality in municipalities)
        {
            foreach (var commodity in commodities)
            {
                csv.Append(period.ToString("yyyy-MM", CultureInfo.InvariantCulture)).Append(',')
                    .Append(commodity.Code).Append(',')
                    .Append(municipality.Name).Append(',')
                    // Price left empty on purpose: this is what the encoder fills.
                    .Append(',')
                    .Append(commodity.DefaultUnit).Append(',')
                    .Append(Escape(commodity.Name)).Append(',')
                    .Append(Escape(commodity.LocalName ?? string.Empty)).Append(',')
                    .Append(commodity.Category)
                    .AppendLine();
            }
        }

        string scope = query.MunicipalityId is null
            ? "carcanmadcarlan"
            : municipalities[0].Slug;

        string fileName =
            $"pricesense-collection-sheet-{scope}-{period.ToString("yyyy-MM", CultureInfo.InvariantCulture)}.csv";

        return Result<Response>.Success(new Response(fileName, csv.ToString()));
    }

    /// <summary>
    /// The month after the latest observation on record, which is the one an encoder is most likely
    /// collecting. Falls back to the current month on an empty database.
    /// </summary>
    private DateOnly DefaultPeriod()
    {
        DateOnly? latest = dbContext.PriceObservations
            .Max(observation => (DateOnly?)observation.Period);

        if (latest is not null)
        {
            return latest.Value.AddMonths(1);
        }

        DateOnly today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        return new DateOnly(today.Year, today.Month, 1);
    }

    private static string BlankTemplate()
    {
        var csv = new StringBuilder();

        csv.AppendLine("Period,Commodity,Municipality,Price,Unit");
        csv.AppendLine("2026-09,RICE_REGULAR,Cantilan,42.50,kg");
        csv.AppendLine("2026-09,FSH_GALUNGGONG,Lanuza,195.00,kg");
        csv.AppendLine("2026-09,EGG_CHICKEN_MED,Madrid,8.75,piece");
        csv.AppendLine("2026-09,CMC_COCONUT_MATURED,Carrascal,27.00,piece");

        return csv.ToString();
    }

    /// <summary>Minimal RFC 4180 quoting for the reference columns, which contain commas.</summary>
    private static string Escape(string value) =>
        value.Contains(',') || value.Contains('"')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/api/imports/template", async (
                DateOnly? period,
                int? municipalityId,
                string? variant,
                IQueryHandler<Query, Response> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new Query(
                    period,
                    municipalityId,
                    string.Equals(variant, "blank", StringComparison.OrdinalIgnoreCase)
                        ? TemplateVariant.Blank
                        : TemplateVariant.CollectionSheet);

                Result<Response> result = await handler.Handle(query, cancellationToken);

                if (result.IsFailure)
                {
                    return result.ToHttpResult();
                }

                // A UTF-8 BOM so Excel opens the file in the right encoding instead of mangling the
                // peso sign and any accented local name.
                byte[] content = [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(result.Value.Csv)];

                return Results.File(content, "text/csv", result.Value.FileName);
            })
            .WithName("GetImportTemplate")
            .WithTags("Imports")
            // Public: the template exposes only the commodity list, which is already public, and
            // requiring a token to see the expected format would help nobody.
            .AllowAnonymous()
            .Produces(StatusCodes.Status200OK, contentType: "text/csv")
            .ProducesProblem(StatusCodes.Status404NotFound);
}
