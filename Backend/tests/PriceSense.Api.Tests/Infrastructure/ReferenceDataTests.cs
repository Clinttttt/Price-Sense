using PriceSense.Api.Domain;
using PriceSense.Api.Infrastructure.Persistence.Seed;

namespace PriceSense.Api.Tests.Infrastructure;

/// <summary>
/// Integrity of the reference data the whole platform is built on.
/// </summary>
/// <remarks>
/// These are the cheapest high-value tests in the suite. The catalogue and the PSA mapping are hand-
/// maintained tables of strings, and a single typo in either is invisible at compile time but breaks
/// something real: a duplicate code silently drops a commodity, a wrong unit makes a figure
/// incomparable, and a mistyped PSA label means a commodity is quietly reported as having no
/// provincial benchmark when it has one.
/// </remarks>
public sealed class ReferenceDataTests
{
    /// <summary>The complete official unit vocabulary. Nothing else may appear.</summary>
    private static readonly string[] AllowedUnits = ["kg", "piece", "litre"];

    [Fact]
    public void Commodity_codes_are_unique()
    {
        string[] duplicates =
        [
            .. CommodityCatalog.All
                .GroupBy(seed => seed.Code, StringComparer.Ordinal)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
        ];

        Assert.Empty(duplicates);
    }

    [Fact]
    public void Commodity_names_are_unique()
    {
        // Two commodities with the same official description cannot be told apart in a dropdown or a
        // collection sheet.
        string[] duplicates =
        [
            .. CommodityCatalog.All
                .GroupBy(seed => seed.Name, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
        ];

        Assert.Empty(duplicates);
    }

    [Fact]
    public void Codes_survive_normalisation_unchanged()
    {
        // Import matches on the normalised code. A code that changes under normalisation would be
        // stored one way and looked up another.
        foreach (CommoditySeed seed in CommodityCatalog.All)
        {
            Assert.Equal(seed.Code, Commodity.Normalize(seed.Code));
        }
    }

    [Fact]
    public void Only_the_official_units_are_used()
    {
        string[] offenders =
        [
            .. CommodityCatalog.All
                .Where(seed => !AllowedUnits.Contains(seed.Unit, StringComparer.Ordinal))
                .Select(seed => $"{seed.Code} -> '{seed.Unit}'")
        ];

        Assert.Empty(offenders);
    }

    [Fact]
    public void No_commodity_uses_a_bundle_unit()
    {
        // Officially there is no bundle unit: bundled greens are priced per kilogram with the bundle
        // count recorded as a specification. This asserts that decision stays made.
        string[] offenders =
        [
            .. CommodityCatalog.All
                .Where(seed => seed.Unit.Contains("bundle", StringComparison.OrdinalIgnoreCase)
                               || seed.Unit.Contains("tali", StringComparison.OrdinalIgnoreCase)
                               || seed.Unit.Contains("tray", StringComparison.OrdinalIgnoreCase))
                .Select(seed => seed.Code)
        ];

        Assert.Empty(offenders);
    }

    [Fact]
    public void Only_eggs_and_coconut_are_priced_per_piece()
    {
        string[] perPiece =
        [
            .. CommodityCatalog.All
                .Where(seed => seed.Unit == "piece")
                .Select(seed => seed.Code)
                .Order()
        ];

        Assert.Equal(["CMC_COCONUT_MATURED", "CMC_COCONUT_YOUNG", "EGG_CHICKEN_MED"], perPiece);
    }

    [Fact]
    public void Every_base_price_is_positive()
    {
        // A zero or negative base would generate an invalid observation and the entity would throw
        // during seeding.
        Assert.Empty(CommodityCatalog.All.Where(seed => seed.BasePrice <= 0m).Select(seed => seed.Code));
    }

    [Fact]
    public void Every_peak_month_is_a_real_month()
    {
        Assert.Empty(CommodityCatalog.All
            .Where(seed => seed.PeakMonth is < 1 or > 12)
            .Select(seed => seed.Code));
    }

    [Fact]
    public void Volatility_parameters_are_within_a_sane_range()
    {
        // Above roughly 25% monthly the generated walk stops resembling a price series at all.
        Assert.Empty(CommodityCatalog.All
            .Where(seed => seed.VolatilityPercent is <= 0 or > 25)
            .Select(seed => $"{seed.Code} -> {seed.VolatilityPercent}"));
    }

    [Fact]
    public void All_five_municipalities_have_a_price_factor()
    {
        foreach (Municipality municipality in Municipality.All)
        {
            Assert.True(
                CommodityCatalog.MunicipalityPriceFactor.ContainsKey(municipality.Id),
                $"{municipality.Name} has no price factor.");
        }

        Assert.Equal(Municipality.All.Count, CommodityCatalog.MunicipalityPriceFactor.Count);
    }

    // ── PSA mapping ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Every_psa_mapping_points_at_a_commodity_that_exists()
    {
        // A mapping for a code that was renamed or removed would never be applied, and the commodity
        // would silently show as having no benchmark.
        HashSet<string> codes = [.. CommodityCatalog.All.Select(seed => seed.Code)];

        string[] orphans =
        [
            .. PsaSeriesMap.ByCommodityCode.Keys.Where(code => !codes.Contains(code))
        ];

        Assert.Empty(orphans);
    }

    [Fact]
    public void Psa_labels_are_unique_within_a_table()
    {
        // Two commodities mapped to one PSA series would both display the same benchmark, and one of
        // them would be wrong.
        string[] duplicates =
        [
            .. PsaSeriesMap.ByCommodityCode.Values
                .GroupBy(reference => (reference.TableId, reference.Label), TupleComparer.Instance)
                .Where(group => group.Count() > 1)
                .Select(group => $"{group.Key.TableId} / {group.Key.Label}")
        ];

        Assert.Empty(duplicates);
    }

    [Fact]
    public void Every_psa_table_id_looks_like_a_real_openstat_table()
    {
        string[] offenders =
        [
            .. PsaSeriesMap.ByCommodityCode.Values
                .Select(reference => reference.TableId)
                .Distinct()
                .Where(id => !id.StartsWith("0042M4ARN", StringComparison.Ordinal) || id.Length != 11)
        ];

        Assert.Empty(offenders);
    }

    [Fact]
    public void Psa_labels_carry_a_unit_suffix()
    {
        // Every PSA commodity label ends in its unit. A label missing one is almost certainly
        // truncated, and a truncated label will not match.
        string[] offenders =
        [
            .. PsaSeriesMap.ByCommodityCode
                .Where(pair => !pair.Value.Label.EndsWith(" 1 KG", StringComparison.Ordinal)
                               && !pair.Value.Label.EndsWith(" 1 PC", StringComparison.Ordinal))
                .Select(pair => $"{pair.Key} -> '{pair.Value.Label}'")
        ];

        Assert.Empty(offenders);
    }

    [Fact]
    public void Psa_unit_suffix_agrees_with_the_catalogue_unit()
    {
        // If PSA prices something per piece and the catalogue says per kilogram, the benchmark and the
        // municipal figure are not comparable and the deviation shown would be meaningless.
        var offenders = new List<string>();

        foreach (CommoditySeed seed in CommodityCatalog.All)
        {
            PsaSeriesRef? reference = PsaSeriesMap.For(seed.Code);

            if (reference is null)
            {
                continue;
            }

            bool psaPerPiece = reference.Label.EndsWith(" 1 PC", StringComparison.Ordinal);
            bool cataloguePerPiece = seed.Unit == "piece";

            if (psaPerPiece != cataloguePerPiece)
            {
                offenders.Add($"{seed.Code}: catalogue '{seed.Unit}' vs PSA '{reference.Label}'");
            }
        }

        Assert.Empty(offenders);
    }

    [Fact]
    public void A_commodity_claiming_a_provincial_benchmark_has_a_psa_mapping()
    {
        // The tier drives what the UI says. Claiming a PSA benchmark without a mapping would put a
        // "PSA benchmark" badge on a commodity that can never have one.
        string[] offenders =
        [
            .. CommodityCatalog.All
                .Where(seed => seed.Tier == MonitoringTier.ProvincialBenchmark
                               && PsaSeriesMap.For(seed.Code) is null)
                .Select(seed => seed.Code)
        ];

        Assert.Empty(offenders);
    }

    [Fact]
    public void A_regulatory_reference_commodity_has_no_psa_mapping()
    {
        // Sugar and cooking oil are DTI scope. Mapping them to a PSA fresh-commodity series would be
        // an approximation dressed as a benchmark.
        string[] offenders =
        [
            .. CommodityCatalog.All
                .Where(seed => seed.Tier == MonitoringTier.RegulatoryReference
                               && PsaSeriesMap.For(seed.Code) is not null)
                .Select(seed => seed.Code)
        ];

        Assert.Empty(offenders);
    }

    [Fact]
    public void The_mapped_count_matches_the_catalogue()
    {
        // Pins the documented figure: 56 of 58 commodities map to a PSA series.
        int mapped = CommodityCatalog.All.Count(seed => PsaSeriesMap.For(seed.Code) is not null);

        Assert.Equal(PsaSeriesMap.ByCommodityCode.Count, mapped);
        Assert.Equal(CommodityCatalog.All.Count - 2, mapped);
    }

    [Fact]
    public void The_surigao_del_sur_geolocation_code_is_the_documented_one()
    {
        // Read from the live OpenSTAT Geolocation dimension. Getting this wrong would silently
        // benchmark against a different province.
        Assert.Equal("166800000", PsaSeriesMap.SurigaoDelSurCode);
    }

    private sealed class TupleComparer : IEqualityComparer<(string TableId, string Label)>
    {
        public static readonly TupleComparer Instance = new();

        public bool Equals((string TableId, string Label) left, (string TableId, string Label) right) =>
            string.Equals(left.TableId, right.TableId, StringComparison.Ordinal) &&
            string.Equals(left.Label, right.Label, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((string TableId, string Label) value) =>
            HashCode.Combine(value.TableId, value.Label.ToUpperInvariant());
    }
}
