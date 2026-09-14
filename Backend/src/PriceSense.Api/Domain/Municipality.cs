namespace PriceSense.Api.Domain;

/// <summary>
/// One of the five CARCANMADCARLAN municipalities in Surigao del Sur, Caraga Region (XIII).
/// </summary>
/// <remarks>
/// Fixed reference data: seeded by migration and not editable through the API. Expansion to other
/// municipalities is an insert, not a schema change.
/// <para>
/// CARCANMADCARLAN is a real, currently-used name for these exact five municipalities. It is a
/// service and settlement cluster — <em>not</em> an inter-LGU alliance. The formal coastal-resource
/// body for this coast is the Lanuza Bay Development Alliance, whose membership differs, so nothing
/// here should describe the five as a governance unit.
/// </para>
/// </remarks>
public sealed class Municipality
{
    // Stable identifiers, referenced by seeded data and by the frontend, so they are assigned
    // explicitly rather than left to an identity column.
    public const int Carrascal = 1;
    public const int Cantilan = 2;
    public const int Madrid = 3;
    public const int Carmen = 4;
    public const int Lanuza = 5;

    private Municipality()
    {
        Code = string.Empty;
        Name = string.Empty;
        Slug = string.Empty;
        PsgcCode = string.Empty;
        IncomeClass = string.Empty;
        CoastalWaters = string.Empty;
    }

    public int Id { get; private set; }

    /// <summary>Short uppercase code used in CSV imports, e.g. <c>CTL</c>.</summary>
    public string Code { get; private set; }

    public string Name { get; private set; }

    /// <summary>URL-safe identifier used by the frontend.</summary>
    public string Slug { get; private set; }

    /// <summary>Philippine Standard Geographic Code, the official identifier for the LGU.</summary>
    public string PsgcCode { get; private set; }

    /// <summary>2024 POPCEN population (reference date 01 July 2024), PSA.</summary>
    public int Population { get; private set; }

    /// <summary>2024 POPCEN household count, PSA.</summary>
    public int Households { get; private set; }

    /// <summary>
    /// Land area in square kilometres, as published by PSA alongside the 2024 census.
    /// </summary>
    /// <remarks>
    /// From PSA OpenSTAT table <c>0221A6DLPD0</c>. This platform previously carried the figures from
    /// PSA's <em>2015 Census Report No. 3</em>, which are substantially different — Carmen 160.01 against
    /// 291.44, Cantilan 240.10 against 169.84. Both are PSA figures; the 2015 report has simply been
    /// superseded, as municipal land areas are restated when cadastral surveys and boundary settlements
    /// are incorporated. The current figures are used because PSA's own published population density
    /// divides the 2024 population by <em>these</em> areas and not the older ones, so only these
    /// reproduce the density PSA prints. Anything citing 160.01 for Carmen is quoting the 2015 vintage.
    /// </remarks>
    public decimal LandAreaSqKm { get; private set; }

    public int Barangays { get; private set; }

    /// <summary>Income class under RA 11964, effective 01 January 2025.</summary>
    public string IncomeClass { get; private set; }

    /// <summary>
    /// 2023 poverty incidence: the percent of the population below the official poverty threshold.
    /// </summary>
    /// <remarks>
    /// From PSA's 2023 City- and Municipal-Level Poverty Estimates, released 06 February 2026. These are
    /// <em>small-area estimates</em>, modelled from the Family Income and Expenditure Survey rather than
    /// measured directly, which is why PSA publishes a confidence interval with them and why this entity
    /// carries it. Read the interval, not just the point estimate.
    /// </remarks>
    public decimal PovertyIncidencePercent { get; private set; }

    /// <summary>Lower bound of PSA's 90% confidence interval for <see cref="PovertyIncidencePercent"/>.</summary>
    public decimal PovertyIncidenceLower90 { get; private set; }

    /// <summary>Upper bound of PSA's 90% confidence interval for <see cref="PovertyIncidencePercent"/>.</summary>
    public decimal PovertyIncidenceUpper90 { get; private set; }

    /// <summary>The body of water the municipality fronts.</summary>
    public string CoastalWaters { get; private set; }

    /// <summary>Sourced description of principal industries. Null where no source was found.</summary>
    public string? EconomicProfile { get; private set; }

    public ICollection<PriceObservation> Observations { get; private set; } = [];

    /// <summary>Population per square kilometre, derived.</summary>
    public decimal PopulationDensity =>
        LandAreaSqKm == 0m ? 0m : Math.Round(Population / LandAreaSqKm, 1, MidpointRounding.AwayFromZero);

    /// <summary>
    /// The five municipalities, in the order the cluster name spells them.
    /// </summary>
    /// <remarks>
    /// Every figure is PSA and traceable to a named table or release rather than to a compilation:
    /// <list type="bullet">
    /// <item>Population, households and the barangay count: OpenSTAT table <c>0131A6DTHP2</c>, 2024
    /// Census of Population for Region XIII (Caraga), reference date 01 July 2024.</item>
    /// <item>Land area: OpenSTAT table <c>0221A6DLPD0</c>, published alongside the same census.</item>
    /// <item>Poverty incidence and its 90% interval: 2023 City- and Municipal-Level Poverty Estimates,
    /// released 06 February 2026, legacy PSGC rows 166805, 166806, 166807, 166810 and 166813.</item>
    /// <item>Income class: RA 11964 classification, effective 01 January 2025.</item>
    /// </list>
    /// All five are coastal. Economic profiles are quoted from sourced descriptions, and Carmen's is null
    /// because no source describing its industry was found — an honest gap rather than an invented sentence.
    /// <para>
    /// Two cautions for anyone re-deriving these. First, Caraga contains <em>two</em> municipalities named
    /// Carmen: the one here is Carmen, Surigao del Sur with a 2024 population of 11,859, not the Carmen in
    /// Agusan del Norte with 23,304 — and the national poverty file contains five more. Any extraction
    /// must be scoped by province or PSGC. Second, the poverty figures are modelled estimates whose
    /// intervals overlap heavily, so the five must never be ranked against each other on that measure.
    /// </para>
    /// </remarks>
    public static IReadOnlyList<Municipality> All { get; } =
    [
        new()
        {
            Id = Carrascal,
            Code = "CRS",
            Name = "Carrascal",
            Slug = "carrascal",
            PsgcCode = "1606807000",
            Population = 25_672,
            Households = 5_943,
            LandAreaSqKm = 330.65m,
            Barangays = 14,
            IncomeClass = "1st",
            PovertyIncidencePercent = 10.68m,
            PovertyIncidenceLower90 = 7.40m,
            PovertyIncidenceUpper90 = 13.95m,
            CoastalWaters = "Philippine Sea",
            EconomicProfile = "Nickel mining is the dominant formal industry."
        },
        new()
        {
            Id = Cantilan,
            Code = "CTL",
            Name = "Cantilan",
            Slug = "cantilan",
            PsgcCode = "1606805000",
            Population = 34_233,
            Households = 8_092,
            LandAreaSqKm = 169.84m,
            Barangays = 17,
            IncomeClass = "1st",
            PovertyIncidencePercent = 12.31m,
            PovertyIncidenceLower90 = 10.28m,
            PovertyIncidenceUpper90 = 14.34m,
            CoastalWaters = "Philippine Sea",
            EconomicProfile =
                "Agriculture (rice, coconut), animal breeding and coastal fishing. Largest population " +
                "of the five and the cluster's commercial and higher-education centre."
        },
        new()
        {
            Id = Madrid,
            Code = "MDR",
            Name = "Madrid",
            Slug = "madrid",
            PsgcCode = "1606813000",
            Population = 16_872,
            Households = 4_270,
            LandAreaSqKm = 122.79m,
            Barangays = 14,
            IncomeClass = "3rd",
            PovertyIncidencePercent = 12.10m,
            PovertyIncidenceLower90 = 9.62m,
            PovertyIncidenceUpper90 = 14.58m,
            CoastalWaters = "Philippine Sea",
            EconomicProfile =
                "Rice on San Manuel silt loam. The Carac-an River irrigates Madrid and Cantilan; " +
                "fish cage and pen operate at Daan Union."
        },
        new()
        {
            Id = Carmen,
            Code = "CRM",
            Name = "Carmen",
            Slug = "carmen",
            PsgcCode = "1606806000",
            Population = 11_859,
            Households = 2_723,
            LandAreaSqKm = 291.44m,
            Barangays = 8,
            IncomeClass = "4th",
            PovertyIncidencePercent = 18.33m,
            PovertyIncidenceLower90 = 12.95m,
            PovertyIncidenceUpper90 = 23.71m,
            CoastalWaters = "Lanuza Bay",
            EconomicProfile = null
        },
        new()
        {
            Id = Lanuza,
            Code = "LNZ",
            Name = "Lanuza",
            Slug = "lanuza",
            PsgcCode = "1606810000",
            Population = 13_750,
            Households = 3_372,
            LandAreaSqKm = 292.27m,
            Barangays = 13,
            IncomeClass = "3rd",
            PovertyIncidencePercent = 17.55m,
            PovertyIncidenceLower90 = 13.82m,
            PovertyIncidenceUpper90 = 21.28m,
            CoastalWaters = "Lanuza Bay",
            EconomicProfile =
                "Agriculture, fishing and eco-tourism. Lanuza Bay is the cluster's fishing ground; " +
                "the Lanuza Surfing Site is a Department of Tourism listed destination."
        }
    ];
}
