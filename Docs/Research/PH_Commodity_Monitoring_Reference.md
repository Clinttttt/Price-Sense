# Philippine commodity price monitoring — official lists, units and names

Research reference for expanding PriceSense CARCANMADCARLAN. Every entry below was read out of a
primary government file or API response. Nothing here is inferred or filled in from memory; items
that could **not** be verified are listed in section 8 and are not silently included.

Retrieved 13 September 2026.

---

## 1. Sources used, and what each one is

| Source | What it is | URL |
| --- | --- | --- |
| DA Bantay Presyo — Weekly Average Retail Price of Selected Agri-Fishery Commodities in NCR Markets | Weekly PDF, one row per commodity with specification + unit. Published by DA Agribusiness and Marketing Assistance Service (DA-AMAS). | https://www.da.gov.ph/price-monitoring/ · sample used: https://www.da.gov.ph/wp-content/uploads/2026/09/Weekly-Average-Prices-August-31-September-6-2026.pdf |
| DA Daily Price Index (NCR) | Daily PDF, prevailing retail price per commodity; longer list than the weekly (adds beef/pork/chicken cuts, imported variants). | https://www.da.gov.ph/wp-content/uploads/2026/09/September-13-2026-DPI-AFC.pdf |
| PSA Retail Price Survey (RPS) of Commodities for the Generation of the CPI | The statistical series behind PSA's "Price Situationer of Selected Agricultural Commodities". Published as 11 commodity-group tables in PSA OpenStat. | https://openstat.psa.gov.ph/PXWeb/pxweb/en/DB/DB__2M__2018NEW/ (API: `https://openstat.psa.gov.ph/PXWeb/api/v1/en/DB/2M/2018NEW/`) |
| DTI SRP Bulletin — Suggested Retail Prices of Basic Necessities and Prime Commodities, as of 01 February 2025 | Brand-and-pack-size level SRP list. | https://www.dti.gov.ph/wp-content/uploads/2025/08/BNPCSRPBULLETIN01FEBRUARY2025.002.pdf |
| Joint DTI-DA-DOE Administrative Order No. 17-01, s. 2017 | Enumerates the statutory lists of "basic necessities" and "prime commodities" as expanded by RA 10623 (amending RA 7581, the Price Act). | https://www.aseanconsumer.org/file/post_image/Joint+DTI-DA-DOE+Adm+Order+No.+17-01_+S2017.pdf |
| RA 7581 (Price Act), original text | Original 1992 enumeration. | https://car.dilg.gov.ph/wp-content/uploads/2026/03/RA_RA_7581.pdf |
| DTI e-Presyo (Online Price Monitoring System) | DTI's price monitoring portal for BNPCs. | https://www.dti.gov.ph/dti-consumer-space/ · https://fairtrade.dti.gov.ph/about/history-of-fteb/ |

### Geographic granularity — important for this project

PSA's retail price tables carry **119 geolocations: national, region, province, and a small number of
cities** (Caraga entries are exactly: `..XIII - Caraga`, `....Agusan del Norte`, `....Agusan del Sur`,
`....Dinagat Islands`, `....Surigao del Norte`, `....Surigao del Sur`, `....City of Butuan`).

**Surigao del Sur (geolocation code `166800000`) is a published series with real monthly values.**
Carrascal, Cantilan, Madrid, Carmen and Lanuza are **not** present — no national agency publishes
municipal-level retail prices for them. Province level is the finest official granularity available.

DA Bantay Presyo covers **NCR wet markets only** (36 named markets in the weekly report, 31 in the
daily). It is a source of *commodity definitions and units*, not of Caraga prices.

---

## 2. DA Bantay Presyo — category names and commodity list

DA's own category headings, verbatim, in publication order:

`KADIWA RICE-FOR-ALL` · `IMPORTED COMMERCIAL RICE` · `LOCAL COMMERCIAL RICE` · `CORN PRODUCTS` ·
`LEGUMES` · `FISH PRODUCTS` · `BEEF PRODUCTS` (weekly) / `BEEF MEAT PRODUCTS`, `PORK MEAT PRODUCTS`,
`OTHER LIVESTOCK MEAT PRODUCTS`, `POULTRY PRODUCTS` (daily) · `LOWLAND VEGETABLES` ·
`HIGHLAND VEGETABLES` · `SPICES` · `FRUITS` · `OTHER BASIC COMMODITIES`

Unit rule, quoted from the Daily Price Index note (c):

> Agri-fishery commodities except egg: Peso per Kilogram · Eggs: Peso per Piece ·
> Salt and Sugar: Peso per Kilogram · Cooking Oil: Peso per Liter and/or Milliliter

Note (a): *"Prevailing price is defined as the average price at which any basic necessity has been
sold in a given area. This is computed as the average price using arithmetic mean formula."*

### 2.1 Rice and corn

| Commodity | Specification | Unit |
| --- | --- | --- |
| P20 Benteng Bigas Meron Na (KADIWA Rice-for-All) | — | kg |
| Basmati (imported / local) | — | kg |
| Glutinous (imported / local) | — | kg |
| Japonica/Jasponica (imported / local) | — | kg |
| Other Special Rice (imported / local) | White Rice | kg |
| Premium (imported / local) | 5% broken | kg |
| Well Milled (imported / local) | 1-19% bran streak | kg |
| Regular Milled (imported / local) | 20-40% bran streak | kg |
| Corn (White) | Cob, Glutinous | kg |
| Corn (Yellow) | Cob, Sweet Corn | kg |
| Corn Grits (White, Food Grade) | — | kg |
| Corn Grits (Yellow, Food Grade) | — | kg |
| Corn Cracked (Yellow, Feed Grade) | — | kg |
| Corn Grits (Feed Grade) | — | kg |
| Mungbean (LEGUMES) | — | kg |

### 2.2 Fish products

| Commodity | Specification | Unit |
| --- | --- | --- |
| Alumahan (Indian Mackerel) | Medium (4-6 pcs/kg) | kg |
| Bangus, Large | Large (1-2 pcs) | kg |
| Bangus, Medium | Medium (3-4 pcs/kg) | kg |
| Bonito (Frigate Tuna) | — | kg |
| Galunggong, Local | Male, Medium (12-14 pcs/kg) | kg |
| Galunggong, Imported | Male, Medium (12-14 pcs/kg) | kg |
| Tanigue | Fresh, Whole Round | kg |
| Mackerel, Imported | Frozen, Whole Round | kg |
| Pampano, Local / Imported | — | kg |
| Salmon Belly, Local / Imported | — | kg |
| Salmon Head, Local / Imported | — | kg |
| Sardines (Tamban) | — | kg |
| Squid (Pusit Bisaya), Local | Medium | kg |
| Squid, Imported | — | kg |
| Tambakol (Yellow-Fin Tuna), Local | Medium, Fresh or Chilled | kg |
| Tambakol (Yellow-Fin Tuna), Imported | Medium, Frozen | kg |
| Tilapia | Medium (5-6 pcs/kg) | kg |

### 2.3 Meat and poultry

Weekly report (short list): Beef Brisket Local (Meat with Bones), Beef Rump Local (Lean
Meat/Tapadera), Pork Belly (Liempo) Local & Imported, Pork Picnic Shoulder (Kasim) Local &
Imported, Whole Chicken Local (Fully Dressed) — all per kg.

Daily Price Index adds a full cut breakdown, each with a Local and Imported row, all per kg:

- **Beef:** Brisket, Chuck, Forequarter, Fore Limb, Flank, Loin, Plate, Rib Eye, Rib Set, Rump,
  Short Ribs, Sirloin, Striploin, Tenderloin, Tongue
- **Pork:** Belly (Liempo), Boston Shoulder, Chop, Fore Shank, Head, Hind Leg (Pigue), Hind Shank,
  Loin, Offals, Picnic Shoulder (Kasim), Rind/Skin, Spare Ribs
- **Other livestock:** Carabeef Forequarter, Carabeef Meat, Carabeef Rump Steak, Carabeef
  Trimmings, Lamb Meat
- **Poultry:** Chicken Breast, Drumstick, Feet, Leg Quarter, Liver, Neck, Rind/Skin, Thigh, Wing,
  Whole Chicken — brand-specified as `Magnolia`, `Bounty Fresh`, `Unbranded, Fresh` or
  `Fully Dressed`; plus Duck Meat and Peckin Duck

**Eggs — priced per piece, graded by weight:**

| Commodity | Specification | Unit |
| --- | --- | --- |
| Chicken Egg (White, Pewee) | 41-45 grams/pc | pc |
| Chicken Egg (White, Extra Small) | 46-50 grams/pc | pc |
| Chicken Egg (White, Small) | 51-55 grams/pc | pc |
| Chicken Egg (White, Medium) | 56-60 grams/pc | pc |
| Chicken Egg (White, Large) | 61-65 grams/pc | pc |
| Chicken Egg (White, Extra Large) | 66-70 grams/pc | pc |
| Chicken Egg (White, Jumbo) | 71> grams/pc | pc |
| Chicken Egg (Brown, Medium / Large / Extra Large) | Medium / Large / Extra Large | pc |

### 2.4 Vegetables, spices, fruits, other basic commodities

**LOWLAND VEGETABLES** (all per kg): Ampalaya `4-5 pcs/kg`; Chilli (Green), Local
`Haba/Panigang`; Eggplant `3-4 Small Bundles`; Native Pechay `3-4 Small Bundles`; Pole Sitao
`3-4 Small Bundles`; Squash `Suprema Variety`; Tomato `15-18 pcs/kg`.

**HIGHLAND VEGETABLES** (all per kg): Bell Pepper (Green) and (Red), Local `Medium (151-250gm/pc)`;
Broccoli, Local `Medium (8-10 cm diameter/bunch hd)`; Cauliflower, Local `Medium (8-10 cm
diameter/bunch hd)`; Cabbage (Rare Ball) `510 gm - 1 kg/head`; Cabbage (Scorpio) `750 gm - 1
kg/head`; Cabbage (Wonder Ball) `510 gm - 1 kg/head`; Carrots, Local `8-10 pcs/kg`; Celery
`Medium (501-800 g)`; Chayote `Medium (301-400 g)`; Habichuelas/Baguio Beans, Local; Pechay Baguio;
Lettuce (Green Ice); Lettuce (Iceberg) `Medium (301-450 cm diameter/bunch hd)`; Lettuce (Romaine);
White Potato, Local `10-12 pcs/kg`. The daily report adds Imported rows for bell pepper, broccoli,
cauliflower, cabbage, carrots, lettuce and white potato.

**SPICES** (all per kg): Chilli (Red), Local `Tingala`; Tiger Chillies, Imported; Garlic,
Native/Local; Garlic, Imported; Ginger, Local `Fresh, Loose, Medium (150-300 gm)`; Ginger,
Imported; Red Onion, Local `13-15 pcs/kg`; Red Onion, Imported (Medium / Large); White Onion,
Local; White Onion, Imported (Medium / Large).

**FRUITS** (all per kg): Avocado; Banana (Lakatan) `8-10 pcs/kg`; Banana (Latundan) `10-12 pcs/kg`;
Banana (Saba); Calamansi; Mango (Carabao) `Ripe, 3-4 pcs/kg`; Melon; Papaya `Solo, Ripe, 2-3
pcs/kg`; Pomelo; Watermelon.

**OTHER BASIC COMMODITIES**: Salt (Rock) kg; Salt (Iodized) kg; Sugar (Refined / Washed / Brown)
kg; Cooking Oil (Palm) `350 ml/bottle` → ml and `1 Liter/bottle` → L; Cooking Oil (Coconut)
`350 ml/bottle` → ml and `1 Liter/bottle` → L; plus branded cooking oils in the daily report
(Minola 500/1000 ml, Spring 500/1000 ml, Palm Olein Jolly Brand 1000 ml).

---

## 3. PSA Retail Price Survey — classification and exact commodity descriptions

PSA groups the RPS into **11 commodity groups**, each its own OpenStat table
(`0042M4ARN01.px` … `0042M4ARN11.px`): Cereals · Rootcrops · Beans and Legumes · Condiments ·
Fruit Vegetables · Leafy Vegetables · Fruits · Commercial Crops · Livestock · Poultry · Fish.

PSA embeds the unit **inside the commodity description** (`, 1 KG` or `, 1 PC`). Dimensions are
Geolocation × Commodity × Year × Period, with Period = the 12 months plus `Annual`, years 2018-2026.

The `SdS` column below is verified from live queries for Surigao del Sur, calendar 2025: **Y** = 12
monthly values present, **—** = series exists nationally but is empty (`..`) for the province.

### Cereals (14)
| Commodity description (verbatim) | Unit | SdS |
| --- | --- | --- |
| RICE, WELL-MILLED, 1 KG | kg | Y |
| RICE, REGULAR-MILLED, 1 KG | kg | Y |
| RICE, SPECIAL, 1 KG | kg | Y |
| CORN GRITS, CORN NATIVE, 1 KG | kg | — |
| CORN GRITS, LOOSE, 1 KG | kg | — |
| CORN GRITS, WHITE, #10, 1 KG | kg | — |
| CORN GRITS, WHITE, #12, 1 KG | kg | — |
| CORN GRITS, WHITE, 1 KG | kg | — |
| CORN GRITS, YELLOW, 1 KG | kg | — |
| WHOLE CORN GRAIN, YELLOW, 1 KG | kg | — |
| WHOLE CORN ON THE COB, NATIVE, 1 KG | kg | — |
| WHOLE CORN ON THE COB, SWEET CORN, 1 KG | kg | — |
| WHOLE CORN ON THE COB, WHITE, 1 KG | kg | — |
| WHOLE CORN ON THE COB, YELLOW, 1 KG | kg | — |

### Rootcrops (25)
CARROT **Y** · TURNIP (SINGKAMAS) · RADDISH (LABANOS) *[sic — PSA spelling]* · POTATO **Y** ·
POTATO, BAGUIO, GOOD QUALITY · POTATO, IRISH (WHITE) · SWEET POTATO (CAMOTE) · SWEET POTATO
(CAMOTE), NATIVE · SWEET POTATO (CAMOTE), WHITE, MEDIUM · SWEET POTATO (CAMOTE), YELLOW **Y** ·
CASSAVA (KAMOTENG KAHOY) **Y** · UBE · GABI TUBERS · GABI TUBERS, CEBU **Y** · GABI TUBERS,
CEBU/BUTIG · GABI TUBERS, MALAGKIT WITH STALK · GABI TUBERS, NATIVE · GABI TUBERS, SAN FERNANDO ·
GABI TUBERS, TAGALOG · GABI TUBERS, WHITE · GABI TUBES, PLASTIC, CELLOPHANE *[sic]* · GABI,
MALAGKIT · KARLANG · PALAWAN, YELLOW · PAO GALLIANG, FRESH TUBER. All `, 1 KG`.

### Beans and Legumes (7)
RAW PEANUT, SHELLED · RAW PEANUT, SHELLED, RED COLOR, NATIVE **Y** · RAW PEANUT, UNSHELLED ·
RAW PEANUT, WITHOUT SHELL · STRING BEANS **Y** · BAGUIO BEANS **Y** · MONGGO, GREEN. All `, 1 KG`.

### Condiments (7)
GARLIC, IMPORTED · GARLIC, LOCAL · GARLIC, NATIVE **Y** · ONION RED CREOLE (BERMUDA RED) **Y** ·
ONION WHITE (YELLOW GRANEX) · ONION, NATIVE · GINGER, LOOSE **Y**. All `, 1 KG`.

### Fruit Vegetables (9)
CUCUMBER (PIPINO) **Y** · EGGPLANT, LONG, PURPLE **Y** · TOMATO **Y** · BITTER GOURD (AMPALAYA),
FRUIT **Y** · CHAYOTE · COMMON GOURD (UPO) · PATOLA **Y** · SQUASH **Y** · OKRA **Y**. All `, 1 KG`.

### Leafy Vegetables (12)
CABBAGE **Y** · CAULIFLOWER · BANANA BLOSSOM (PUSO NG SAGING) · ALUGBATI · CAMOTE TOPS ·
CHAYOTE LEAVES · GABI LEAVES · KANGKONG · MALUNGGAY · PECHAY, CHINESE · PECHAY, NATIVE **Y** ·
ONION LEAVES. All `, 1 KG`.

### Fruits (36)
FRESH FRUIT, AVOCADO **Y** · BANANA CARDAVA / LAKATAN **Y** / LATUNDAN **Y** / SABA (all
`MEDIUM`) · GUAVA, BAYABAS · MANGO CEBU RIPE MEDIUM / INDIAN MEDIUM / KALABAW RIPE MEDIUM **Y** /
NATIVE MEDIUM / NATIVE RIPE MEDIUM / PIKO RIPE MEDIUM / RIPE MEDIUM · PAPAYA MEDIUM / NATIVE
MEDIUM **Y** / NATIVE RIPE MEDIUM / SOLO MEDIUM / TAGALOG MEDIUM · PINEAPPLE, PINYA FORMOSA /
HAWAIIAN / MEDIUM **Y** · GRAPES / SEEDLESS / WITH SEEDS · GUYABANO · JACKFRUIT, LANGKA ·
LANZONES · RAMBUTAN · POMELO MEDIUM · ORANGE, DALANDAN MEDIUM · ORANGE, SINTONES MEDIUM ·
MANDARIN, DALANGHITA MEDIUM · CALAMANSI, LOOSE **Y** · APPLE, RED DELICIOUS MEDIUM ·
CANTALOUPE, MELON MEDIUM · WATERMELON, PAKWAN MEDIUM. All `, 1 KG`.

### Commercial Crops (2) — the only per-piece crop entries
| Commodity description | Unit | SdS |
| --- | --- | --- |
| MATURED COCONUT, MEDIUM, 1 PC | piece | Y |
| YOUNG COCONUT, MEDIUM, 1 PC | piece | Y |

### Livestock (13)
FRESH BEEF, BRISKET WITH BONES · FRESH BEEF, MEAT WITH BONES **Y** · FRESH BEEF, PURE MEAT **Y** ·
FRESH CARABEEF, MEAT WITH BONES · FRESH CARABEEF, PURE MEAT · FRESH PORK, KASIM **Y** ·
FRESH PORK, LIEMPO **Y** · FRESH PORK, MEAT WITH BONES **Y** · FRESH PORK, PATA, FORE (FRONT) ·
FRESH PORK, PORK CHOP · FRESH PORK, SPARE RIBS · EDIBLE OFFAL, LIVER, PORK **Y** ·
EDIBLE OFFAL, TRIPE (TUWALYA), BEEF. All `, 1 KG`.

### Poultry (15)
FRESH CHICKEN, BREAST · FRESH CHICKEN, FULLY DRESSED, BROILER **Y** · FRESH CHICKEN, LEGS ·
FRESH CHICKEN, NATIVE · FRESH CHICKEN, NATIVE, DRESSED, WHOLE · FRESH CHICKEN, WHOLE, DRESSED,
BOUNTY FRESH · FRESH CHICKEN, WINGS · EDIBLE OFFAL, FEET, CHICKEN · EDIBLE OFFAL, GIZZARD,
CHICKEN · EDIBLE OFFAL, GIZZARD, MAGNOLIA, CHICKEN · EDIBLE OFFAL, LIVER, CHICKEN, FRESH **Y** —
all `, 1 KG`. Then **per piece**: FRESH EGG, CHICKEN, MEDIUM, 1 PC **Y** · FRESH EGG, CHICKEN,
NATIVE, MEDIUM, 1 PC · FRESH EGG, DUCK, MEDIUM, 1 PC · FRESH EGG, QUAIL, LOOSE, 1 PC.

### Fish (57)
All `, 1 KG`. **Y** = has Surigao del Sur 2025 data.

Freshwater/brackish: CATFISH, HITO, MEDIUM · DALAG, MEDIUM · GUTOB, MEDIUM · LAGAO, MEDIUM ·
TILAPIA, MEDIUM.
Tuna group: ALOY/TULINGAN, MEDIUM · BARILIS, MEDIUM **Y** · BARILISION, MEDIUM ·
OCEANIC BONITO, TULINGANG PUTI, MEDIUM **Y** · SKIPJACK (GULYASAN), MEDIUM ·
TULINGAN (FRIGATE TUNA), MEDIUM · TUNA, YELLOW-FIN (TAMBAKOL), MEDIUM.
Small pelagics: BIG-EYED SCAD, MATAMBAKA, MEDIUM · BUDBURON, MEDIUM · BUDBURON, SMALL ·
BURAW/BORAO, MEDIUM · BUROT, MEDIUM · BUSLOGAN · DILIS (ANCHOVIES) **Y** ·
FLYING FISH (BANGSI), MEDIUM · FLYING FISH (BARUNGOY), MEDIUM · MACKEREL, ANDUHAU, MEDIUM ·
MACKEREL, HASA-HASA, MEDIUM · MACKEREL, MANGKO, MEDIUM **Y** · MACKEREL, TANIGUE ·
MILKFISH, BANGUS, MEDIUM **Y** · NEMIMTERID, BISUGO, MEDIUM *[sic — "nemipterid"]* ·
ROUND SCAD, GALUNGGONG, MEDIUM **Y** · SARDINE, TAMBAN, MEDIUM **Y** ·
SHORT MACKEREL (HASA HASA/KABAYAS/KABALYAS), MEDIUM · SINAGID (DANGIT), MEDIUM · TAMARONG ·
TULOY, MEDIUM.
Reef/demersal: CAESIO, DALAGANG-BUKID, MEDIUM · GROUPER, LAPU-LAPU, MEDIUM ·
PARROT FISH (MULMOL), MEDIUM · PIRIT, MEDIUM · SLIPMOUTH, SAPSAP, MEDIUM ·
SNAPPER, MAYA-MAYA, MEDIUM · TALAKITOK (MAMSA), MEDIUM.
Shrimp: ACETES, MEDIUM · PASAYAN, MEDIUM · PUTI, MEDIUM **Y** · SUAJE (DARK GREEN), MEDIUM ·
SUAJE · SUAJE, MEDIUM **Y** · SUGPO, MEDIUM **Y** · WHITE, MEDIUM.
Crustaceans/molluscs/other: CRABS, ALIMANGO, MEDIUM **Y** · CRABS, ALIMASAG, MEDIUM **Y** ·
SHELLS, CLAMS · SHELLS, TAHONG · SQUID, LOKOS, MEDIUM · SQUID, MEDIUM **Y** · SEA SNAILS ·
SEAWEEDS, GULAMAN DAGAT · SEAWEEDS, LATO.

### 3.1 The 54 PSA series that actually have Surigao del Sur monthly data

Rice well-milled, regular-milled, special · Carrot · Potato · Sweet potato (camote) yellow ·
Cassava · Gabi tubers Cebu · Raw peanut shelled red native · String beans · Baguio beans ·
Garlic native · Onion red creole · Ginger loose · Cucumber · Eggplant long purple · Tomato ·
Bitter gourd (ampalaya) · Patola · Squash · Okra · Cabbage · Pechay native · Avocado ·
Banana lakatan · Banana latundan · Mango kalabaw ripe · Papaya native · Pineapple · Calamansi ·
Matured coconut · Young coconut · Beef meat with bones · Beef pure meat · Pork kasim ·
Pork liempo · Pork meat with bones · Pork liver · Chicken fully dressed broiler · Chicken liver ·
Chicken egg medium · Barilis · Oceanic bonito · Dilis · Mackerel mangko · Bangus · Galunggong ·
Tamban · Shrimp puti · Shrimp suaje medium · Shrimp sugpo · Alimango · Alimasag · Squid medium.

Verification sample (Surigao del Sur, 2025, Jan→Dec, ₱/kg), returned by the OpenStat API:

```
RICE, WELL-MILLED     53.69 53.62 51.67 47.83 46.84 45.36 44.26 45.03 44.98 45.07 45.43 47.91
RICE, REGULAR-MILLED  49.74 49.58 46.79 41.23 40.87 40.19 39.80 38.74 39.30 39.52 39.06 39.84
RICE, SPECIAL         58.70 58.71 56.25 54.49 55.54 56.11 52.74 55.69 55.98 54.21 55.07 57.53
```

### 3.2 How to pull it (no key required)

```
GET  https://openstat.psa.gov.ph/PXWeb/api/v1/en/DB/2M/2018NEW/0042M4ARN01.px      → metadata
POST https://openstat.psa.gov.ph/PXWeb/api/v1/en/DB/2M/2018NEW/0042M4ARN01.px      → data
{ "query": [
    { "code": "Geolocation", "selection": { "filter": "item", "values": ["166800000"] } },
    { "code": "Commodity",   "selection": { "filter": "item", "values": ["0","1","2"] } },
    { "code": "Year",        "selection": { "filter": "item", "values": ["7"] } },
    { "code": "Period",      "selection": { "filter": "item", "values": ["0","1","2","3","4","5","6","7","8","9","10","11"] } } ],
  "response": { "format": "csv" } }
```

`166800000` = Surigao del Sur. Missing values come back as `..`. Send a browser `User-Agent`;
`www.psa.gov.ph` itself sits behind a Cloudflare interstitial but `openstat.psa.gov.ph/PXWeb/api`
responds normally.

---

## 4. Rice classifications used in Philippine price monitoring

Two different official schemes, and they do not line up one-to-one.

**DA Bantay Presyo** — split first by origin, then by milling grade, with a physical specification:

| Class | Specification | Origin split |
| --- | --- | --- |
| Special (as "Other Special Rice") | White Rice | Imported / Local |
| Premium | 5% broken | Imported / Local |
| Well Milled | 1-19% bran streak | Imported / Local |
| Regular Milled | 20-40% bran streak | Imported / Local |
| Basmati | — | Imported / Local |
| Glutinous | — | Imported / Local |
| Japonica/Jasponica | — | Imported / Local |

Plus the government programme line `P20 Benteng Bigas Meron Na` at ₱20.00/kg under
`KADIWA RICE-FOR-ALL`. The weekly report footnotes that basmati, japonica and glutinous monitoring
began 17 November 2025, and mungbean on 11 December 2025 — so those series are short.

**PSA RPS** — three grades only, no origin split, no broken/bran-streak specification:
`RICE, SPECIAL, 1 KG` · `RICE, WELL-MILLED, 1 KG` · `RICE, REGULAR-MILLED, 1 KG`.

If the platform wants one rice taxonomy that both sources can feed, PSA's three grades are the
common denominator; DA's imported/local split has no PSA equivalent.

---

## 5. Units of measure — what is official, per group

| Group | Official unit | Source |
| --- | --- | --- |
| Rice, corn, legumes | ₱/kg | DA weekly (`kg` column); PSA (`, 1 KG`) |
| Fish, shrimp, crab, squid, shellfish, seaweed | ₱/kg | DA note (c); PSA (`, 1 KG`) |
| Beef, pork, carabeef, lamb, chicken (all cuts and offal) | ₱/kg | DA note (c); PSA (`, 1 KG`) |
| Eggs (chicken white/brown, native, duck, quail) | ₱/**piece** | DA note (c) "Eggs: Peso per Piece"; PSA `, 1 PC` |
| Vegetables (lowland, highland, leafy, fruit, rootcrops) | ₱/kg | DA weekly; PSA (`, 1 KG`) |
| Fruits | ₱/kg | DA weekly; PSA (`, 1 KG`) |
| Coconut (matured, young) | ₱/**piece** | PSA `MATURED COCONUT, MEDIUM, 1 PC`, `YOUNG COCONUT, MEDIUM, 1 PC` |
| Spices/condiments (garlic, onion, ginger, chilli) | ₱/kg | DA weekly; PSA (`, 1 KG`) |
| Salt, sugar | ₱/kg | DA note (c) |
| Cooking oil | ₱/**litre** and ₱/**millilitre**, tied to bottle size (350 ml, 500 ml, 1 L) | DA note (c) and weekly rows |
| DTI SRP packaged goods | ₱ per pack size in **g / kg / mL / L** or per-pack piece count | DTI SRP bulletin |

### The bundle question — answer is narrower than expected

**No national monitoring list prices anything per bundle, per tali, or per tray.** What DA actually
does is keep the unit at **kg** and put the bundle in the *specification* column:

- Eggplant — specification `3-4 Small Bundles`, unit **kg**
- Native Pechay — specification `3-4 Small Bundles`, unit **kg**
- Pole Sitao — specification `3-4 Small Bundles`, unit **kg**

The same pattern applies to piece counts (`Ampalaya 4-5 pcs/kg`, `Tomato 15-18 pcs/kg`,
`Carrots 8-10 pcs/kg`, `Banana Lakatan 8-10 pcs/kg`) and to heads/bunches (`Cabbage 510 gm - 1
kg/head`, `Broccoli Medium (8-10 cm diameter/bunch hd)`). These are grade/size descriptors that
make the kilogram price comparable — not alternative units.

Only three things are genuinely priced **not** per kilogram in the official lists: **eggs (per
piece)**, **coconut (per piece)**, and **cooking oil (per litre/millilitre)**. `tray` and
`tali/bundle` as pricing units are **unverified** — see section 8.

---

## 6. English ↔ local names, verified from official commodity descriptions

Only pairs where a single official source states both names are listed. `[DA]` = DA Bantay Presyo,
`[PSA]` = PSA RPS commodity description.

### Fish and seafood
| English | Local / Filipino | Source |
| --- | --- | --- |
| Round Scad | Galunggong | PSA `ROUND SCAD, GALUNGGONG`; DA `Galunggong` |
| Sardine | Tamban | PSA `SARDINE, TAMBAN`; DA `Sardines (Tamban)` |
| Milkfish | Bangus | PSA `MILKFISH, BANGUS`; DA `Bangus` |
| Indian Mackerel | Alumahan | DA `Alumahan (Indian Mackerel)` |
| Frigate Tuna | Tulingan / Bonito | PSA `TULINGAN (FRIGATE TUNA)`; DA `Bonito (Frigate Tuna)` |
| Oceanic Bonito | Tulingang Puti | PSA `OCEANIC BONITO, TULINGANG PUTI` |
| Skipjack | Gulyasan | PSA `SKIPJACK (GULYASAN)` |
| Yellow-Fin Tuna | Tambakol | PSA `TUNA, YELLOW-FIN (TAMBAKOL)`; DA `Tambakol (Yellow-Fin Tuna)` |
| Big-Eyed Scad | Matambaka | PSA `BIG-EYED SCAD, MATAMBAKA` |
| Anchovies | Dilis | PSA `DILIS (ANCHOVIES)` |
| Flying Fish | Bangsi; Barungoy | PSA `FLYING FISH (BANGSI)`, `FLYING FISH (BARUNGOY)` |
| Mackerel | Anduhau; Hasa-hasa; Mangko; Tanigue | PSA `MACKEREL, …`; DA `Tanigue` |
| Short Mackerel | Hasa hasa / Kabayas / Kabalyas | PSA `SHORT MACKEREL (HASA HASA/KABAYAS/KABALYAS)` |
| Nemipterid (threadfin bream) | Bisugo | PSA `NEMIMTERID, BISUGO` *[PSA typo]* |
| Caesio (fusilier) | Dalagang-bukid | PSA `CAESIO, DALAGANG-BUKID` |
| Grouper | Lapu-lapu | PSA `GROUPER, LAPU-LAPU` |
| Parrot Fish | Mulmol | PSA `PARROT FISH (MULMOL)` |
| Slipmouth | Sapsap | PSA `SLIPMOUTH, SAPSAP` |
| Snapper | Maya-maya | PSA `SNAPPER, MAYA-MAYA` |
| Trevally/jack | Talakitok / Mamsa | PSA `TALAKITOK (MAMSA)` |
| Catfish | Hito | PSA `CATFISH, HITO` |
| — | Dangit (Sinagid) | PSA `SINAGID (DANGIT)` — no English given |
| Squid | Pusit Bisaya; Lokos | DA `Squid (Pusit Bisaya)`; PSA `SQUID, LOKOS` |
| Mud crab | Alimango | PSA `CRABS, ALIMANGO` |
| Blue swimming crab | Alimasag | PSA `CRABS, ALIMASAG` |
| Mussel | Tahong | PSA `SHELLS, TAHONG` |
| Tilapia | Tilapia | PSA + DA (same word) |

Shrimps appear under local names only: `PASAYAN`, `SUAJE`, `SUGPO`, `PUTI`, plus `ACETES`
(a genus name, no local name given by PSA).

### Vegetables, rootcrops, legumes
| English | Local / Filipino | Source |
| --- | --- | --- |
| Bitter Gourd | Ampalaya | PSA `BITTER GOURD (AMPALAYA)`; DA `Ampalaya` |
| Cucumber | Pipino | PSA `CUCUMBER (PIPINO)` |
| Common Gourd (bottle gourd) | Upo | PSA `COMMON GOURD (UPO)` |
| Turnip | Singkamas | PSA `TURNIP (SINGKAMAS)` |
| Radish | Labanos | PSA `RADDISH (LABANOS)` *[PSA spelling]* |
| Sweet Potato | Camote | PSA `SWEET POTATO (CAMOTE)` |
| Cassava | Kamoteng Kahoy | PSA `CASSAVA (KAMOTENG KAHOY)` |
| Banana Blossom | Puso ng Saging | PSA `BANANA BLOSSOM (PUSO NG SAGING)` |
| Baguio Beans | Habichuelas | DA `Habichuelas/Baguio Beans, Local` |
| String beans (pole) | Pole Sitao | PSA `STRING BEANS`; DA `Pole Sitao` — separate sources, same crop |
| Green mung bean | Monggo | PSA `MONGGO, GREEN`; DA `Mungbean` |
| — | Kangkong, Malunggay, Alugbati, Patola, Gabi, Ube, Karlang, Palawan, Camote Tops, Pechay | PSA — local name only, no English given |

### Fruits
| English | Local / Filipino | Source |
| --- | --- | --- |
| Guava | Bayabas | PSA `GUAVA, BAYABAS` |
| Jackfruit | Langka | PSA `JACKFRUIT, LANGKA` |
| Pineapple | Pinya | PSA `PINEAPPLE, PINYA` |
| Orange | Dalandan; Sintones | PSA `ORANGE, DALANDAN`, `ORANGE, SINTONES` |
| Mandarin | Dalanghita | PSA `MANDARIN, DALANGHITA` |
| Cantaloupe | Melon | PSA `CANTALOUPE, MELON` |
| Watermelon | Pakwan | PSA `WATERMELON, PAKWAN` |
| Mango (carabao/kalabaw variety) | Kalabaw / Carabao | PSA `MANGO, KALABAW`; DA `Mango (Carabao)` |
| — | Calamansi, Guyabano, Lanzones, Rambutan, Saba, Lakatan, Latundan, Cardava, Piko | PSA — local name only |

### Meat
| English | Local / Filipino | Source |
| --- | --- | --- |
| Pork Belly | Liempo | PSA `FRESH PORK, LIEMPO`; DA `Pork Belly (Liempo)` |
| Pork Picnic Shoulder | Kasim | PSA `FRESH PORK, KASIM`; DA `Pork Picnic Shoulder (Kasim)` |
| Pork Hind Leg | Pigue | DA `Pork Hind Leg (Pigue)` |
| Pork fore leg | Pata, fore (front) | PSA `FRESH PORK, PATA, FORE (FRONT)` |
| Beef Rump | Tapadera | DA `Beef Rump, Local — Lean Meat/ Tapadera` |
| Beef Tripe | Tuwalya | PSA `EDIBLE OFFAL, TRIPE (TUWALYA), BEEF` |
| Carabao beef | Carabeef | DA `Carabeef …` |

---

## 7. DTI Suggested Retail Price (SRP) — coverage

The SRP list is **not** a fresh-commodity list. It covers processed, packaged, branded goods and is
organised into the two statutory tiers, priced per pack size.

Latest bulletin verified: **as of 01 February 2025**
(`https://www.dti.gov.ph/wp-content/uploads/2025/08/BNPCSRPBULLETIN01FEBRUARY2025.002.pdf`).
Bulletin notes: *"SRPs apply nationwide unless specified"* and *"SRPs apply to both supermarkets and
wet markets, unless specified"* — some rows are region-scoped (`Luzon`, `Visayas & Mindanao`) or
channel-scoped (`SMKT` supermarket, `WMKT` wet market).

**Basic necessities categories in the bulletin:** Canned Sardines in Tomato Sauce · Processed Milk
(Condensada, Condensed, Evaporated, Powdered) · Coffee Refill · Coffee 3-in-1 · Bread (Pinoy
Pandesal, Pinoy Tasty) · Purified Water · Mineralized Water · Distilled Water · Bottled Water ·
Salt (Iodized Rock Salt, Iodized Salt) · Candles · Detergent Soap/Laundry Soap ·
Instant Mami Noodles Chicken & Beef Flavor · Batteries.

**Prime commodities categories in the bulletin:** Luncheon Meat · Meat Loaf · Beef Loaf ·
Corned Beef · Condiments — Vinegar (gin/PET bottle and doy/refill pack), Patis (gin/PET bottle and
doy/budget pack), Soy Sauce (gin/PET bottle and doy/refill pack) · Toilet Soap.

Units appearing in the bulletin: `130g`, `150g`, `155g`, `165g`, `170g`, `175g`, `200g`, `250g`,
`300g`, `325g`, `330g`, `360g`, `370g`, `380g`, `390g`, `500g`, `1kg`, `17g`, `18g`, `20g`, `25g`,
`26g`, `30g`, `33g`, `50g`, `55g`, `82g`, `85g`, `119g`, `125g`, `135g`, `150mL`…`7L`, plus
candle/battery pack designations (`#12`, `#03`, `AA`, `D`, `10pcs./pack`).

### Statutory categories behind the SRP (RA 7581 as amended by RA 10623)

Per Joint DTI-DA-DOE AO No. 17-01, s. 2017, §1:

*Basic necessities* — (1) all kinds and variants of rice; (2) corn; (3) all kinds of bread (pastries
and cakes not included); (4) fresh, dried and canned fish and other marine products (including
frozen and in various modes of packaging); (5) fresh pork, beef and poultry meat; (6) all kinds of
fresh eggs (excluding quail eggs); (7) potable water in bottles and containers; (8) fresh and
processed milk (excluding milk labelled as food supplement); (9) fresh vegetables including root
crops; (10) fresh fruits; (11) locally manufactured instant noodles; (12) coffee and coffee creamer;
(13) all kinds of sugar (excluding sweetener); (14) all kinds of cooking oil; (15) salt;
(16) powdered, liquid, bar laundry and detergent soap; (17) firewood; (18) charcoal; (19) all kinds
of candles; (20) household LPG; (21) kerosene.

*Prime commodities* — (1) flour; (2) dried, processed and canned pork, beef and poultry meat;
(3) dairy products not falling under basic necessities; (4) onions and garlic; (5) vinegar, patis
and soy sauce; (6) toilet/bath soap; (7) fertilizer; (8) pesticides; (9) herbicides; (10) poultry,
livestock and fishery feeds; (11) veterinary products; (12) paper, school supplies; (13) nipa
shingle; (14) sawali; (15) cement, clinker, GI sheets; (16) hollow blocks; (17) plywood;
(18) plyboard; (19) construction nails; (20) batteries (excluding cellphone and automotive);
(21) electrical supplies and light bulbs; (22) steel wires.

Note the jurisdictional split this implies: **onions and garlic are prime commodities**, while rice,
corn, fish, meat, eggs, vegetables, root crops and fruits are basic necessities. DA sets SRPs for
agri-fishery goods by Administrative Circular; DTI issues the BNPC SRP bulletin for processed goods.

---

## 8. Could NOT be verified — do not seed these as fact

1. **Municipal price data for Carrascal, Cantilan, Madrid, Carmen, Lanuza.** No national source
   publishes it. PSA stops at province (Surigao del Sur); DA Bantay Presyo covers NCR markets only;
   DA Caraga's regional site (`caraga.da.gov.ph`) has no price-monitoring section. Municipal figures
   would have to come from LGU/DTI-Caraga/PSA-Caraga records obtained directly.
2. **`tali` / `bundle` / `tray` as official pricing units.** Not found as a unit in any DA or PSA
   list. DA uses bundles only inside the *specification* text with the unit staying at kg.
3. **These English↔Filipino pairs from the brief.** Real usage, but **not** paired in the official
   commodity descriptions I read, so they are not sourced here:
   - Talong = Eggplant — PSA says only `EGGPLANT, LONG, PURPLE`; DA says only `Eggplant`.
   - Kalabasa = Squash — PSA says `SQUASH`; DA says `Squash, Suprema Variety`.
   - Repolyo = Cabbage — PSA says `CABBAGE`; DA says `Cabbage (Rare Ball / Scorpio / Wonder Ball)`.
   - Sitaw = String Beans — closest official token is DA's `Pole Sitao`.
   - Alamang = Acetes/shrimp paste — PSA lists `FRESH SHRIMP, ACETES, MEDIUM` with no local name,
     and shrimp paste is not a monitored commodity in either list.
4. **PSA's own written unit/method definitions.** The PSA technical notes for the Price Situationer
   and the RPS (`psa.gov.ph/system/files/psd/Price Situationer Technical Notes 2026-0529.pdf`,
   `…/Technical Notes - WPS of Selected Agri Comm v4.pdf`) are behind a Cloudflare JS interstitial
   and returned a challenge page, not the PDF, on every attempt. The unit facts in section 5 for PSA
   therefore rest on the commodity descriptions themselves (`, 1 KG` / `, 1 PC`) from the OpenStat
   metadata, which is a primary source but not the prose methodology.
5. **Whether a DTI SRP bulletin newer than 01 February 2025 exists.** Feb 2025 is the most recent
   one I could locate on `dti.gov.ph` and the DTI S3 bucket.
6. **DA Bantay Presyo prices as a proxy for Caraga prices.** DA's own header scopes the figures to
   NCR markets. Its commodity names, specifications and units transfer; its price levels do not.
