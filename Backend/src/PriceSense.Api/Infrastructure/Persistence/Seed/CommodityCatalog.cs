using PriceSense.Api.Domain;

namespace PriceSense.Api.Infrastructure.Persistence.Seed;

/// <summary>
/// One catalogue entry: the commodity itself plus the parameters the synthetic generator needs.
/// </summary>
/// <remarks>
/// The <em>identity</em> of each commodity — code, name, local name, category, unit, tier — comes from
/// official Philippine price monitoring instruments and is factual. The four generator parameters
/// (<see cref="BasePrice"/> onwards) are <em>not</em>: they shape the demonstration history and are
/// plausible retail levels, not survey figures. Only the rice and coconut base prices are anchored to
/// an observed PSA Surigao del Sur figure, noted per row.
/// </remarks>
internal sealed record CommoditySeed(
    string Code,
    string Name,
    string? LocalName,
    CommodityCategory Category,
    string Unit,
    MonitoringTier Tier,
    decimal BasePrice,
    double AnnualDriftPercent,
    double VolatilityPercent,
    int PeakMonth,
    double SeasonalAmplitudePercent,
    string? Note = null);

/// <summary>
/// The monitored commodity list for CARCANMADCARLAN.
/// </summary>
/// <remarks>
/// <para>
/// Every commodity here appears in an official instrument: the PSA Retail Price Survey (available via
/// OpenSTAT at province granularity), DA Bantay Presyo, or the DTI Suggested Retail Price bulletin.
/// Nothing is invented. Where a row carries
/// <see cref="MonitoringTier.ProvincialBenchmark"/>, PSA publishes a Surigao del Sur series for it, so
/// a locally collected figure can be checked against a published provincial one.
/// </para>
/// <para>
/// Units are only <c>kg</c>, <c>piece</c> and <c>litre</c>, which is the complete official vocabulary.
/// Bundled greens are still priced per kilogram officially — the bundle count belongs in a
/// specification field, not the unit — so no bundle unit exists here.
/// </para>
/// <para>
/// Local names are filled in only where an official monitoring description states the pair. Blanks are
/// deliberate: a wrong Filipino name is worse than none in a market where staff read it off the screen,
/// and several common Tagalog names could not be confirmed against an official description. The
/// cluster's own languages are Surigaonon and Cebuano, which is a further reason not to guess.
/// </para>
/// <para>
/// The fish list is grounded in this coast specifically rather than a national list: catch monitoring
/// conducted in Cantilan found squid dominant alongside mackerel and scads, and Lanuza Bay work
/// documents a deliberate shift toward rabbitfish. Coconut is prominent because Caraga has roughly
/// 272,000 hectares under coconut — about 46% of the region's agricultural land.
/// </para>
/// </remarks>
internal static class CommodityCatalog
{
    private const MonitoringTier Benchmark = MonitoringTier.ProvincialBenchmark;
    private const MonitoringTier NationalOnly = MonitoringTier.NationalListOnly;
    private const MonitoringTier Regulatory = MonitoringTier.RegulatoryReference;

    /// <summary>
    /// 56 commodities. Base prices are demonstration values except where a note says otherwise.
    /// </summary>
    public static readonly IReadOnlyList<CommoditySeed> All =
    [
        // ── Rice ─────────────────────────────────────────────────────────────────────────────
        // Base prices anchored to observed PSA Surigao del Sur 2025 monthly means.
        new("RICE_SPECIAL", "Rice, Special", null, CommodityCategory.Rice, "kg", Benchmark,
            55.50m, 2.0, 1.0, 1, 4,
            "PSA publishes three rice grades for Surigao del Sur. Base level anchored to the observed 2025 provincial mean."),
        new("RICE_WELLMILLED", "Rice, Well-Milled", null, CommodityCategory.Rice, "kg", Benchmark,
            47.50m, 2.5, 1.2, 1, 5,
            "Anchored to the observed PSA Surigao del Sur 2025 mean."),
        new("RICE_REGULAR", "Rice, Regular-Milled", null, CommodityCategory.Rice, "kg", Benchmark,
            42.00m, 2.5, 1.3, 1, 5,
            "Anchored to the observed PSA Surigao del Sur 2025 mean."),

        // ── Corn ─────────────────────────────────────────────────────────────────────────────
        new("CORN_GRITS_WHITE", "Corn Grits, White", null, CommodityCategory.Corn, "kg", NationalOnly,
            34.00m, 3.5, 2.0, 12, 6,
            "Corn is a named Caraga crop, but every PSA cereal-corn series is empty for Surigao del Sur, so no provincial benchmark exists."),
        new("CORN_GRITS_YELLOW", "Corn Grits, Yellow", null, CommodityCategory.Corn, "kg", NationalOnly,
            30.00m, 3.5, 2.4, 12, 6,
            "No provincial benchmark: the PSA cell for Surigao del Sur is empty."),

        // ── Root crops ───────────────────────────────────────────────────────────────────────
        new("ROOT_CARROT", "Carrot", null, CommodityCategory.Rootcrops, "kg", Benchmark,
            85.00m, 3.0, 8.5, 1, 16),
        new("ROOT_POTATO", "Potato", null, CommodityCategory.Rootcrops, "kg", Benchmark,
            90.00m, 3.5, 6.5, 1, 12),
        new("ROOT_CAMOTE_YELLOW", "Sweet Potato, Yellow", "Camote", CommodityCategory.Rootcrops, "kg", Benchmark,
            45.00m, 2.5, 6.0, 2, 14),
        new("ROOT_CASSAVA", "Cassava", "Kamoteng Kahoy", CommodityCategory.Rootcrops, "kg", Benchmark,
            35.00m, 2.0, 5.5, 2, 12),
        new("ROOT_GABI_CEBU", "Gabi Tubers, Cebu", "Gabi", CommodityCategory.Rootcrops, "kg", Benchmark,
            55.00m, 2.5, 7.0, 1, 14),

        // ── Legumes ──────────────────────────────────────────────────────────────────────────
        new("LEG_PEANUT_RAW", "Raw Peanut, Shelled, Red Native", null, CommodityCategory.Legumes, "kg", Benchmark,
            110.00m, 3.0, 4.5, 1, 8),
        new("LEG_STRING_BEANS", "String Beans", null, CommodityCategory.Legumes, "kg", Benchmark,
            75.00m, 2.8, 9.5, 1, 20),
        new("LEG_BAGUIO_BEANS", "Baguio Beans", "Habichuelas", CommodityCategory.Legumes, "kg", Benchmark,
            95.00m, 3.0, 10.0, 1, 22),

        // ── Condiments and spices ────────────────────────────────────────────────────────────
        // Onion and garlic are prime commodities rather than basic necessities under RA 7581.
        new("CND_GARLIC_NATIVE", "Garlic, Native", null, CommodityCategory.Condiments, "kg", Benchmark,
            180.00m, 4.5, 9.0, 1, 18,
            "A prime commodity under RA 7581 as amended, not a basic necessity."),
        new("CND_ONION_RED", "Onion, Red Creole", null, CommodityCategory.Condiments, "kg", Benchmark,
            130.00m, 5.0, 13.0, 1, 26,
            "A prime commodity under RA 7581 as amended, not a basic necessity."),
        new("CND_GINGER", "Ginger, Loose", null, CommodityCategory.Condiments, "kg", Benchmark,
            120.00m, 3.5, 8.0, 1, 16),

        // ── Fruit vegetables ─────────────────────────────────────────────────────────────────
        new("VEG_CUCUMBER", "Cucumber", "Pipino", CommodityCategory.Vegetables, "kg", Benchmark,
            50.00m, 2.5, 9.0, 1, 20),
        new("VEG_EGGPLANT", "Eggplant, Long, Purple", null, CommodityCategory.Vegetables, "kg", Benchmark,
            55.00m, 2.8, 9.0, 1, 20),
        new("VEG_TOMATO", "Tomato", null, CommodityCategory.Vegetables, "kg", Benchmark,
            60.00m, 3.0, 11.0, 1, 24),
        new("VEG_AMPALAYA", "Bitter Gourd, Fruit", "Ampalaya", CommodityCategory.Vegetables, "kg", Benchmark,
            65.00m, 2.8, 9.5, 1, 20),
        new("VEG_PATOLA", "Patola", "Patola", CommodityCategory.Vegetables, "kg", Benchmark,
            45.00m, 2.5, 8.5, 1, 18),
        new("VEG_SQUASH", "Squash", null, CommodityCategory.Vegetables, "kg", Benchmark,
            35.00m, 2.0, 7.5, 1, 16),
        new("VEG_OKRA", "Okra", "Okra", CommodityCategory.Vegetables, "kg", Benchmark,
            48.00m, 2.5, 8.0, 1, 18),

        // ── Leafy vegetables ─────────────────────────────────────────────────────────────────
        new("VEG_CABBAGE", "Cabbage", null, CommodityCategory.Vegetables, "kg", Benchmark,
            70.00m, 2.5, 10.0, 1, 22),
        new("VEG_PECHAY_NATIVE", "Pechay, Native", "Pechay", CommodityCategory.Vegetables, "kg", Benchmark,
            55.00m, 2.5, 11.5, 1, 24,
            "Officially priced per kilogram; the bundle count belongs in the specification, not the unit."),

        // ── Fruits ───────────────────────────────────────────────────────────────────────────
        new("FRT_AVOCADO", "Avocado", null, CommodityCategory.Fruits, "kg", Benchmark,
            85.00m, 2.5, 10.0, 6, 26),
        new("FRT_BANANA_LAKATAN", "Banana, Lakatan, Medium", "Lakatan", CommodityCategory.Fruits, "kg", Benchmark,
            65.00m, 2.8, 5.5, 1, 12),
        new("FRT_BANANA_LATUNDAN", "Banana, Latundan, Medium", "Latundan", CommodityCategory.Fruits, "kg", Benchmark,
            55.00m, 2.8, 5.5, 1, 12),
        new("FRT_MANGO_KALABAW", "Mango, Kalabaw, Ripe, Medium", "Carabao", CommodityCategory.Fruits, "kg", Benchmark,
            110.00m, 3.0, 12.0, 4, 32,
            "Strongly seasonal in supply; the shape of that season for Caraga is derived from observations, not from a published cropping calendar."),
        new("FRT_PAPAYA_NATIVE", "Papaya, Native, Medium", null, CommodityCategory.Fruits, "kg", Benchmark,
            45.00m, 2.5, 7.0, 1, 14),
        new("FRT_PINEAPPLE", "Pineapple, Medium", "Pinya", CommodityCategory.Fruits, "kg", Benchmark,
            50.00m, 2.5, 8.0, 1, 16),
        new("FRT_CALAMANSI", "Calamansi, Loose", "Calamansi", CommodityCategory.Fruits, "kg", Benchmark,
            65.00m, 3.0, 9.0, 1, 20),

        // ── Commercial crops ─────────────────────────────────────────────────────────────────
        // The only per-piece crop entries in the PSA survey. Caraga's dominant crop by area.
        new("CMC_COCONUT_MATURED", "Matured Coconut, Medium", null, CommodityCategory.CommercialCrops, "piece", Benchmark,
            26.00m, 12.0, 4.0, 1, 6,
            "Priced per piece. Caraga has about 272,000 hectares under coconut, roughly 46% of the region's agricultural land. Base level anchored to the observed PSA Surigao del Sur 2025 range."),
        new("CMC_COCONUT_YOUNG", "Young Coconut, Medium", null, CommodityCategory.CommercialCrops, "piece", Benchmark,
            30.00m, 8.0, 5.0, 4, 10,
            "Priced per piece."),

        // ── Livestock ────────────────────────────────────────────────────────────────────────
        new("MEA_PORK_KASIM", "Fresh Pork, Picnic Shoulder", "Kasim", CommodityCategory.Meat, "kg", Benchmark,
            300.00m, 5.0, 3.5, 12, 8),
        new("MEA_PORK_LIEMPO", "Fresh Pork, Belly", "Liempo", CommodityCategory.Meat, "kg", Benchmark,
            340.00m, 5.0, 3.5, 12, 8),
        new("MEA_PORK_BONES", "Fresh Pork, Meat with Bones", null, CommodityCategory.Meat, "kg", Benchmark,
            250.00m, 4.5, 3.5, 12, 7),
        new("MEA_BEEF_PURE", "Fresh Beef, Pure Meat", null, CommodityCategory.Meat, "kg", Benchmark,
            420.00m, 4.5, 3.0, 12, 6),
        new("MEA_BEEF_BONES", "Fresh Beef, Meat with Bones", null, CommodityCategory.Meat, "kg", Benchmark,
            330.00m, 4.5, 3.0, 12, 6),

        // ── Poultry and eggs ─────────────────────────────────────────────────────────────────
        new("PLT_CHICKEN_BROILER", "Fresh Chicken, Fully Dressed, Broiler", null, CommodityCategory.Poultry, "kg", Benchmark,
            180.00m, 4.0, 4.5, 12, 10),
        new("PLT_CHICKEN_LIVER", "Edible Offal, Chicken Liver, Fresh", null, CommodityCategory.Poultry, "kg", Benchmark,
            160.00m, 3.5, 5.0, 12, 8),
        new("EGG_CHICKEN_MED", "Fresh Egg, Chicken, Medium", null, CommodityCategory.Eggs, "piece", Benchmark,
            8.50m, 4.5, 3.5, 12, 8,
            "Priced per piece. PSA monitors the medium grade; DA monitors ten weight grades."),

        // ── Fish and seafood ─────────────────────────────────────────────────────────────────
        // Grounded in catch monitoring for this coast rather than a national list.
        new("FSH_GALUNGGONG", "Round Scad, Medium", "Galunggong", CommodityCategory.Fish, "kg", Benchmark,
            190.00m, 5.5, 8.0, 1, 20),
        new("FSH_TAMBAN", "Sardine, Medium", "Tamban", CommodityCategory.Fish, "kg", Benchmark,
            130.00m, 5.0, 9.0, 1, 24),
        new("FSH_BANGUS", "Milkfish, Medium", "Bangus", CommodityCategory.Fish, "kg", Benchmark,
            200.00m, 4.5, 5.0, 1, 12),
        new("FSH_DILIS", "Anchovies, Medium", "Dilis", CommodityCategory.Fish, "kg", Benchmark,
            150.00m, 5.0, 10.0, 1, 22,
            "Sold both as food and as bait to other fishers, so demand here is not purely a consumer signal."),
        new("FSH_MACKEREL_MANGKO", "Mackerel, Mangko, Medium", "Mangko", CommodityCategory.Fish, "kg", Benchmark,
            210.00m, 5.0, 8.5, 1, 20),
        new("FSH_BARILIS", "Barilis, Medium", "Barilis", CommodityCategory.Fish, "kg", Benchmark,
            230.00m, 5.0, 9.0, 1, 20),
        new("FSH_BONITO_OCEANIC", "Oceanic Bonito, Medium", "Tulingang Puti", CommodityCategory.Fish, "kg", Benchmark,
            200.00m, 5.0, 9.5, 1, 20),
        new("FSH_SQUID", "Squid, Medium", "Pusit", CommodityCategory.Fish, "kg", Benchmark,
            260.00m, 5.5, 10.0, 1, 22,
            "Catch monitoring in Cantilan found squid dominant in the local catch."),
        new("FSH_ALIMANGO", "Mud Crab, Medium", "Alimango", CommodityCategory.Fish, "kg", Benchmark,
            420.00m, 5.0, 11.0, 12, 22),
        new("FSH_ALIMASAG", "Blue Swimming Crab, Medium", "Alimasag", CommodityCategory.Fish, "kg", Benchmark,
            300.00m, 5.0, 11.5, 12, 22),
        new("FSH_SHRIMP_PUTI", "Fresh Shrimp, Puti, Medium", "Puti", CommodityCategory.Fish, "kg", Benchmark,
            380.00m, 5.0, 10.5, 12, 20),
        new("FSH_SHRIMP_SUGPO", "Fresh Shrimp, Sugpo, Medium", "Sugpo", CommodityCategory.Fish, "kg", Benchmark,
            520.00m, 5.0, 10.0, 12, 20),
        new("FSH_TILAPIA", "Tilapia, Medium", "Tilapia", CommodityCategory.Fish, "kg", NationalOnly,
            150.00m, 4.5, 4.5, 1, 10,
            "No provincial benchmark, but locally significant: fish cage and pen operate at Daan Union in Madrid."),
        new("FSH_DANGGIT", "Sinagid, Medium", "Danggit", CommodityCategory.Fish, "kg", NationalOnly,
            220.00m, 5.0, 9.0, 1, 18,
            "No provincial benchmark. Included because rabbitfish is documented as a deliberate target shift in Lanuza Bay, being among the more resilient reef fishes there."),

        // ── Other basic commodities ──────────────────────────────────────────────────────────
        new("CND_SUGAR_REFINED", "Sugar, Refined", null, CommodityCategory.Condiments, "kg", Regulatory,
            85.00m, 5.0, 4.0, 1, 8,
            "DTI Suggested Retail Price scope. SRP is brand and pack-size pricing with no geography, so it is a legal reference, never an observation."),
        new("CND_COOKING_OIL", "Cooking Oil, Palm", null, CommodityCategory.Condiments, "litre", Regulatory,
            80.00m, 5.5, 4.5, 1, 8,
            "Priced per litre. DTI Suggested Retail Price scope.")
    ];

    /// <summary>
    /// Persistent price-level differences between municipalities.
    /// </summary>
    /// <remarks>
    /// Ordered by the verified economic profiles: Cantilan is the cluster's commercial centre and
    /// largest market, Carrascal has mining-driven income, and Carmen has the highest poverty
    /// incidence and lowest income class. These are demonstration multipliers, not measured
    /// differentials — no municipal price series exists to measure them from.
    /// </remarks>
    public static readonly IReadOnlyDictionary<int, double> MunicipalityPriceFactor = new Dictionary<int, double>
    {
        [Municipality.Carrascal] = 1.015,
        [Municipality.Cantilan] = 1.040,
        [Municipality.Madrid] = 0.985,
        [Municipality.Carmen] = 0.970,
        [Municipality.Lanuza] = 0.955
    };
}
