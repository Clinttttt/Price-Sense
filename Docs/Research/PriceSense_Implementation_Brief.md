# PriceSense CARCANMADCARLAN — implementation brief

Synthesis of three research tracks (official monitoring lists · data APIs · local profile) into
decisions the codebase can act on. **Nothing in this file is inferred beyond what the tracks
verified.** Every factual row carries a source; every gap is named in section 6 instead of filled.

Three findings drive everything below.

1. **PSA publishes real monthly retail prices for the province of Surigao del Sur, free and without
   authentication** — 54 commodity series, 2018–2026, via the PSA OpenSTAT PX-Web API. This is a
   citable benchmark the platform can legitimately carry.
2. **No source of any kind — API, CSV or PDF — reaches Carrascal, Cantilan, Madrid, Carmen or
   Lanuza.** Province is the floor everywhere. Municipal observations must be primary-collected.
3. **This coast's rainfall is the inverse of Luzon's**: wettest November–February, driest May–September
   (PAGASA 1991–2020 normals). Any seasonality copy written from a Manila mental model is wrong here.

---

## 1. Recommended commodity catalogue

**Selection rule.** A commodity qualifies only if it appears in an official Philippine price
monitoring instrument (PSA Retail Price Survey via OpenSTAT, or DA Bantay Presyo, or DTI SRP). It is
then ranked by evidence tier:

| Tier | Meaning | Consequence in the UI |
| --- | --- | --- |
| **A** | PSA series with **verified Surigao del Sur monthly data** (all 12 months of 2025 present) | Municipal observations can be charted against a real provincial benchmark |
| **B** | In the PSA or DA national monitoring list, but the Surigao del Sur cell is empty (`..`) | Monitorable, no benchmark — the UI must not imply one exists |
| **C** | DA "Other Basic Commodities" / DTI SRP scope — processed, not in the PSA fresh-commodity tables verified | Monitorable, no PSA benchmark, national SRP reference only |

**Unit vocabulary is three values: `kg`, `piece`, `litre`.** Per the DA Daily Price Index note (c),
all agri-fishery commodities except egg are ₱/kg; eggs are ₱/piece; salt and sugar ₱/kg; cooking oil
₱/litre. PSA embeds the same in its labels (`, 1 KG` / `, 1 PC`). **There is no official `bundle`,
`tali` or `tray` unit** — DA keeps the unit at kg and puts "3-4 Small Bundles" in the *specification*
column. Do not add bundle units to the domain.

`Local name` is populated **only** where an official monitoring description states the pair itself.
`—` means no official source read in this research pairs the two; see §6 note on Tagalog names.

### Rice (Tier A — the whole group)

| # | Code | English name | Local name | Category | Unit | Tier |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | `RICE_SPECIAL` | Rice, Special | — | Rice | kg | A |
| 2 | `RICE_WELLMILLED` | Rice, Well-Milled | — | Rice | kg | A |
| 3 | `RICE_REGULAR` | Rice, Regular-Milled | — | Rice | kg | A |

PSA's three grades are the recommended taxonomy. DA uses a different scheme (origin split ×
grade × physical broken/bran-streak specs) that does not align; PSA's three grades are the common
denominator and the only one with provincial data.

### Corn (Tier B — monitored nationally, no Surigao del Sur cell)

| # | Code | English name | Local name | Category | Unit | Tier |
| --- | --- | --- | --- | --- | --- | --- |
| 4 | `CORN_GRITS_WHITE` | Corn Grits, White | — | Corn | kg | B |
| 5 | `CORN_GRITS_YELLOW` | Corn Grits, Yellow | — | Corn | kg | B |

Corn is named as a Caraga crop by PSA/DA sources, but **all 11 PSA cereal corn series are empty for
Surigao del Sur**. Keep them; label them "no provincial benchmark".

### Root crops

| # | Code | English name | Local name | Category | Unit | Tier |
| --- | --- | --- | --- | --- | --- | --- |
| 6 | `ROOT_CARROT` | Carrot | — | Rootcrops | kg | A |
| 7 | `ROOT_POTATO` | Potato | — | Rootcrops | kg | A |
| 8 | `ROOT_CAMOTE_YELLOW` | Sweet Potato, Yellow | Camote | Rootcrops | kg | A |
| 9 | `ROOT_CASSAVA` | Cassava | Kamoteng Kahoy | Rootcrops | kg | A |
| 10 | `ROOT_GABI_CEBU` | Gabi Tubers, Cebu | Gabi | Rootcrops | kg | A |

### Beans and legumes

| # | Code | English name | Local name | Category | Unit | Tier |
| --- | --- | --- | --- | --- | --- | --- |
| 11 | `LEG_PEANUT_RAW` | Raw Peanut, Shelled, Red Native | — | Legumes | kg | A |
| 12 | `LEG_STRING_BEANS` | String Beans | — | Legumes | kg | A |
| 13 | `LEG_BAGUIO_BEANS` | Baguio Beans | Habichuelas | Legumes | kg | A |
| 14 | `LEG_MONGGO` | Mung Bean, Green | Monggo | Legumes | kg | B |

### Condiments and spices

| # | Code | English name | Local name | Category | Unit | Tier |
| --- | --- | --- | --- | --- | --- | --- |
| 15 | `CND_GARLIC_NATIVE` | Garlic, Native | — | Condiments | kg | A |
| 16 | `CND_ONION_RED` | Onion, Red Creole (Bermuda Red) | — | Condiments | kg | A |
| 17 | `CND_GINGER` | Ginger, Loose | — | Condiments | kg | A |

Note the statutory split under RA 7581 as amended (Joint DTI-DA-DOE AO 17-01 s.2017 §1): **onions and
garlic are *prime commodities*, not basic necessities**, while rice, corn, fish, meat, eggs,
vegetables, root crops and fruits are basic necessities. If the UI ever labels a commodity's legal
tier, this is the split to use.

### Fruit vegetables

| # | Code | English name | Local name | Category | Unit | Tier |
| --- | --- | --- | --- | --- | --- | --- |
| 18 | `VEG_CUCUMBER` | Cucumber | Pipino | Vegetables | kg | A |
| 19 | `VEG_EGGPLANT` | Eggplant, Long, Purple | — | Vegetables | kg | A |
| 20 | `VEG_TOMATO` | Tomato | — | Vegetables | kg | A |
| 21 | `VEG_AMPALAYA` | Bitter Gourd, Fruit | Ampalaya | Vegetables | kg | A |
| 22 | `VEG_PATOLA` | Patola | Patola | Vegetables | kg | A |
| 23 | `VEG_SQUASH` | Squash | — | Vegetables | kg | A |
| 24 | `VEG_OKRA` | Okra | Okra | Vegetables | kg | A |
| 25 | `VEG_UPO` | Common Gourd | Upo | Vegetables | kg | B |

### Leafy vegetables

| # | Code | English name | Local name | Category | Unit | Tier |
| --- | --- | --- | --- | --- | --- | --- |
| 26 | `VEG_CABBAGE` | Cabbage | — | Vegetables | kg | A |
| 27 | `VEG_PECHAY_NATIVE` | Pechay, Native | Pechay | Vegetables | kg | A |
| 28 | `VEG_KANGKONG` | Kangkong | Kangkong | Vegetables | kg | B |
| 29 | `VEG_MALUNGGAY` | Malunggay | Malunggay | Vegetables | kg | B |
| 30 | `VEG_CAMOTE_TOPS` | Camote Tops | — | Vegetables | kg | B |
| 31 | `VEG_BANANA_BLOSSOM` | Banana Blossom | Puso ng Saging | Vegetables | kg | B |

Row 30's official token is the English-Filipino hybrid "Camote Tops"; "Talbos ng Kamote" is the
common Filipino form but was **not** read in an official description — treat as unverified (§6).

### Fruits

| # | Code | English name | Local name | Category | Unit | Tier |
| --- | --- | --- | --- | --- | --- | --- |
| 32 | `FRT_AVOCADO` | Avocado | — | Fruits | kg | A |
| 33 | `FRT_BANANA_LAKATAN` | Banana, Lakatan, Medium | Lakatan | Fruits | kg | A |
| 34 | `FRT_BANANA_LATUNDAN` | Banana, Latundan, Medium | Latundan | Fruits | kg | A |
| 35 | `FRT_BANANA_SABA` | Banana, Saba, Medium | Saba | Fruits | kg | B |
| 36 | `FRT_MANGO_KALABAW` | Mango, Kalabaw, Ripe, Medium | Kalabaw / Carabao | Fruits | kg | A |
| 37 | `FRT_PAPAYA_NATIVE` | Papaya, Native, Medium | — | Fruits | kg | A |
| 38 | `FRT_PINEAPPLE` | Pineapple, Medium | Pinya | Fruits | kg | A |
| 39 | `FRT_CALAMANSI` | Calamansi, Loose | Calamansi | Fruits | kg | A |
| 40 | `FRT_JACKFRUIT` | Jackfruit | Langka | Fruits | kg | B |

### Commercial crops — the only per-piece crop entries in PSA

| # | Code | English name | Local name | Category | Unit | Tier |
| --- | --- | --- | --- | --- | --- | --- |
| 41 | `CMC_COCONUT_MATURED` | Matured Coconut, Medium | — | CommercialCrops | **piece** | A |
| 42 | `CMC_COCONUT_YOUNG` | Young Coconut, Medium | — | CommercialCrops | **piece** | A |

Coconut deserves prominence: Caraga has **272,093 ha of coconut production area — 46% of the
region's agricultural land and 14% of its total land area**, ~126,000 coconut farmers, ~₱6 billion of
2019 production (Caraga RDC Res. No. 33 s.2021, via PCA). It is the region's dominant crop by area
and one of the RDC's priority industry clusters. Both coconut series have real Surigao del Sur data.

### Livestock

| # | Code | English name | Local name | Category | Unit | Tier |
| --- | --- | --- | --- | --- | --- | --- |
| 43 | `MEA_PORK_KASIM` | Fresh Pork, Picnic Shoulder | Kasim | Meat | kg | A |
| 44 | `MEA_PORK_LIEMPO` | Fresh Pork, Belly | Liempo | Meat | kg | A |
| 45 | `MEA_PORK_BONES` | Fresh Pork, Meat with Bones | — | Meat | kg | A |
| 46 | `MEA_BEEF_PURE` | Fresh Beef, Pure Meat | — | Meat | kg | A |
| 47 | `MEA_BEEF_BONES` | Fresh Beef, Meat with Bones | — | Meat | kg | A |

### Poultry and eggs

| # | Code | English name | Local name | Category | Unit | Tier |
| --- | --- | --- | --- | --- | --- | --- |
| 48 | `PLT_CHICKEN_BROILER` | Fresh Chicken, Fully Dressed, Broiler | — | Poultry | kg | A |
| 49 | `PLT_CHICKEN_LIVER` | Edible Offal, Chicken Liver, Fresh | — | Poultry | kg | A |
| 50 | `EGG_CHICKEN_MED` | Fresh Egg, Chicken, Medium | — | Eggs | **piece** | A |

DA monitors **ten** egg weight grades per piece (Pewee 41-45 g … Jumbo 71 g+). PSA monitors one
(Medium). Ship the PSA grade; the DA grades are an optional later refinement with no provincial
benchmark.

### Fish and seafood — the group with the strongest local case

| # | Code | English name | Local name | Category | Unit | Tier |
| --- | --- | --- | --- | --- | --- | --- |
| 51 | `FSH_GALUNGGONG` | Round Scad, Medium | Galunggong | Fish | kg | A |
| 52 | `FSH_TAMBAN` | Sardine, Medium | Tamban | Fish | kg | A |
| 53 | `FSH_BANGUS` | Milkfish, Medium | Bangus | Fish | kg | A |
| 54 | `FSH_DILIS` | Anchovies, Medium | Dilis | Fish | kg | A |
| 55 | `FSH_MACKEREL_MANGKO` | Mackerel, Mangko, Medium | Mangko | Fish | kg | A |
| 56 | `FSH_BARILIS` | Barilis, Medium | Barilis | Fish | kg | A |
| 57 | `FSH_BONITO_OCEANIC` | Oceanic Bonito, Medium | Tulingang Puti | Fish | kg | A |
| 58 | `FSH_SQUID` | Squid, Medium | Pusit / Lokos | Fish | kg | A |
| 59 | `FSH_ALIMANGO` | Mud Crab, Medium | Alimango | Fish | kg | A |
| 60 | `FSH_ALIMASAG` | Blue Swimming Crab, Medium | Alimasag | Fish | kg | A |
| 61 | `FSH_SHRIMP_PUTI` | Fresh Shrimp, Puti, Medium | Puti | Fish | kg | A |
| 62 | `FSH_SHRIMP_SUGPO` | Fresh Shrimp, Sugpo, Medium | Sugpo | Fish | kg | A |
| 63 | `FSH_TILAPIA` | Tilapia, Medium | Tilapia | Fish | kg | B |
| 64 | `FSH_DANGGIT` | Sinagid, Medium | Danggit | Fish | kg | B |

Local grounding for the fish list, all verified: **Lanuza Bay is the cluster's fishing ground**,
worked by fishers from Cantilan, Lanuza, Cortes and Tandag with bagnet (*surit*/*basnig*) and beach
seine (*baling*). A catch-monitoring study conducted **in Cantilan** targeted anchovy (locally
*bolinao*) and Indian anchovy but found **squid dominant in the catch**, alongside mackerel, redtail
and yellowtail scad, silverside and smooth-tailed trevally — which is why rows 51–58 are the right
fish core rather than a generic national list. Haribon Foundation documents a deliberate policy shift
in Lanuza Bay away from grouper (*lapu-lapu*) and snapper (*maya-maya*) toward rabbitfish
(*danggit*), "still abundant and amongst the resilient reef fishes in Lanuza Bay" — hence row 64
despite having no provincial benchmark. Tilapia (row 63) is grounded by the Daniog River survey in
Lanuza and the Daan Union fish cage and pen in Madrid.

One useful behavioural note from the Cantilan study: anchovy "is marketable to the local consumers
and other fishermen who use anchovy as their bait" — a dual food/bait market that can decouple
`FSH_DILIS` from consumer demand. Worth a footnote on that commodity's page.

### Other basic commodities (Tier C — DA / DTI scope, no PSA fresh-commodity series)

| # | Code | English name | Local name | Category | Unit | Tier |
| --- | --- | --- | --- | --- | --- | --- |
| 65 | `CND_SUGAR_REFINED` | Sugar, Refined | — | Condiments | kg | C |
| 66 | `CND_COOKING_OIL` | Cooking Oil, Palm | — | Condiments | **litre** | C |
| 67 | `CND_SALT_IODIZED` | Iodized Salt | — | Condiments | kg | C |

Units taken from the DA Daily Price Index note (c) — salt and sugar ₱/kg, cooking oil ₱/litre and/or
ml — and the DTI SRP bulletin, which lists iodized rock salt and iodized salt among basic
necessities. **DTI SRP is brand-and-pack-size pricing with no geography**: use it as a legal
reference ceiling, never as an observation.

### Catalogue totals

**67 commodities: 52 Tier A, 12 Tier B, 3 Tier C.** That is above the 45–60 band asked for, because
all 52 Tier-A rows earn their place by carrying a real provincial benchmark and dropping any of them
discards free, citable data. Recommended shipping decision: **all 52 Tier A, plus rows 63 and 64
(locally significant fish) and rows 65 and 66 (sugar and cooking oil) = 56 commodities.** Hold the
remaining 11 — rows 4, 5, 14, 25, 28, 29, 30, 31, 35, 40, 67 — as a second wave until local
collection confirms they actually trade in these five markets.

### Schema consequences

The current `CommodityCategory` enum (`Rice · Corn · Vegetables · Fruits · Fish · Meat · Poultry ·
Eggs · Condiments · Other`, `Domain/Commodity.cs`) has no home for root crops, legumes or coconut.
Append three members after `Other = 9` so existing persisted integers are untouched:

```
Rootcrops = 10,
Legumes = 11,
CommercialCrops = 12
```

Everything else fits: `DefaultUnit` stays a free string with the three-value vocabulary above, and
codes follow the existing `PREFIX_NAME` convention already in `CommodityCatalog.cs`.

---

## 2. Seasonality guidance

### What is solidly verified: the climate calendar

PAGASA Climatological Normals 1991–2020, the two synoptic stations that bracket CARCANMADCARLAN
(Surigao to the north, Hinatuan in Surigao del Sur to the south), monthly rainfall in mm:

| Station | Jan | Feb | Mar | Apr | May | Jun | Jul | Aug | Sep | Oct | Nov | Dec | Year |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Surigao | **661.5** | 468.1 | 354.8 | 210.5 | *120.0* | 158.3 | 158.4 | 142.9 | 181.0 | 250.3 | 454.2 | 597.3 | 3,757.3 |
| Hinatuan | **833.0** | 600.5 | 451.5 | 329.7 | 291.0 | 269.1 | 241.2 | 201.9 | *189.7* | 264.3 | 463.2 | 626.5 | 4,761.6 |

**Wet season November–March, driest April–September; peak in January; no truly dry month** (minimum
120 mm and 190 mm). This is Philippine Climate Type II and it is the *inverse* of Luzon, where
habagat (May–Sep) is the wet season. Independently corroborated for the cluster itself: "wettest
season is November to March; its dry season… runs from April to September."

Monsoon terminology per PAGASA: *habagat* (southwest) and *amihan* (northeast) alternate, and PAGASA
**declares onset and withdrawal dates each year** (e.g. habagat ended 06 Oct 2025; habagat onset
announced 20 May 2026). **Do not hard-code monsoon months as constants** — if the UI names a monsoon
phase, it should name the PAGASA declaration behind it or use the climatological normals above.

Typhoon exposure is **high**: ThinkHazard (World Bank/GFDRR) rates cyclone hazard for Surigao del Sur
as high — >20% chance of potentially damaging wind speeds in the next 10 years — with damage from
heavy precipitation, flooding and coastal flooding as well as wind. Precedent inside the cluster: the
14–15 October 1856 typhoon and storm surges destroyed the original Cantilan townsite, crops and
livestock, forcing relocation.

### What the observed PSA data shows (single year — read the caveat)

Surigao del Sur, 2025, ₱/kg, from the OpenSTAT API:

```
RICE, WELL-MILLED     53.69 53.62 51.67 47.83 46.84 45.36 44.26 45.03 44.98 45.07 45.43 47.91
RICE, REGULAR-MILLED  49.74 49.58 46.79 41.23 40.87 40.19 39.80 38.74 39.30 39.52 39.06 39.84
RICE, SPECIAL         58.70 58.71 56.25 54.49 55.54 56.11 52.74 55.69 55.98 54.21 55.07 57.53
```

Highest in January–February, lowest around July–August, with a December uptick. **This is one
calendar year and must not be shipped as a seasonal norm.** 2025 also contains national rice policy
movement (the ₱20/kg "Benteng Bigas Meron Na" programme line appears in DA's own monitoring), so
some of that decline is policy, not season. The correct implementation is to **compute seasonality
from the full 2018–2026 PSA series inside the existing analytics engine** and let the figure be
reproducible from stored observations, exactly as the platform's own rule requires.

### Per-group guidance, with confidence marked

| Group | Direction the research supports | Confidence |
| --- | --- | --- |
| **All fresh commodities** | Nov–Mar is the wet, storm-exposed, harvest-and-transport-disrupted half of the year; Apr–Sep is the drier half. Any supply-driven price pressure should be *looked for* in Nov–Mar. | **High** for the climate cause; **unverified** for the price effect — no local price-vs-rainfall study was found |
| **Rice** | 2025 provincial observation: peak Jan–Feb, trough Jul–Aug. | **Low as seasonality** — single year, policy-contaminated. Recompute from 2018–2026 before display |
| **Fish and seafood** | Nov–Mar amihan swell constrains small-boat municipal fishing, which would tighten supply. | **Low — inference only.** Derived from the surf season (Nov–Mar, "big waves in constant motion") coinciding with peak rainfall. No catch-per-month or fish-price-per-month series for this coast was obtained |
| **Coconut** | 2025 matured coconut rose ₱23.75 → ₱28.63/piece. | This is **trend, not seasonality**. Do not present as a seasonal peak |
| **Vegetables** | Type II rainfall makes Nov–Mar the harder growing/harvest window. | **Low** — no Caraga vegetable cropping calendar was found |
| **Meat / poultry / eggs — December demand peak** | **NOT VERIFIED.** No source in any track establishes a December demand peak for this region. | **Do not assert.** The current seed sets `PeakMonth = 12` for meat, poultry, eggs, bangus and tilapia — that is a synthetic-data choice and must never surface as a finding |
| **Typhoon-driven spikes** | Hazard level is high and damage mechanisms are documented; month-by-month cyclone frequency for this coast is **not** in the research. | **High** for exposure, **unverified** for which months |

### The gap that matters most

**No published cropping or harvest calendar for palay, coconut or any other commodity in Surigao del
Sur or Caraga was located.** PSA's quarterly palay-by-province releases would answer it but were
unreachable behind a bot wall. Until that is obtained, or the Provincial/Municipal Agriculture Office
supplies one, **the platform must not label any month "harvest" or "lean"**. Derive seasonal indices
from observations and say so.

---

## 3. Data source verdict

**Blunt answer: no. There is no API — public, keyed, paid or scrapable — that supplies
municipality-level monthly retail prices for Carrascal, Cantilan, Madrid, Carmen or Lanuza. That data
does not exist in published form anywhere.**

Evidence for the negative, not an assumption:

- **PSA OpenSTAT** — the one real, working, unauthenticated price API. Its `Geolocation` dimension has
  119 values: national, regions, provinces and a handful of cities. Caraga's entries are the four
  provinces plus Dinagat Islands and City of Butuan. **Province is the floor.**
- **DA national Bantay Presyo** — 3,256 PDFs, no API, and scoped to **NCR wet markets only** (36 named
  markets). Names, specifications and units transfer to this project; **price levels must not**.
- **DA RFO XIII Caraga** — 742 per-market PDFs. All 742 filenames were searched for Carrascal,
  Cantilan, Madrid, Carmen, Lanuza, Bislig, Tagbina, Barobo, Lianga, Cortes, Marihatag and Hinatuan:
  **zero hits for each**. The only Surigao del Sur market covered is **Luha Public Market, Tandag**
  (112 PDFs, daily, text-extractable).
- **BFAR** — 70 fish price PDFs, every one NCR. Caraga BFAR has a "Price Monitoring" nav entry that
  publishes no price files.
- **data.gov.ph** — real backend at `api.data.gov.ph`, but every route returns HTTP 401
  `"API Key not found."` and no public key documentation exists. Unusable; no agricultural price
  dataset could even be enumerated.
- **DTI SRP** — PDF only, national, brand-and-pack-size. Wrong shape regardless of format.
- **World Bank RTFP** — reaches "Surigao del Sur" and "Tandag" but is explicitly "direct price
  measurement **and Machine Learning estimation of missing price data**" with `trust_*` and
  `spatially_interpolated` columns. **Disqualified**: this platform requires every figure to be
  reproducible from stored observations, and much of RTFP is modelled.
- **PhilRice Ricelytics, PhilMech, FAO FPMA** — no confirmable public API (endpoints returned 404).

### The realistic path to real data

1. **Ship PSA OpenSTAT as the provincial benchmark now.** `POST` to
   `https://openstat.psa.gov.ph/PXWeb/api/v1/en/DB/2M/2018NEW/0042M4ARN01.px` … `11.px`,
   `Geolocation = 166800000` (Surigao del Sur), no auth, browser User-Agent required, CSV/JSON/
   JSON-stat/SDMX/XLSX all confirmed HTTP 200. Limits: 1,000 cells per query, 10 calls per 10 s, CORS
   enabled. Missing cells return `..`. 54 series × 2018–2026 monthly.
2. **Primary-collect the municipal observations** through the CSV ingestion path that already exists.
   That means the Municipal Agriculture Office or market office in each of the five towns, or own
   enumerators. **Blocker:** the existence, location and market days of a public market in any of the
   five municipalities could not be verified from any official source — resolve by direct LGU
   contact, not inference.
3. **Optional second local series: scrape DA Caraga's Luha Public Market, Tandag PDFs** — daily,
   digitally generated (fonts, no page images), so text-extractable. Tandag is not in the cluster but
   is the nearest daily market series in the province.
4. **Cross-check with WFP via HDX** — `wfp_food_prices_phl.csv`, monthly, one "Surigao del Sur"
   market (id 4363, 2020-05→2026-06, 52 commodities) plus a non-overlapping historic "Tandag" series
   (id 182, 2008-01→2019-06). Useful as an independent check on PSA, not as a municipal source.

**Architectural recommendation.** Frame PSA as the *provincial benchmark* each municipal series is
compared against, and say plainly on the provenance page that municipal observations are locally
collected and have no upstream PSA lineage. That is both honest and a better feature than implying
municipal data was available upstream. The current seeded history is synthetic and already labelled
`Synthetic — Demo`; keep that discipline when the real PSA series lands by giving it its own
`DatasetImport` provider string naming PSA OpenSTAT, the table and the query date.

---

## 4. Factual context for the five municipalities

All figures PSA. Population, households and barangay counts are the 2024 POPCEN (reference date
01 July 2024), declared official by the President on 17 July 2025, read from OpenSTAT table
`0131A6DTHP2`. Land area is from OpenSTAT table `0221A6DLPD0`, published with the same census.
Income class is the RA 11964 classification effective 01 January 2025 (BLGF MC No. 020.2024 / DOF
Order No. 074.2024, Annex A). Poverty incidence is the 2023 City- and Municipal-Level Poverty
Estimates, released 06 February 2026. **All five are coastal.**

> **Corrected during implementation.** This section originally gave land areas from PSA 2015 Census
> Report No. 3 and household counts that matched neither PSA release. PSA has restated the land areas
> substantially — Carmen 160.01 km² became 291.44 km², Cantilan 240.10 became 169.84 — and only the
> current areas reproduce the population density PSA publishes. The figures below are the verified
> current ones. Anything quoting 160.01 for Carmen is citing the 2015 vintage.

| | Carrascal | Cantilan | Madrid | Carmen | Lanuza |
| --- | --- | --- | --- | --- | --- |
| PSGC | 1606807000 | 1606805000 | 1606813000 | 1606806000 | 1606810000 |
| PSGC (legacy 6-digit) | 166807 | 166805 | 166813 | 166806 | 166810 |
| Population 2024 | 25,672 | 34,233 | 16,872 | 11,859 | 13,750 |
| Population 2020 | 24,586 | 34,060 | 16,653 | 11,720 | 13,642 |
| Households 2024 | 5,943 | 8,092 | 4,270 | 2,723 | 3,372 |
| Land area | 330.65 km² | 169.84 km² | 122.79 km² | 291.44 km² | 292.27 km² |
| Density 2024 (PSA published) | 78 | 202 | 137 | 41 | 47 |
| Barangays | 14 | 17 | 14 | 8 | 13 |
| Coast | Philippine Sea | Philippine Sea | Philippine Sea | Lanuza Bay | Lanuza Bay |
| Income class (2025) | 1st | 1st | 3rd | 4th | 3rd |
| Income class (pre-2025) | 4th | 2nd | 4th | 5th | 4th |
| Poverty incidence 2023 | 10.68% | 12.31% | 12.10% | 18.33% | 17.55% |
| — 90% interval | 7.40–13.95 | 10.28–14.34 | 9.62–14.58 | 12.95–23.71 | 13.82–21.28 |
| ZIP | 8318 | 8317 | 8316 | 8315 | 8314 |

Five-municipality 2024 total **102,386** — this is the sum of the five PSA figures, **not a published
aggregate**; label it as computed if displayed.

**Two traps when re-deriving any of this.** Caraga contains two municipalities named Carmen (the other
is in Agusan del Norte, 2024 population 23,304) and PSA's national poverty file lists seven Carmens, so
every extraction must be scoped by province or PSGC. And the poverty figures are *modelled small-area
estimates*, not measurements: their 90% intervals overlap heavily, so the five must never be ranked
against each other on poverty.

Notes safe to display, each traceable:

- **Carrascal** — nickel mining is the dominant formal industry; MGB Caraga publishes quick-facts
  sheets for CTPCMC-Dahican and Carrascal Nickel Corp. Its jump from 4th to 1st income class is
  consistent with that (the causal link is my reading, not a sourced statement).
- **Cantilan** — "The main part is agriculture (rice, coconut palms), animal breeding (water buffalos,
  pigs and chickens) and coastal fishing." Historical "Cradle of Towns"; hosts NEMSU Cantilan campus,
  the cluster's higher-education institution; Cantilan River harbour takes pump boats only while
  Consuelo Port takes larger ships; Lanuza is formally described as belonging to "the economic zone
  of Cantilan". Largest population of the five.
- **Madrid** — rice on San Manuel silt loam (4,617 ha, 32.69% of its 14,122 ha); the Carac-an River is
  the main irrigation source for Madrid *and* Cantilan and the cluster's main sand-and-gravel source;
  Bayogo Irrigation Dam; Daan Union fish cage and pen.
- **Carmen** — smallest population, smallest barangay count (8), highest poverty incidence (18.33%)
  and lowest income class (4th) of the five. No industry description was found in any source.
- **Lanuza** — "Business opportunity is mainly dependent on agriculture, fishing, and eco-tourism."
  DOT lists the Lanuza Surfing Site in Barangay Sibahay with "one of the country's longest
  right-hander waves in the Pacific Ocean" at the Doot Poktoy River, best time to visit
  October–December. Lanuza Bay is the cluster's fishing ground.

**Cluster name.** CARCANMADCARLAN is verified as a real, currently-used name for these exact five
municipalities — used by SURSECO II (which states the area was energized 10 November 1983) and in
peer-reviewed work from 2018 and 2025. Chronology: CARCANLAN → CARCANMADLAN (1953, Madrid created) →
CARCANMADCARLAN (1971, RA 6367 created Carmen out of Lanuza).

**Correction the UI must respect:** CARCANMADCARLAN is **not** the coastal-resource alliance. The
formal inter-LGU body is the **Lanuza Bay Development Alliance (LBDA)**, whose membership differs —
an ESSC report names seven LGUs (the five plus Cortes and Tandag), and a 2019 paper describes the
LBDA focus area as Carrascal, Cantilan, Madrid, Lanuza and **Cortes** (Carmen out). Never label the
five as an alliance or a fisheries-governance unit; it is a service/settlement cluster.

**Data-quality trap:** the lead sentence of the English Wikipedia "Cantilan" article states the 2024
population as 8,115. That is the household count. The correct figure is **34,233**. Do not scrape
that lead.

---

## 5. Regional agricultural context (verified, province/region level only)

- **Coconut** — Caraga: 272,093 ha, 46% of regional agricultural land, 14% of total land area, average
  yield 48 nuts per tree per year, ~126,000 farmers, ~₱6 billion 2019 production; an RDC priority
  cluster.
- **Palay** — Caraga produced 467,744 MT in 2021. For 2024, PSA states Agusan del Sur contributed
  54.41% of regional palay (312,379.60 MT) and **Surigao del Sur ranked second with 17.61%**. The
  implied regional total (~574,100 MT) and Surigao del Sur volume (~101,100 MT) are **arithmetic, not
  published** — flag if displayed.
- **Other crops named for the region** by PSA/DA sources: corn, banana, rubber, oil palm, calamansi,
  mango, coffee, abaca. Abaca is confirmed "economically important" to the region. DA-PRDP Caraga has
  funded green-coffee-bean consolidation in Tagbina, Surigao del Sur.
- **Sand and gravel** — MGB Region XIII publishes an annual non-metallic price monitor (e.g. ₱6,000.00
  per 10-wheeler truck). Relevant because Madrid's Carac-an River is the cluster's main source. Out
  of scope for a food price platform, but it is the only *local* price series with a per-truck unit,
  so do not let it leak into the kg/piece/litre vocabulary.
- **Provincial CPI** — PSA RSSO Caraga issues a monthly Summary Inflation Report per province
  (2018=100). Verified values for Surigao del Sur: March 2024 headline 5.4% (Feb 2024 4.8%), August
  2024 5.2%, January 2025 2.2% (December 2024 2.9%). The underlying instrument is named as the
  **"Retail Price Survey of Commodities for the Generation of Consumer Price Index"** — the same
  survey behind the OpenSTAT tables. Provincial CPI is also on the API
  (`2M/PI/CPI/2018NEW/0012M4ACP22.px`, 354 commodity descriptions, Jan 2018–Aug 2026), which makes a
  legitimate "provincial inflation context" panel possible.

---

## 6. Claims I am NOT confident about — do not present as fact

### Not verified at all

1. Any **municipal-level retail price series** for the five towns. None exists in published form.
2. The **existence, name, location or market days of a public market** in any of the five
   municipalities. No official LGU, DILG or COA document was retrievable. This is the single biggest
   operational blocker to municipal collection.
3. A **published harvest/lean-month calendar** for palay, coconut or anything else in Surigao del Sur
   or Caraga.
4. **Municipal-level crop production or area planted** for any of the five towns.
5. **Province-level crop production** for anything other than the palay share.
6. **Caraga or Surigao del Sur fishery production tonnage by species.** The species-ranked table found
   (seaweed, milkfish, tilapia, Bali sardinella, roundscad, big-eyed scad, yellowfin tuna, frigate
   tuna, squid) is **national**. A Caraga release showing a subsector falling from 8,790.5 MT (2020)
   to 8,496.9 MT (2021) does not identify the subsector and is unusable.
7. A **PSA "Price Situationer" edition specifically for Surigao del Sur.** Every instance verified
   covers Agusan del Norte / Butuan City.
8. A **water district, development council or LGU alliance formally chartered as CARCANMADCARLAN.**
9. A **DENR "model area" designation** for the cluster — the only claim appears on a personal blog.
10. **Abaca production volume** for Surigao del Sur.
11. **December demand peak** for meat, poultry, eggs or fish in this region.
12. **Month-by-month typhoon frequency** for this coast (hazard level is verified; monthly
    distribution is not).
13. Whether a **DTI SRP bulletin newer than 01 February 2025** exists.
14. **PSA's written unit/methodology definitions** — the technical-notes PDFs returned Cloudflare
    challenges. Unit facts here rest on the OpenSTAT commodity descriptions (primary, but not the
    prose methodology).
15. **`bundle` / `tali` / `tray` as official pricing units** — not found in any national list.
16. **Any trade-volume or market-throughput figure for Cantilan** as the cluster's commercial centre.
17. Whether the local-name column should be **Surigaonon or Cebuano rather than Filipino/Tagalog**.
    Not researched. Every local name in §1 is the Filipino/Tagalog token used by PSA or DA.

### Pairs I could not verify, which the project may already assume

These common Filipino names were **not** found paired with their English name in any official
monitoring description read: **Talong** = Eggplant, **Kalabasa** = Squash, **Repolyo** = Cabbage,
**Sitaw** = String Beans (DA's closest official token is `Pole Sitao`), **Talbos ng Kamote** = Camote
Tops, plus the obvious **Bawang / Sibuyas / Luya / Kamatis / Karot / Niyog / Buko**. They are
plausibly correct and in universal use — but they are not sourced, so §1 leaves them `—`. If they are
shipped, label the column "common name" rather than implying an official source.
**Alamang is not a monitored commodity**; PSA's nearest entry is `FRESH SHRIMP, ACETES, MEDIUM` with
no local name given.

### Weakly sourced — attribute to the weak source or omit

- "Over six thousand hectares of government-irrigated lands" in the cluster — traces to a 1980 local
  history book.
- "Madrid became the center of trade and commerce in the area" — unsourced article text, and it
  competes with the sourced description of Cantilan as an economic zone.
- The Lanuza Bay fry-fisheries executive summary — Scribd-hosted; no primary government copy
  reachable. The underlying research project appears legitimate.
- Surigao del Sur total land area of 445,216 ha as it appears in Madrid's article — contradicts PSA's
  4,932.70 km². Prefer PSA.
- Lanuza's surf season: DOT says best October–December; Wikipedia says November–March. Both cited; do
  not average them.

### Derived by me, not published

- Five-municipality 2024 population total **102,386**. (Corrected during implementation: this section originally stated 102,286, off by 100.)
- Implied 2024 Caraga palay total ~574,100 MT and Surigao del Sur ~101,100 MT.
- The link between Carrascal's nickel mining and its 4th→1st income-class jump.
- The inference that amihan swell (Nov–Mar) constrains small-boat fishing and would tighten fish
  supply. Plausible and mechanistically clear, but no catch or price series confirms it.
- DA Bantay Presyo price *levels* as a Caraga proxy: **explicitly invalid.** Its own header scopes it
  to NCR. Names, specifications and units transfer; prices do not.

---

## SOURCES

### PSA — prices, API, census
- PSA OpenSTAT PX-Web API base — https://openstat.psa.gov.ph/PXWeb/api/v1/en/DB
- Retail price tables (Surigao del Sur = Geolocation `166800000`) —
  `https://openstat.psa.gov.ph/PXWeb/api/v1/en/DB/2M/2018NEW/0042M4ARN01.px` … `0042M4ARN11.px`
- Provincial CPI table — `https://openstat.psa.gov.ph/PXWeb/api/v1/en/DB/2M/PI/CPI/2018NEW/0012M4ACP22.px`
- 2024 POPCEN counts declared official — https://psa.gov.ph/content/2024-census-population-popcen-population-counts-declared-official-president
- RSSO Caraga, Surigao del Sur CPI March 2024 — https://rssocaraga.psa.gov.ph/system/files/attachment-dir/Special-Release-on-CPI_March-2024_Surigao-del-Sur.pdf
- RSSO Caraga, Surigao del Sur CPI August 2024 — https://rssocaraga.psa.gov.ph/system/files/attachment-dir/SDS-SR-CPI_August2024.pdf
- RSSO Caraga, Surigao del Sur CPI January 2025 — https://rssocaraga.psa.gov.ph/system/files/attachment-dir/SDS-SR-WPR2025081.pdf
- RSSO Caraga regional CPI May 2024 (names the Retail Price Survey instrument) — https://rssocaraga.psa.gov.ph/system/files/attachment-dir/RSSO-SR_CPI_May_2024_Caraga(signed).pdf
- RSSO Caraga Palay Situation Report 2021 — https://rssocaraga.psa.gov.ph/system/files/attachment-dir/Special%20Release_Caraga%20Palay%20Situation%20Report%20for%202021_0.pdf
- RSSO Caraga 2024 palay shares by province — https://rssocaraga.psa.gov.ph/system/files/attachment-dir/ADS-SR-WPR2025224.pdf
- PSA Price Situationer of Selected Agricultural Commodities (Agusan del Norte instances) — https://rssocaraga.psa.gov.ph/system/files/attachment-dir/ADN-SR-PriceSituationerAgriCommodities-ADN.pdf
- PSA Fisheries Situation Report Jan–Dec 2024 infographic (**national**, not Caraga) — https://psa.gov.ph/sites/default/files/infographics/Infographics%20on%20Fisheries%20Situation%20Report,%20January%20to%20December%202024_0.pdf

### DA / BFAR / DTI — commodity definitions and units
- DA price monitoring hub (Bantay Presyo, NCR scope) — https://www.da.gov.ph/price-monitoring/
- DA Weekly Average Prices sample — https://www.da.gov.ph/wp-content/uploads/2026/09/Weekly-Average-Prices-August-31-September-6-2026.pdf
- DA RFO XIII Caraga price monitoring — https://caraga.da.gov.ph/price-monitoring/
- DA Caraga, Luha Public Market Tandag sample PDF — https://caraga.da.gov.ph/wp-content/uploads/PriceMonitoring/FY2026/LuhaTandagSDS/April/Luha-Public-Market-April-10-2026.pdf
- BFAR fish price monitoring (NCR only) — https://www.bfar.da.gov.ph/market-development-services/fish-and-fishery-product-price-monitoring-service/
- DTI SRP bulletin, as of 01 Feb 2025 — https://www.dti.gov.ph/wp-content/uploads/2025/08/BNPCSRPBULLETIN01FEBRUARY2025.002.pdf

### Climate and hazard
- PAGASA Climatological Normals 1991–2020, Surigao — https://pubfiles.pagasa.dost.gov.ph/pagasaweb/files/cad/CLIMATOLOGICAL%20NORMALS%20(1991-2020)/SURIGAO.pdf
- PAGASA Climatological Normals 1991–2020, Hinatuan — https://pubfiles.pagasa.dost.gov.ph/pagasaweb/files/cad/CLIMATOLOGICAL%20NORMALS%20(1991-2020)/HINATUAN.pdf
- PAGASA end of habagat / transition to amihan, 06 Oct 2025 — https://pubfiles.pagasa.dost.gov.ph/pagasaweb/files/climate/monthlyclimateassessment/10102025__MCAO_LaNinaAlert_OS.pdf
- PAGASA habagat onset press release, 20 May 2026 — https://pubfiles.pagasa.dost.gov.ph/pagasaweb/files/piias/press_release/6a1a1ccd5b8c1_Start_Habagat_05202026_OS.pdf
- ThinkHazard cyclone rating, Surigao del Sur — https://thinkhazard.org/en/report/24278-philippines-region-xiii-caraga-surigao-del-sur/CY
- PCO situation briefing, TS Auring in Caraga, Feb 2021 — https://mirror.pco.gov.ph/wp-content/uploads/2021/02/20210223-SITUATION-BRIEFING-ON-THE-EFFECTS-OF-TROPICAL-STORM-AURING-IN-THE-CARAGA-REGION-PRESIDED-OVER-BY-PRESIDENT-RODRIGO-ROA-DUTERTE.pdf

### Agriculture and fisheries, Caraga / CARCANMADCARLAN
- Caraga RDC Resolution No. 33 s.2021 on coconut, via PCA — https://www.pca.gov.ph/images/pdf/issuances/20210624_Resolution_RDCRes33.pdf
- Abaca as economically important in Caraga (BBTV research) — https://catalog.lib.kyushu-u.ac.jp/opac_download_md/7395746/2025_p1783.pdf
- DA-PRDP Caraga newsletter, green coffee bean consolidation Tagbina — https://issuu.com/rpco13/docs/2nd_qtr_2024_newsletter_digital_copy
- Catch composition of surit fishing, Cantilan (Avenido et al., 2018) — http://sci-int.com/pdf/636543918724044999.edited.pdf
- Daniog River freshwater fish survey, Lanuza (Estal-Mercado, 2018) — http://sci-int.com/pdf/636541574473448742.edited.pdf
- Haribon, danggit enterprise in Surigao del Sur — https://goharibon.wordpress.com/2015/10/15/haribon-launches-danggit-enterprise-in-surigao-del-sur/
- Haribon, Lanuza Marine Park and surit-surit fishing — https://goharibon.wordpress.com/2016/05/05/filipina-leads-protection-of-lanuza-marine-park/
- Lanuza Bay fry fisheries executive summary (**weak source — Scribd**) — https://www.scribd.com/document/486390503/Executive-Summary-Lanuza-Bay-revised
- ESSC report on the Lanuza Bay Development Alliance (seven LGUs) — https://essc.org.ph/content/wp-content/uploads/2011/03/essc-pwg_report_lanuza_bay_development_alliance_surigao_del_sur1.pdf
- LBDA focus area map, 2019 paper (Cortes in, Carmen out) — https://www.researchgate.net/figure/Map-of-the-Philippines-showing-the-Lanuza-Bay-Development-Alliance-focus-area-Surigao_fig1_337988750
- MGB Region XIII non-metallic price monitor 2025 — https://caraga.mgb.gov.ph/wp-content/uploads/2026/06/ROXIII_2025-Non-metallic-Price-Monitor.pdf
- MGB Caraga CTPCMC-Dahican quick facts — https://caraga.mgb.gov.ph/wp-content/uploads/MGB-ROXIII-2023-CTPCMC-Dahican-Quick-Facts-1.pdf

### Cluster identity and municipal profile
- SURSECO II (1983 energization of the CARCANMADCARLAN area) — https://www.surseco2.com.ph/
- Mercado, *Economic Condition of Street Vegetable Vendors…* (2018) — http://sci-int.com/pdf/636587857936451549.pdf
- Contemporary academic usage of "CarCanMadCarLan" (2025) — http://www.ijmrset.com/upload/68_ABILISTO%20A%20Digital%20Platform%20Connecting%20Skilled%20Workers%20and%20Clients.pdf
- Micro food vendor studies in the five towns — https://ssdsu.academia.edu/ROZETTEEMERCADO
- BLGF MC No. 020.2024 / DOF Order No. 074.2024 Annex A (income reclassification) — https://santafe-nvizcaya.gov.ph/wp-content/uploads/2025/01/04.-BLGF-MC-No.-020.2024.pdf
- PhilAtlas, Surigao del Sur (PSA-sourced land area and coastal status) — https://www.philatlas.com/mindanao/caraga/surigao-del-sur.html
- DOT, Lanuza Surfing Site — https://www.tourism.gov.ph/explore/lanuza-surfing-site/
- Wikipedia (infoboxes citing PSA/DILG; **see the Cantilan lead-sentence warning in §4**) —
  https://en.wikipedia.org/wiki/Carcanmadcarlan ·
  https://en.wikipedia.org/wiki/Carrascal ·
  https://en.wikipedia.org/wiki/Cantilan ·
  https://en.wikipedia.org/wiki/Madrid,_Surigao_del_Sur ·
  https://en.wikipedia.org/wiki/Carmen,_Surigao_del_Sur ·
  https://en.wikipedia.org/wiki/Lanuza,_Surigao_del_Sur

### International cross-checks
- WFP food prices for the Philippines, HDX CSV — https://data.humdata.org/dataset/ea251823-8694-47b4-82d0-7d27f00e8aba/resource/9a842d72-0d7d-4922-ad0e-eb8106c1ab0e/download/wfp_food_prices_phl.csv
- HDX CKAN API — https://data.humdata.org/api/3/action/package_search
- World Bank RTFP microdata catalogue (**partly modelled — disqualified as an observation source**) — https://microdata.worldbank.org/catalog/6172
- FAO GIEWS FPMA tool (**no public API confirmed**) — https://fpma.fao.org/giews/food-prices/tool/public/
- PhilRice Ricelytics (**no public API confirmed**) — https://ricelytics.philrice.gov.ph/

### Companion document
- `Docs/Research/PH_Commodity_Monitoring_Reference.md` — verbatim PSA and DA commodity lists,
  specifications, units and the full English↔Filipino name pairs, with per-claim source URLs.
