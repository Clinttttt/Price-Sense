using PriceSense.Api.Domain;

namespace PriceSense.Api.Tests.Domain;

/// <summary>
/// Pins the municipal reference figures to the primary PSA source.
/// </summary>
/// <remarks>
/// These are not tautological tests. The land areas originally carried here were PSA's 2015 Census
/// Report No. 3 figures, which PSA has since restated substantially — Carmen 160.01 against 291.44.
/// The stale vintage was detected because PSA publishes population density beside the area, and only
/// the current areas reproduce it. Household counts were also out for all five. Sources:
/// OpenSTAT <c>0131A6DTHP2</c> (2024 Census, Region XIII), <c>0221A6DLPD0</c> (land area and density),
/// and the 2023 City- and Municipal-Level Poverty Estimates for the poverty interval. This file exists
/// so a future edit cannot quietly reintroduce a superseded or unsourced figure.
/// </remarks>
public sealed class MunicipalityReferenceTests
{
    /// <summary>Population, households, barangays and land area, read from the PSA tables named above.</summary>
    public static TheoryData<int, string, int, int, int, decimal, int> Verified() => new()
    {
        // id, name, population, households, barangays, land area km², PSA published density
        { Municipality.Carrascal, "Carrascal", 25_672, 5_943, 14, 330.65m, 78 },
        { Municipality.Cantilan, "Cantilan", 34_233, 8_092, 17, 169.84m, 202 },
        { Municipality.Madrid, "Madrid", 16_872, 4_270, 14, 122.79m, 137 },
        { Municipality.Carmen, "Carmen", 11_859, 2_723, 8, 291.44m, 41 },
        { Municipality.Lanuza, "Lanuza", 13_750, 3_372, 13, 292.27m, 47 }
    };

    [Theory]
    [MemberData(nameof(Verified))]
    public void Reference_figures_match_the_primary_psa_tables(
        int id,
        string name,
        int population,
        int households,
        int barangays,
        decimal landArea,
        int publishedDensity)
    {
        Municipality municipality = Municipality.All.Single(candidate => candidate.Id == id);

        Assert.Equal(name, municipality.Name);
        Assert.Equal(population, municipality.Population);
        Assert.Equal(households, municipality.Households);
        Assert.Equal(barangays, municipality.Barangays);
        Assert.Equal(landArea, municipality.LandAreaSqKm);

        // The consistency check that caught the original error. PSA publishes density alongside area,
        // and population divided by a correct area reproduces it; a wrong area does not.
        Assert.Equal(publishedDensity, (int)Math.Round(municipality.PopulationDensity, 0, MidpointRounding.AwayFromZero));
    }

    [Fact]
    public void There_are_exactly_five_municipalities()
    {
        Assert.Equal(5, Municipality.All.Count);
    }

    [Fact]
    public void Identifiers_codes_and_slugs_are_unique()
    {
        Assert.Equal(5, Municipality.All.Select(item => item.Id).Distinct().Count());
        Assert.Equal(5, Municipality.All.Select(item => item.Code).Distinct().Count());
        Assert.Equal(5, Municipality.All.Select(item => item.Slug).Distinct().Count());
        Assert.Equal(5, Municipality.All.Select(item => item.PsgcCode).Distinct().Count());
    }

    [Fact]
    public void Every_psgc_code_is_a_ten_digit_surigao_del_sur_code()
    {
        // Surigao del Sur is province 68 in region 16, so every municipal code starts 1606.
        foreach (Municipality municipality in Municipality.All)
        {
            Assert.Matches(@"^1606\d{6}$", municipality.PsgcCode);
        }
    }

    [Fact]
    public void Slugs_are_url_safe_and_derived_from_the_name()
    {
        foreach (Municipality municipality in Municipality.All)
        {
            Assert.Matches("^[a-z-]+$", municipality.Slug);
            Assert.Equal(municipality.Name.ToLowerInvariant(), municipality.Slug);
        }
    }

    [Fact]
    public void Every_municipality_is_coastal()
    {
        // All five front either the Philippine Sea or Lanuza Bay. If one ever reads as inland, the
        // reference data has been edited without a source.
        foreach (Municipality municipality in Municipality.All)
        {
            Assert.Contains(municipality.CoastalWaters, new[] { "Philippine Sea", "Lanuza Bay" });
        }
    }

    [Fact]
    public void Poverty_incidence_is_a_plausible_percentage()
    {
        foreach (Municipality municipality in Municipality.All)
        {
            Assert.InRange(municipality.PovertyIncidencePercent, 0m, 100m);
        }
    }

    /// <summary>PSA's published 90% interval for the 2023 small-area poverty estimate.</summary>
    public static TheoryData<int, decimal, decimal, decimal> PovertyIntervals() => new()
    {
        // id, incidence, lower 90%, upper 90%
        { Municipality.Carrascal, 10.68m, 7.40m, 13.95m },
        { Municipality.Cantilan, 12.31m, 10.28m, 14.34m },
        { Municipality.Madrid, 12.10m, 9.62m, 14.58m },
        { Municipality.Carmen, 18.33m, 12.95m, 23.71m },
        { Municipality.Lanuza, 17.55m, 13.82m, 21.28m }
    };

    [Theory]
    [MemberData(nameof(PovertyIntervals))]
    public void Poverty_interval_matches_the_published_estimate(int id, decimal incidence, decimal lower, decimal upper)
    {
        Municipality municipality = Municipality.All.Single(candidate => candidate.Id == id);

        Assert.Equal(incidence, municipality.PovertyIncidencePercent);
        Assert.Equal(lower, municipality.PovertyIncidenceLower90);
        Assert.Equal(upper, municipality.PovertyIncidenceUpper90);

        // The point estimate must sit inside its own interval, which catches a mismatched paste.
        Assert.InRange(municipality.PovertyIncidencePercent, lower, upper);
    }

    [Fact]
    public void Poverty_intervals_overlap_so_the_five_cannot_be_ranked()
    {
        // Carrascal, Madrid and Cantilan have point estimates 10.68, 12.10 and 12.31, which look like a
        // ranking but are not one: their intervals all overlap. This test states the fact so nobody adds
        // a "poorest municipality" ordering to the UI believing the data supports it.
        Municipality carrascal = Municipality.All.Single(item => item.Id == Municipality.Carrascal);
        Municipality cantilan = Municipality.All.Single(item => item.Id == Municipality.Cantilan);
        Municipality madrid = Municipality.All.Single(item => item.Id == Municipality.Madrid);

        Assert.True(carrascal.PovertyIncidenceUpper90 > cantilan.PovertyIncidenceLower90);
        Assert.True(carrascal.PovertyIncidenceUpper90 > madrid.PovertyIncidenceLower90);
        Assert.True(madrid.PovertyIncidenceUpper90 > cantilan.PovertyIncidenceLower90);
    }

    [Fact]
    public void Carmen_is_the_surigao_del_sur_carmen_not_the_agusan_del_norte_one()
    {
        // Caraga has two municipalities named Carmen. Confusing them would put a population of 23,304
        // and a different land area on this profile, and nothing else would flag it.
        Municipality carmen = Municipality.All.Single(item => item.Name == "Carmen");

        Assert.Equal("1606806000", carmen.PsgcCode);
        Assert.Equal(11_859, carmen.Population);
        Assert.NotEqual(23_304, carmen.Population);
    }

    [Fact]
    public void The_cluster_total_is_the_sum_of_the_five()
    {
        // PSA publishes the five figures individually and not this aggregate, so anywhere it is shown
        // must be labelled as computed. This pins the arithmetic — which is worth pinning: the research
        // brief that fed this project stated 102,286, off by 100, and had flagged the figure as its own
        // arithmetic rather than a published one. It was right to flag it.
        Assert.Equal(102_386, Municipality.All.Sum(item => item.Population));
    }
}
