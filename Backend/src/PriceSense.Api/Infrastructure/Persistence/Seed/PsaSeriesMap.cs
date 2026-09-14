namespace PriceSense.Api.Infrastructure.Persistence.Seed;

/// <summary>Where a commodity's provincial series lives in PSA OpenSTAT.</summary>
internal sealed record PsaSeriesRef(string TableId, string Label);

/// <summary>
/// Maps this platform's commodity codes onto PSA OpenSTAT series.
/// </summary>
/// <remarks>
/// <para>
/// Every label here was read from the live PSA OpenSTAT table metadata, not transcribed from a
/// document — the exact spelling, punctuation and unit suffix matter because the sync resolves a
/// commodity by matching this string against the table's published value list.
/// </para>
/// <para>
/// 56 of the 58 catalogue commodities map. The two that do not — refined sugar and palm cooking oil —
/// are processed goods covered by the DTI Suggested Retail Price bulletin rather than the PSA fresh
/// commodity survey, so no provincial series exists to map them to. They are absent from this
/// dictionary rather than pointed at an approximation.
/// </para>
/// <para>
/// Note the two PSA quirks preserved verbatim: the peanut label spells "RED COLOR" where the
/// catalogue description says "Red Native", and the rabbitfish label spells "SINAGID (DANGIT)" with
/// one G. Correcting either would break the match.
/// </para>
/// </remarks>
internal static class PsaSeriesMap
{
    /// <summary>PSA OpenSTAT geolocation code for Surigao del Sur.</summary>
    public const string SurigaoDelSurCode = "166800000";

    public const string SurigaoDelSurName = "Surigao del Sur";

    /// <summary>The provider string recorded on the provenance record for a PSA sync.</summary>
    public const string ProviderName = "PSA OpenSTAT — Retail Prices of Agricultural Commodities";

    public static readonly IReadOnlyDictionary<string, PsaSeriesRef> ByCommodityCode =
        new Dictionary<string, PsaSeriesRef>(StringComparer.Ordinal)
        {
            ["RICE_SPECIAL"] = new("0042M4ARN01", "RICE, SPECIAL, 1 KG"),
            ["RICE_WELLMILLED"] = new("0042M4ARN01", "RICE, WELL-MILLED, 1 KG"),
            ["RICE_REGULAR"] = new("0042M4ARN01", "RICE, REGULAR-MILLED, 1 KG"),
            ["CORN_GRITS_WHITE"] = new("0042M4ARN01", "CORN GRITS, WHITE, 1 KG"),
            ["CORN_GRITS_YELLOW"] = new("0042M4ARN01", "CORN GRITS, YELLOW, 1 KG"),
            ["ROOT_CARROT"] = new("0042M4ARN02", "CARROT, 1 KG"),
            ["ROOT_POTATO"] = new("0042M4ARN02", "POTATO, 1 KG"),
            ["ROOT_CAMOTE_YELLOW"] = new("0042M4ARN02", "SWEET POTATO (CAMOTE), YELLOW, 1 KG"),
            ["ROOT_CASSAVA"] = new("0042M4ARN02", "CASSAVA (KAMOTENG KAHOY), 1 KG"),
            ["ROOT_GABI_CEBU"] = new("0042M4ARN02", "GABI TUBERS, CEBU, 1 KG"),
            ["LEG_PEANUT_RAW"] = new("0042M4ARN03", "RAW PEANUT, SHELLED, RED COLOR, NATIVE, 1 KG"),
            ["LEG_STRING_BEANS"] = new("0042M4ARN03", "STRING BEANS, 1 KG"),
            ["LEG_BAGUIO_BEANS"] = new("0042M4ARN03", "BAGUIO BEANS, 1 KG"),
            ["CND_GARLIC_NATIVE"] = new("0042M4ARN04", "GARLIC, NATIVE, 1 KG"),
            ["CND_ONION_RED"] = new("0042M4ARN04", "ONION RED CREOLE (BERMUDA RED), 1 KG"),
            ["CND_GINGER"] = new("0042M4ARN04", "GINGER, LOOSE, 1 KG"),
            ["VEG_CUCUMBER"] = new("0042M4ARN05", "CUCUMBER (PIPINO), 1 KG"),
            ["VEG_EGGPLANT"] = new("0042M4ARN05", "EGGPLANT, LONG, PURPLE, 1 KG"),
            ["VEG_TOMATO"] = new("0042M4ARN05", "TOMATO, 1 KG"),
            ["VEG_AMPALAYA"] = new("0042M4ARN05", "BITTER GOURD (AMPALAYA), FRUIT, 1 KG"),
            ["VEG_PATOLA"] = new("0042M4ARN05", "PATOLA, 1 KG"),
            ["VEG_SQUASH"] = new("0042M4ARN05", "SQUASH, 1 KG"),
            ["VEG_OKRA"] = new("0042M4ARN05", "OKRA, 1 KG"),
            ["VEG_CABBAGE"] = new("0042M4ARN06", "CABBAGE, 1 KG"),
            ["VEG_PECHAY_NATIVE"] = new("0042M4ARN06", "PECHAY, NATIVE, 1 KG"),
            ["FRT_AVOCADO"] = new("0042M4ARN07", "FRESH FRUIT, AVOCADO, 1 KG"),
            ["FRT_BANANA_LAKATAN"] = new("0042M4ARN07", "FRESH FRUIT, BANANA, LAKATAN, MEDIUM, 1 KG"),
            ["FRT_BANANA_LATUNDAN"] = new("0042M4ARN07", "FRESH FRUIT, BANANA, LATUNDAN, MEDIUM, 1 KG"),
            ["FRT_MANGO_KALABAW"] = new("0042M4ARN07", "FRESH FRUIT, MANGO, KALABAW, RIPE, MEDIUM, 1 KG"),
            ["FRT_PAPAYA_NATIVE"] = new("0042M4ARN07", "FRESH FRUIT, PAPAYA, NATIVE, MEDIUM, 1 KG"),
            ["FRT_PINEAPPLE"] = new("0042M4ARN07", "FRESH FRUIT, PINEAPPLE, PINYA, MEDIUM, 1 KG"),
            ["FRT_CALAMANSI"] = new("0042M4ARN07", "CALAMANSI, LOOSE, 1 KG"),
            ["CMC_COCONUT_MATURED"] = new("0042M4ARN08", "MATURED COCONUT, MEDIUM, 1 PC"),
            ["CMC_COCONUT_YOUNG"] = new("0042M4ARN08", "YOUNG COCONUT, MEDIUM, 1 PC"),
            ["MEA_PORK_KASIM"] = new("0042M4ARN09", "FRESH PORK, KASIM, 1 KG"),
            ["MEA_PORK_LIEMPO"] = new("0042M4ARN09", "FRESH PORK, LIEMPO, 1 KG"),
            ["MEA_PORK_BONES"] = new("0042M4ARN09", "FRESH PORK, MEAT WITH BONES, 1 KG"),
            ["MEA_BEEF_PURE"] = new("0042M4ARN09", "FRESH BEEF, PURE MEAT, 1 KG"),
            ["MEA_BEEF_BONES"] = new("0042M4ARN09", "FRESH BEEF, MEAT WITH BONES, 1 KG"),
            ["PLT_CHICKEN_BROILER"] = new("0042M4ARN10", "FRESH CHICKEN, FULLY DRESSED, BROILER, 1 KG"),
            ["PLT_CHICKEN_LIVER"] = new("0042M4ARN10", "EDIBLE OFFAL, LIVER, CHICKEN, FRESH, 1 KG"),
            ["EGG_CHICKEN_MED"] = new("0042M4ARN10", "FRESH EGG, CHICKEN, MEDIUM, 1 PC"),
            ["FSH_GALUNGGONG"] = new("0042M4ARN11", "FRESH FISH, ROUND SCAD, GALUNGGONG, MEDIUM, 1 KG"),
            ["FSH_TAMBAN"] = new("0042M4ARN11", "FRESH FISH, SARDINE, TAMBAN, MEDIUM, 1 KG"),
            ["FSH_BANGUS"] = new("0042M4ARN11", "FRESH FISH, MILKFISH, BANGUS, MEDIUM, 1 KG"),
            ["FSH_DILIS"] = new("0042M4ARN11", "FRESH FISH, DILIS (ANCHOVIES), 1 KG"),
            ["FSH_MACKEREL_MANGKO"] = new("0042M4ARN11", "FRESH FISH, MACKEREL, MANGKO, MEDIUM, 1 KG"),
            ["FSH_BARILIS"] = new("0042M4ARN11", "FRESH FISH, BARILIS, MEDIUM, 1 KG"),
            ["FSH_BONITO_OCEANIC"] = new("0042M4ARN11", "FRESH FISH, OCEANIC BONITO, TULINGANG PUTI, MEDIUM, 1 KG"),
            ["FSH_SQUID"] = new("0042M4ARN11", "FRESH SQUID, MEDIUM, 1 KG"),
            ["FSH_ALIMANGO"] = new("0042M4ARN11", "FRESH CRABS, ALIMANGO, MEDIUM, 1 KG"),
            ["FSH_ALIMASAG"] = new("0042M4ARN11", "FRESH CRABS, ALIMASAG, MEDIUM, 1 KG"),
            ["FSH_SHRIMP_PUTI"] = new("0042M4ARN11", "FRESH SHRIMP, PUTI, MEDIUM, 1 KG"),
            ["FSH_SHRIMP_SUGPO"] = new("0042M4ARN11", "FRESH SHRIMP, SUGPO, MEDIUM, 1 KG"),
            ["FSH_TILAPIA"] = new("0042M4ARN11", "FRESH FISH, TILAPIA, MEDIUM, 1 KG"),
            ["FSH_DANGGIT"] = new("0042M4ARN11", "FRESH FISH, SINAGID (DANGIT), MEDIUM, 1 KG")
        };

    public static PsaSeriesRef? For(string commodityCode) =>
        ByCommodityCode.TryGetValue(commodityCode, out PsaSeriesRef? reference) ? reference : null;
}
