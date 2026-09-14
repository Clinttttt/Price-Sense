# PriceSense CARCANMADCARLAN

Historical commodity price intelligence and forecasting for **Carrascal, Cantilan, Madrid, Carmen
and Lanuza**.

The platform turns monthly price observations into trend, seasonality, volatility, anomaly,
price-pressure and short-horizon forecast figures. Every number on screen is reproducible from the
stored observations by a documented formula — no model generates any figure or interpretation.

- Scope and functional requirements: `Docs/PriceSense_CARCANMADCARLAN_Project_Concept.md`
- Architecture, formulas and conventions: `Docs/PriceSense_Development_Plan.md`

---

## Running it

Requires .NET 10 SDK, Node 22+, and Docker.

### 1. Database

```powershell
cd Backend
docker compose up -d
```

Postgres 17 listens on host port **5434**. Wait for `docker compose ps` to report *healthy*.

### 2. API

```powershell
cd Backend\src\PriceSense.Api
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --urls http://localhost:5119
```

On first run in Development the API applies migrations and seeds the database. `GET /health`
returns `Healthy` once it is up; OpenAPI is at `/openapi/v1.json`.

### 3. Web

```powershell
cd Frontend\pricesense-web
npm install
npm start
```

Then open <http://localhost:4300>.

> Port 4300, not the Angular default 4200, because another project on the original development
> machine already held 4200. Change it in `angular.json` under `serve.options.port`, and add the new
> origin to `Cors:AllowedOrigins` in `appsettings.Development.json` — the API does not allow a
> wildcard origin.

### Signing in

Reading analytics needs no account. Importing data or editing the commodity list does.

| Email | Password |
| --- | --- |
| `admin@pricesense.local` | `PriceSense#2026` |

Development credentials only, defined in `appsettings.Development.json`. `appsettings.json` leaves
the connection string, signing key and admin password **empty on purpose**, so a deployment that
forgets to supply them fails at startup instead of running on a known default.

---

## What is monitored

**58 commodities across 12 groups**, in 5 municipalities. Every commodity appears in an official
Philippine price monitoring instrument — the PSA Retail Price Survey, DA Bantay Presyo, or the DTI
Suggested Retail Price bulletin — and carries the published description and unit, so a figure
collected here is comparable with a published one.

**52 of the 58 carry a PSA Surigao del Sur series**, which the UI labels *PSA benchmark*. The other
six are labelled honestly as having no provincial benchmark, because PSA's geographic floor is the
province and many commodity cells are empty for this province.

Units are only `kg`, `piece` and `litre` — the complete official vocabulary. Bundled greens are
officially priced per kilogram with the bundle count recorded as a specification, so there is
deliberately no bundle unit. Eggs and both coconut entries are the per-piece items; cooking oil is
the litre item.

Local names (Galunggong, Tamban, Kasim, Liempo, Camote, Ampalaya, …) appear on 30 of the 58 —
**only** where an official monitoring description states the pair. The blanks are deliberate: a wrong
Filipino name is worse than none in a market where staff read it off the screen, and the cluster's
own languages are Surigaonon and Cebuano rather than Tagalog.

The fish list is grounded in this coast specifically rather than a national list: catch monitoring
conducted in Cantilan found squid dominant alongside mackerel and scads, and Lanuza Bay work
documents a deliberate shift toward rabbitfish. Coconut is prominent because Caraga has roughly
272,000 hectares under coconut, about 46 % of the region's agricultural land.

Research and sources: `Docs/Research/PriceSense_Implementation_Brief.md`.

---

## Importing data

`Data & provenance → Import CSV` starts with a **collection sheet**: pick a municipality and month
and download a CSV with the commodity, municipality, period and unit already filled in and only the
price column blank. The format cannot drift because the platform generated it, and no commodity code
can be mistyped. Fill the prices, upload the same file back.

```
GET /api/imports/template?municipalityId=2&period=2026-09-01   # pre-filled collection sheet
GET /api/imports/template                                       # all five municipalities
GET /api/imports/template?variant=blank                         # header + worked examples
```

A blank price is skipped, not recorded as zero. Re-uploading an overlapping file is harmless: an
existing month is counted as a duplicate and left alone unless overwrite mode is chosen.

---

## The provincial benchmark

**PSA OpenSTAT is the one external source the platform reads**, and it supplies real published data:
5,290 monthly retail prices for **Surigao del Sur**, January 2018 to August 2026, across 52 series.

`Data & provenance → Sync from PSA` retrieves it. The run is recorded as a `DatasetImport` exactly
like a CSV upload, so provenance is uniform.

It is a **benchmark, never a substitute**. PSA's geographic floor is the province, so it can never
supply the municipal observations this platform exists to analyse — what it supplies is a published
figure to read them against. The difference between *"Cantilan well-milled rice is ₱53.86"* and
*"₱53.86, against ₱56.47 published for the province"* is the whole point. A benchmark is never used to
fill a municipal gap, because a substituted figure would break the rule that every number is
reproducible from the observations actually recorded.

Three implementation details that matter:

- **Provincial figures live in their own table**, not behind a flag on `price_observations`. One
  forgotten `WHERE` clause would otherwise mix provincial prices into a municipal series and every
  trend, volatility and anomaly figure downstream would be wrong with nothing to catch it.
- **Series are matched by PSA's exact published label**, not by the numeric index PSA also exposes. An
  index is positional; if PSA inserted a commodity it would silently point at a different series. A
  label that stops matching is reported as unmapped instead.
- **A resync revises rather than duplicates**, because PSA restates earlier months as survey returns
  arrive. Re-running the sync with no upstream change adds nothing.

56 of the 58 commodities are mapped; **52 have published Surigao del Sur figures**. The four that do
not — white and yellow corn grits, tilapia and danggit — are reported as absent rather than
approximated, which independently confirmed the monitoring tiers derived during research. Sugar and
cooking oil have no PSA fresh-commodity series at all, so they are not mapped.

```
POST /api/benchmarks/psa/sync     # admin only; ~1 minute, paced under PSA's rate limit
```

---

## About the seeded dataset

The database ships with a **synthetic** price history: 58 commodities across 5 municipalities,
January 2021 to August 2026 (19,720 observations).

**The commodity list, units, municipal statistics and the provincial benchmark are real and sourced.
The municipal prices are not.** Real municipal price records for CARCANMADCARLAN were not available
while this was built, and no API anywhere publishes municipality-level retail prices for these five
towns — PSA stops at the province, DA's national monitoring is NCR-only, and DA Caraga's only
Surigao del Sur market is Tandag. Rather than present generated figures as authentic:

- the history is written through a real `DatasetImport` whose provider reads `Synthetic — Demo`, so
  the Data & provenance page states plainly what it is;
- generation is seeded from a fixed constant, so every machine produces an identical database and the
  analytics stay reproducible; and
- only the rice and coconut base levels are anchored to an observed PSA Surigao del Sur figure, noted
  per commodity in the catalogue.

Replacing it with authorized local records is a CSV upload through the same ingestion path — not a
code change. Set `Seed:Enabled` to `false` to start with an empty history.

---

## Verifying

```powershell
cd Backend
dotnet build
dotnet test                     # 315 tests

cd ..\Frontend\pricesense-web
npm run build
npx ng test --watch=false       # 150 tests
```

The analytics tests carry hand-computed expected values rather than recorded output, so they check
the formulas rather than the code's self-consistency. The architecture tests enforce the boundaries
that the folder layout only suggests: no slice referencing another slice, handlers and endpoints
non-public, `Domain` free of EF Core and ASP.NET Core, and every command and query reachable by
exactly one handler. The reference-data tests guard the hand-maintained string tables — unique codes,
only the three official units, no duplicate PSA label, and PSA's unit suffix agreeing with the
catalogue unit, since a `1 PC` series against a `kg` commodity would make every deviation figure
meaningless.

The municipal reference figures have their own tests, and they earned them. The land areas originally
carried here came from PSA's 2015 Census Report No. 3, which PSA has since restated substantially —
Carmen from 160.01 km² to 291.44 — and the household counts matched neither release. The stale vintage
was caught because PSA publishes population density beside land area: dividing the 2024 population by
the old areas did not reproduce the density PSA prints, and dividing by the current ones reproduces it
for all five. That check is now a test, so the figures cannot drift back.

---

## Municipal reference data

Population, households, barangay counts and land area come from PSA OpenSTAT tables `0131A6DTHP2`
(2024 Census, Region XIII) and `0221A6DLPD0` (land area and density) — queried directly, not taken
from a compilation. Poverty incidence is the 2023 City- and Municipal-Level Poverty Estimates.

Poverty is shown with **PSA's 90% confidence interval**, because these are small-area estimates
modelled from the Family Income and Expenditure Survey rather than direct measurements. The intervals
are wide and they overlap — Carrascal 7.40–13.95%, Cantilan 10.28–14.34%, Madrid 9.62–14.58% — so the
platform deliberately offers no "poorest municipality" ranking. The point estimates look like an
ordering; the intervals say it is not one. A test asserts the overlap so the ranking cannot be added
later by someone reading only the point estimates.

Two traps are worth knowing if you re-derive any of this. Caraga contains **two municipalities named
Carmen** — ours is Carmen, Surigao del Sur, PSGC 1606806000, 2024 population 11,859, not the Carmen in
Agusan del Norte with 23,304 — and PSA's national poverty file lists seven. Every extraction must be
scoped by province or PSGC. Separately, PSA's file server returns 403 to automated requests, which is
why OpenSTAT and an archived copy of PSA's own poverty workbook are the retrieval routes rather than
the PSA website.

---

## Is the comparison fair?

Every cross-municipality figure assumes the five towns reported roughly the same basket. That
assumption is usually left unstated, so the platform publishes it. The dashboard carries a
**reporting completeness** matrix — commodities recorded against commodities monitored, per
municipality and per commodity group, for the latest month — so a reader can see whether a gap
explains a difference before attributing it to the market. A municipality missing an entry is left
out of that commodity's average rather than counted as zero, which narrows the comparison instead of
distorting it.

The comparison page carries the complementary view: **price position across every commodity**, each
municipality's distance from the five-town average, for the whole basket at once. It answers the
question the single-commodity chart cannot — is this town consistently dearer, or was that one
commodity? A town 4% above on forty commodities is a different finding from one 30% above on two.

Deviation there is measured on **price levels, deliberately not on an index**. Indexing each
commodity to its own base cancels the constant multiplier that separates the municipalities: on the
index, Cantilan reads 97.78 against Lanuza's 97.74 and the five towns plot almost on top of each
other. Levels keep the difference. The cost is that levels cannot be averaged across commodities — a
peso on rice is not a peso on shrimp — so the per-municipality summary averages the *percentage*
deviations instead, which is tested.

Two rules keep the standings honest, both of them tested: a **tie is not a win**, and a **sole
reporter is never "the cheapest"**. Counting either would rank a town on the strength of missing data
rather than low prices.

---

## A second real source: DA Bantay Presyo, Tandag

The Department of Agriculture publishes daily **Bantay Presyo** retail price bulletins for Caraga, and
one of the six markets it monitors is **Luha Public Market in Tandag City** — the only Surigao del Sur
market in the programme. 116 Tandag bulletins are online.

These are read, not scraped blind. The reader is split in two so the fragile part cannot affect the
figures:

- `BulletinPdfReader` turns a PDF into lines of text. It interprets nothing, so no code in it can
  change a price. Words are grouped into lines by the vertical position of their bounding box, because
  the PDF's own text order interleaves table columns and makes the rows unrecoverable.
- `BantayPresyoParser` turns those lines into observations and is a pure function, tested the same way
  the PSA CSV reader is. It anchors on the trailing numbers rather than on column positions, since a
  long specification wraps and shifts everything along.

A bulletin prints every commodity DA monitors and leaves the price columns blank where nothing was
traded. **Blank rows are skipped, never recorded as zero.** The monitoring date is read from inside the
document rather than from the file name, because DA's file names are inconsistent — one September file
is named `September-72026`.

22 parser tests cover the layout quirks; 5 more run the whole path against a **real published bulletin
committed as a fixture**, checking that low never exceeds high, that the average sits inside the range,
and that a known row reads back the price DA printed. A scraper without that last check rots silently.

**Worth knowing:** the Tandag bulletins price **tilapia and corn grits**, which are exactly two of the
four commodities PSA publishes no Surigao del Sur series for. A market 50 km from the cluster is also a
closer comparator than a provincial average.

### What is not done yet, and why

The bulletins are **not yet ingested**. What remains is a curated mapping from DA's label vocabulary to
this platform's catalogue, and that is deliberately not guessed. DA prints
`Well Milled 1-19% bran streak`, `Pork Ham (kasim)`, `LEGUMES Mungbean` and `FISH Tilapia Medium
(5-6 pcs/kg)` — commodity group labels leak into the commodity name, units are sometimes repeated
(`Porkchop kg`), and a careless match would put a Tandag tomato price against rice with nothing
downstream to catch it. The PSA integration is matched by exact published label for the same reason.

Ingesting it also needs a decision this project should make explicitly rather than by default: Tandag
is **not one of the five municipalities**, so its prices are a second benchmark and would need their
own table and their own attribution, exactly as the provincial figures do. They must never be able to
fill a municipal gap.

---

## Exporting

Every analytical view exports to CSV: the price series with its provincial benchmark column, both
comparison tables, the anomaly list, and the commodity catalogue. Files are generated from the data
already on screen rather than by a second request, so what you export is exactly what you were
looking at. The price history and seasonality charts also save as PNG, on a white background so they
drop into a report or a slide without the axis labels disappearing.

Provenance runs both ways. From a figure you can reach the import that produced it; from an import
detail page you can page through the observations it is **currently** responsible for. "Currently"
matters: a later import in overwrite mode reassigns a row, so that count can differ from the
accepted-rows figure, and both are shown rather than reconciled silently.

---

## Layout

```
Backend/
  src/PriceSense.Api/
    Abstractions/       ICommand, IQuery, handler contracts, IEndpoint
    Features/           one folder per use case
    Domain/             entities, Result/Error, error catalogs
      Analytics/        the statistical engine — pure static functions
    Infrastructure/     EF Core, auth, seeding
    Behaviors/          validation filter
    Middleware/         exception handler
    DependencyInjection/
    Extensions/
  tests/PriceSense.Api.Tests/

Frontend/pricesense-web/src/app/
  core/        interceptors, auth, layout shell, shared contracts
  shared/      presentational components and pure helpers (a leaf)
  features/    dashboard, intelligence, comparison, anomalies,
               catalogue, municipalities, data, auth
```

Backend follows the vertical-slice template: a folder per use case, hand-rolled messaging
abstractions instead of a mediator, endpoints discovered by assembly scan, `Result` for expected
failures and `IExceptionHandler` for the rest. Frontend follows the Angular architecture reference:
`core`/`shared`/`features` with one-way dependencies, lazy routes, signals and `OnPush` throughout.

OpenTelemetry, caching, rate limiting and idempotency are deliberately excluded — none of their
adoption triggers has fired for this project.

---

## Design system

Four colours carry the interface, and two of them appear only on numbers.

| Token | Use |
| --- | --- |
| `--ps-ink-*` (9 steps) | backgrounds, surfaces, borders, text — about 90% of the UI |
| `--ps-primary` `#155E75` | active navigation, primary actions, first data series |
| `--ps-accent` `#B45309` | second data series and comparison highlights only |
| `--ps-rise` `#B42318` / `--ps-fall` `#067647` | numeric direction only, never on chrome |

Tailwind's default palette is switched off in `styles.css`, so `bg-blue-500` does not resolve — the
restriction is enforced by the build. Figures use tabular numerals, surfaces are separated by 1px
borders rather than shadows, table rows are 36px, and direction is always shown by colour *plus* a
sign or arrow so it never depends on colour alone. Icons are a small inline SVG set; there are no
emoji.

Every data panel implements four states: loading, empty, error, and **insufficient data** — the last
naming how many observations the gated statistic needs and how many exist.

---

## Working on it

The repository carries its own working agreements:

- `.kiro/steering/pricesense.md` — always-loaded project rules
- `.kiro/skills/ps-slice` — add a backend vertical slice
- `.kiro/skills/ps-feature` — add an Angular feature
- `.kiro/skills/ps-analytics` — work on the statistical engine
- `.kiro/skills/ps-verify` — run the verification gate
