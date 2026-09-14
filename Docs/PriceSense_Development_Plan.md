# PriceSense CARCANMADCARLAN — Development Plan

> Status: **authoritative**. This document is the contract for the build. If code and this
> document disagree, one of them is wrong — fix it in the same PR, do not let them drift.
>
> Companion sources (read-only templates, do not edit):
> - Backend: `DESIGN_PATTERN/vertical_slice/design_vertical_slice/project.Api.md`
> - Tests: `DESIGN_PATTERN/vertical_slice/design_vertical_slice/project.Tests.md`
> - Frontend: `ANGULAR/architecture/README.md`
> - Scope: `Docs/PriceSense_CARCANMADCARLAN_Project_Concept.md`

---

## 1. What we are building, in one paragraph

A commodity price intelligence platform for five municipalities (Carrascal, Cantilan, Madrid,
Carmen, Lanuza). It ingests monthly price observations from CSV, stores them permanently with
provenance, and turns them into deterministic statistics: trend, seasonality, volatility,
anomalies, cross-municipality comparison, a price-pressure classification, and short-horizon
forecasts. Every number on screen is reproducible from the stored observations by a documented
formula. No LLM generates any figure or interpretation.

**The load-bearing claim** is reproducibility: same data in, same numbers out, and every number
traceable to the rows and the formula that produced it. Design decisions that weaken that claim
get rejected, even if they look better.

---

## 2. Locked decisions

These are settled. Reopening one requires a stated reason and updating this section.

| # | Decision | Rationale |
|---|---|---|
| D1 | .NET 10 Minimal API, single project, vertical slice per `project.Api.md` | Matches the house template; one API + one DB is sufficient |
| D2 | PostgreSQL 17 via Docker Compose | No local `psql` on the dev machine; compose makes it reproducible |
| D3 | **No** OpenTelemetry, caching, rate limiting, idempotency | Explicitly out of scope; none of their triggers has fired |
| D4 | Keep `ICommand`/`IQuery`, `IEndpoint` scan, `Result`, `IExceptionHandler`, `TimeProvider`, architecture tests | These are the parts of the template that carry weight |
| D5 | Analytics live in `Domain/Analytics/` as **pure static functions** over `IReadOnlyList<PricePoint>` | Makes every statistic unit-testable with no DB, no HTTP, no mocks. This is the project's defensibility |
| D6 | Observation granularity is **one month**, stored as `DateOnly` pinned to the 1st | The concept's dataset is monthly; a `date` column with a first-of-month invariant is simpler and faster than a timestamp |
| D7 | `UNIQUE (commodity_id, municipality_id, period)` | Duplicate prevention and incremental import fall out of the schema instead of application code |
| D8 | JWT auth; reads public, writes require an authenticated admin | An unauthenticated import endpoint is a write path into the dataset. Non-negotiable |
| D9 | Seed data is deterministic synthetic, imported through the real ingestion path, tagged `Synthetic — Demo` in provenance | Real LGU records are not obtainable in the timeframe. Honest labelling keeps the provenance feature meaningful |
| D10 | Angular 22 standalone + signals, feature-per-folder per the frontend template | Matches the house template |
| D11 | Tailwind CSS v4 with the **default palette disabled**; only project tokens exist | Enforces the restricted colour rule at the token level — a stray colour becomes a build-visible mistake, not a review discussion |
| D12 | Apache ECharts with a hand-written theme, wrapped in one shared Angular directive | Handles large series; the custom theme is what stops it looking like a stock dashboard |
| D13 | Every analytic has a **minimum-observation gate** and an explicit `InsufficientData` result | The concept requires it, and a seasonal index computed from one year is a lie |
| D14 | No emoji anywhere in the UI. Iconography is a small inline SVG set | Stated design requirement |
| D15 | Municipal reference figures are read from **named PSA tables**, never from an aggregator, and pinned by test | An aggregator can silently carry a superseded vintage. This happened: land areas from PSA 2015 Census Report No. 3 were substantially restated by PSA (Carmen 160.01 → 291.44 km²) and were only caught because PSA publishes density beside area, giving an arithmetic cross-check |
| D16 | Poverty incidence is stored and displayed **with PSA's 90% confidence interval**, and the five are never ranked on it | They are small-area estimates modelled from the FIES, not measurements. The intervals overlap, so a ranking would assert precision the data does not have |
| D17 | Any extraction of municipal figures must be **scoped by province or PSGC** | Caraga has two municipalities named Carmen and PSA's national poverty file lists seven; a name match returns the wrong town |
| D18 | The cross-municipality matrix measures deviation on **price levels**, never on an index | Indexing each commodity to its own base cancels the constant per-municipality multiplier, so an index matrix reads as near-identical for all five and answers nothing. Verified: Cantilan 97.78 against Lanuza 97.74 |
| D19 | A **tie is not a win** and a sole reporter is never "cheapest" | Counting either would rank a town on the strength of missing data rather than low prices |
| D20 | Reporting completeness is published as its own view | Every cross-municipality figure assumes the towns reported the same basket. That assumption is usually unstated and occasionally wrong, so it is made checkable |
| D21 | PDF ingestion is split into a **mechanical reader** and a **pure parser** | The reader interprets nothing, so no code in it can alter a price; the parser is a pure function and carries the tests. A single class doing both would put the fragile part and the meaningful part beyond separate testing |
| D22 | A bulletin's monitoring date is read from **inside the document**, never from its file name | DA's file names are inconsistent — one September bulletin is named `September-72026` — so a name-derived date would silently misfile a day's prices |
| D23 | DA Tandag prices are a **second benchmark**, never municipal data | Tandag City is not one of the five municipalities. Its figures need their own table and attribution, exactly as the provincial series does, and must never fill a municipal gap |
| D24 | DA label mapping is **curated, never fuzzy-matched** | DA's labels leak group names into commodity names (`LEGUMES Mungbean`, `FISH Tilapia Medium`) and repeat units (`Porkchop kg`). A careless match would price a Tandag tomato as rice with nothing downstream to catch it |

### Out of scope (deferred, per concept §12.2)

Web scraping, ML forecasting, barangay granularity, real-time alerts, mobile apps, any
municipality outside the five, and the "official API integration" of §9 — no municipality-level
price API exists for Caraga, so a stub would be dishonest.

---

## 3. Analytics specification

This is the part to get exactly right. Every formula, constant, and gate is fixed here so the
implementation and the unit tests agree, and so the numbers can be defended in a review.

All functions take an ascending, gap-tolerant series of `PricePoint(DateOnly Period, decimal Price)`
for one (commodity, municipality) pair, and return a record carrying both the result and the
inputs used.

### 3.1 Vocabulary

- **Latest observed period** — the maximum `Period` in the filtered series. Displayed as
  "as of {Month Year}". Never called "today's price".
- **MoM** — month-over-month: latest vs the immediately preceding *calendar* month. If that month
  is missing, MoM is `null`; we do not silently compare against an older point.
- **YoY** — latest vs the same calendar month one year earlier. Same missing-data rule.

### 3.2 Descriptive statistics

Mean, median, min (with its period), max (with its period), sample standard deviation
(`n-1` denominator), and percentile rank of the latest price within the series:

```
percentileRank = count(p : p <= latest) / n * 100
```

Reported as "higher than X% of recorded monthly prices in the selected period", matching
concept §6. Gate: `n >= 2`.

### 3.3 Rolling averages

Trailing simple means over the last 3, 6, and 12 observations. Each is `null` unless that many
observations exist. No padding, no partial windows.

### 3.4 Trend direction (3-month)

Ordinary-least-squares slope over the last 3 observations, expressed as percent of the window
mean per month:

```
normalisedSlope = slope / windowMean * 100
```

| Condition | Direction |
|---|---|
| `normalisedSlope > +0.5` | Upward |
| `normalisedSlope < -0.5` | Downward |
| otherwise | Flat |

Gate: `n >= 3`. The ±0.5 %/month dead-band stops rounding noise reading as a trend.

### 3.5 Volatility

Computed on the series of month-over-month percent changes, not on price levels — levels make a
₱200 commodity look more volatile than a ₱50 one at equal instability.

```
returns[i] = (price[i] - price[i-1]) / price[i-1] * 100
volatility = sampleStdDev(returns)          // in percentage points
```

| Volatility | Class |
|---|---|
| `< 2.0` | Low |
| `< 5.0` | Moderate |
| `< 10.0` | High |
| `>= 10.0` | Very High |

Gate: `n >= 6` (i.e. 5 returns). Below that, return `InsufficientData`. Bands are declared as
named constants in `VolatilityAnalyzer` and cited in the UI tooltip so the classification is
never a black box.

### 3.6 Seasonality — classical decomposition via centred moving average

Two simpler methods were tried and rejected, and the reason matters because it is the difference
between a real finding and an artefact:

- Averaging raw prices per calendar month reports "December is expensive" on *any* rising series,
  because December is late in the year. That is trend, not seasonality.
- Dividing by each year's own mean fixes the level shift *between* years but leaves the climb
  *within* the year, so it still manufactures a pattern out of a pure trend.

The method used divides each observation by a **centred 12-month moving average** around it:

```
CMA[t] = ( 0.5*p[t-6] + p[t-5] + ... + p[t] + ... + p[t+5] + 0.5*p[t+6] ) / 12
ratio[t] = p[t] / CMA[t]

rawIndex[m] = mean(ratio[t] : month(t) = m) * 100
index[m]    = rawIndex[m] * 100 / mean(rawIndex)        // rebase so indices average exactly 100
```

The 13-point half-weighted window is the standard centring correction for an even period. Two exact
properties are what earn it the place, and both are asserted as tests:

- a centred symmetric average of a straight line equals the line at its centre, so on a purely
  linear series every ratio is exactly 1 and **every index is exactly 100** — no seasonality is
  reported because none exists;
- on a series that repeats identically each year the average is exactly constant, so the ratios
  reproduce the real pattern undistorted.

An index of 118 for December means December historically runs 18 % above the trend level around it.

- Gate: **24 observations**. The window consumes six months at each end, so 24 is the point at which
  every calendar month receives at least one detrended ratio. A month needs ≥1 ratio to be published.
- Ratios are produced only where all 13 consecutive calendar months exist, so a gap yields no ratio
  rather than one computed across it.
- `SeasonalStrength = max(index) - min(index)`, in index points. Peak = argmax, trough = argmin.
- The number of distinct years and the ratio count are both returned, so two years reads as weaker
  evidence than five.

### 3.7 Anomaly detection — modified Z-score on returns

Sample sizes here are small, so a mean/stdev Z-score is dragged around by the very outlier it is
supposed to find. Use the median/MAD form (Iglewicz & Hoaglin):

```
med  = median(returns)
MAD  = median(|r - med| for r in returns)
Mi   = 0.6745 * (r - med) / MAD
```

- Threshold: `|Mi| >= 3.5`.
- **Materiality floor**: also require `|r| >= 5.0` percentage points. Without it, a commodity
  fixed at ₱50 for two years flags a ₱0.50 move as a severe anomaly.
- If `MAD == 0` (a constant series), fall back to sample stdev; if that is also 0, no anomalies.

| `|Mi|` | Severity |
|---|---|
| 3.5 – 5.0 | Moderate |
| 5.0 – 8.0 | High |
| `>= 8.0` | Severe |

Secondary confirmation, reported alongside but never used alone: Tukey IQR outlier, i.e. outside
`[Q1 - 1.5*IQR, Q3 + 1.5*IQR]`. Gate: `n >= 8`.

### 3.8 Price pressure

A weighted rubric, deliberately not a hidden score. The handler returns every component with its
raw value, its normalised value, and its weight, and the UI shows the breakdown.

| Component | Weight | Normalisation |
|---|---|---|
| MoM change | 30 | `clamp(mom / 5.0, -1, 1)` |
| 3-month momentum: `(latest / avg3 - 1) * 100` | 25 | `clamp(v / 5.0, -1, 1)` |
| YoY change | 25 | `clamp(yoy / 12.0, -1, 1)` |
| Seasonal expectation for the next month: `index[nextMonth] - 100` | 10 | `clamp(v / 10.0, -1, 1)` |
| Volatility amplifier | 10 | `clamp(volatility / 10.0, 0, 1)` |

```
score = sum(weight * normalised) / sum(weight of available components) * 100
```

Missing components are dropped from both numerator and denominator, so a short series produces a
score from what exists rather than a zero-padded one. The response names which components were
unavailable.

| Score | Classification |
|---|---|
| `< -10` | Declining |
| `-10 .. +10` | Stable |
| `+10 .. +35` | Moderate Upward Pressure |
| `> +35` | Strong Upward Pressure |

Gate: at least the MoM component, so `n >= 2`.

### 3.9 Forecasting

Four methods, horizon 1–3 months, always labelled a projection:

| Method | Definition | Gate |
|---|---|---|
| Simple moving average | mean of last 3 | `n >= 3` |
| Weighted moving average | weights 3/2/1 on the last 3 | `n >= 3` |
| Exponential smoothing | `alpha = 0.3`, seeded with the first observation | `n >= 4` |
| Linear trend | OLS on the time index, extrapolated | `n >= 6` |

**Method selection is earned, not assumed.** Rolling one-step-ahead backtest over the last
`min(6, n/3)` origins; for each method compute MAE, RMSE, and MAPE; select the lowest MAPE. Both
the selected method and the full comparison table are returned — concept §5.10 asks for forecast
error to be visible.

Interval: `point ± 1.96 * stdDev(backtest residuals)`, presented as a statistical range with an
explicit "not a guaranteed price" note. Overall gate: `n >= 6`, else `InsufficientData`.

### 3.10 Insight engine

Deterministic rules over the statistics above. Each insight carries `Code`, `Severity`
(`Info | Watch | Alert`), `Title`, `Detail`, and `Evidence` — the named numbers used — so any
sentence can be traced to its inputs.

| Code | Fires when |
|---|---|
| `consecutive_increase` | 3+ consecutive MoM increases |
| `consecutive_decrease` | 3+ consecutive MoM decreases |
| `new_period_high` | latest equals the max of the selected range |
| `new_period_low` | latest equals the min of the selected range |
| `above_multi_year_average` | latest exceeds the all-time mean by more than 5 % |
| `below_multi_year_average` | latest is under the all-time mean by more than 5 % |
| `percentile_position` | always, when `n >= 12` |
| `seasonal_peak_ahead` | next calendar month's seasonal index `>= 105` |
| `anomaly_detected` | the latest observation is an anomaly per §3.7 |
| `high_volatility` | class is High or Very High |
| `sustained_pressure` | pressure is Strong Upward |

### 3.11 Geographic and commodity comparison

- Geographic: for one commodity and period, per-municipality latest price, deviation from the
  five-municipality mean in percent, and rank. Municipalities with no observation in the window
  are listed as unavailable, never treated as zero.
- Commodity: for one municipality and window, percent change from first to last observation per
  commodity, plus volatility class. Sortable by either.

---

## 4. Data model

```
municipalities   id smallint pk, code, name, slug                        -- 5 rows, seeded
commodities      id int pk, code, name, category, default_unit, is_active
price_observations
                 id bigserial pk,
                 commodity_id, municipality_id, period date,
                 price numeric(12,2), unit,
                 dataset_import_id uuid, created_at timestamptz,
                 UNIQUE (commodity_id, municipality_id, period)
                 INDEX (commodity_id, municipality_id, period)
                 INDEX (period)
dataset_imports  id uuid pk, file_name, source_provider, dataset_version,
                 coverage_start, coverage_end,
                 total_rows, accepted_rows, rejected_rows, duplicate_rows,
                 status, checksum_sha256, imported_at, imported_by
import_row_errors
                 id bigserial pk, dataset_import_id, row_number, column_name,
                 raw_value, message
users            id uuid pk, email unique, password_hash, role, created_at
```

Scale: the composite index makes the primary analytics query a range scan over a few dozen to a
few hundred rows. 100 000+ observations is unremarkable for Postgres at this shape; no
materialised views, no read replica, no partitioning until measured otherwise.

`ImportMode`: `SkipDuplicates` (default, incremental import) or `Overwrite` (reprocessing
corrected source data, per concept §9). Both record counts on the import row.

---

## 5. API surface

`GET` is public; every other verb requires an authenticated administrator.

| Method | Route | Slice |
|---|---|---|
| POST | `/api/auth/login` | `Auth/Login` |
| GET | `/api/municipalities` | `Municipalities/GetAll` |
| GET | `/api/commodities` | `Commodities/GetAll` |
| POST | `/api/commodities` | `Commodities/Create` |
| PUT | `/api/commodities/{id}` | `Commodities/Update` |
| GET | `/api/observations` | `Observations/Search` (paged, filtered) |
| POST | `/api/imports/csv` | `Imports/ImportCsv` |
| GET | `/api/imports/template` | `Imports/GetTemplate` — pre-filled collection sheet |
| GET | `/api/imports` | `Imports/GetAll` |
| GET | `/api/imports/{id}` | `Imports/GetById` |
| GET | `/api/analytics/summary` | `Analytics/GetSummary` — the §6 intelligence card |
| GET | `/api/analytics/geographic-comparison` | `Analytics/GetGeographicComparison` |
| GET | `/api/analytics/commodity-comparison` | `Analytics/GetCommodityComparison` |
| GET | `/api/analytics/anomalies` | `Analytics/GetAnomalies` — windowed, severity-filtered |
| GET | `/api/analytics/price-matrix` | `Analytics/GetPriceMatrix` — every commodity against the five-town average |
| GET | `/api/dashboard/overview` | `Dashboard/GetOverview` |
| GET | `/api/dataset/status` | `Dataset/GetStatus` — collected or demonstration records, computed |
| GET | `/api/dataset/coverage-matrix` | `Dataset/GetCoverageMatrix` — reporting completeness per municipality and group |
| GET | `/api/benchmarks/series` | `Benchmarks/GetSeries` |
| POST | `/api/benchmarks/psa/sync` | `Benchmarks/SyncPsa` — admin only |

### The provincial benchmark

PSA OpenSTAT is the only external source read. It is a **comparison, never a substitute**: PSA's
geographic floor is the province, so it cannot supply municipal observations, and a provincial figure
is never written into a municipal gap.

Provincial figures live in **their own table**, `benchmark_observations`, rather than behind a
discriminator on `price_observations`. The two are different measurements — one municipality versus
the whole province — and a single forgotten `WHERE` clause would silently mix them, making every
trend, volatility and anomaly figure downstream wrong with nothing to catch it. Separate tables make
that mistake impossible rather than merely discouraged.

Series are matched by PSA's **exact published label**, resolved against live table metadata on every
run. PSA also exposes a numeric index, but an index is positional: if PSA inserted a commodity, a
remembered index would quietly point at a different series. A label that stops matching is reported
as unmapped, which is a visible failure.

### Two deliberate reductions from the first draft of this table

**No separate `/analytics/series`, `/seasonality`, or `/forecast`.** `GetSummary` returns the series
points, trend, volatility, seasonality, anomalies, pressure, forecast, benchmark and insights for one
commodity-and-municipality in a single response, each carrying its own availability flag. Three more
endpoints would have re-run the same query and forced the intelligence page into several round trips
to render one card.

`/analytics/anomalies` **is** separate, and for a reason the others are not: it answers a
cross-cutting question — what moved abnormally anywhere — with its own window, severity floor and
municipality scope. The anomalies page originally filtered the dashboard payload in the browser,
which shipped every series' anomalies over the wire to discard most of them. Detection still runs
over each series' full history, since that is what establishes normal; only the matching results are
returned.

**No observation create/update/delete.** Writes enter through CSV import, which is the path that
records provenance. A manual row-level editor would be a second write path with weaker auditability
for a capability the concept classifies as "supportive administration only". `PriceObservation`
already exposes `Revise`, so adding it later is a slice, not a redesign.

---

## 6. Design system

The rule is restraint. Four colours carry the entire interface, and two of them appear only on
numbers.

### 6.1 Palette

| Token | Hex | Used for |
|---|---|---|
| `--ps-ink-*` (9 steps, 50→900) | `#F7F8FA` → `#101828` | Backgrounds, surfaces, borders, all text. ~90 % of pixels |
| `--ps-primary` | `#155E75` | Active nav, primary buttons, focus rings, the first data series |
| `--ps-accent` | `#B45309` | The second data series and comparison highlights **only** |
| `--ps-rise` | `#B42318` | Numeric deltas that increased |
| `--ps-fall` | `#067647` | Numeric deltas that decreased |

`--ps-rise` and `--ps-fall` are forbidden on chrome — no red buttons, no green banners. They
exist so a number's direction is readable at a glance, nothing else. Severity states reuse ink
plus a single semantic colour; they do not introduce new hues.

Tailwind's default palette is switched off, so `bg-blue-500` does not resolve. The palette is
enforced by the build, not by discipline.

### 6.2 Typography

Inter, with `font-variant-numeric: tabular-nums` on every figure — in a table of prices,
proportional digits make columns wobble and it looks amateur immediately.

| Role | Size / weight |
|---|---|
| Page title | 20px / 600 |
| Section title | 15px / 600 |
| Body | 14px / 400 |
| Metric value | 28px / 600, tabular |
| Label, caption | 12px / 500, `--ps-ink-500`, letter-spacing 0.01em |

### 6.3 Layout and components

- 4px spacing scale. Fixed 240px left sidebar, sticky filter bar, 12-column content grid.
- Surfaces: white, 1px `--ps-ink-200` border, 8px radius, **no drop shadows** except on overlays.
  Borders separate; shadows are decoration.
- Density is deliberate: this is an analytics tool, so tables are compact (36px rows) and metrics
  sit close together. It should feel like an instrument, not a marketing page.
- Every panel implements four states: loading (skeleton, never a spinner over stale numbers),
  empty, error (`role="alert"`), and `InsufficientData` — the last explains what is missing and
  how many observations are needed.
- Charts: no chart junk. One horizontal gridline set at 1px `--ps-ink-100`, no vertical grid, no
  axis lines, no 3D, no gradient fills, no legend when one series is plotted.
- Accessibility: visible focus ring, semantic `<table>`, `<button type="button">` for actions,
  4.5:1 text contrast, and direction never conveyed by colour alone — always colour plus a sign
  or an arrow glyph.

---

## 7. Build sequence

Each phase has a gate. Do not start the next phase until the current gate passes.

| # | Phase | Gate |
|---|---|---|
| 1 | Solution, projects, compose | `dotnet build` succeeds; Postgres container healthy |
| 2 | Abstractions, `Domain/Common` | builds |
| 3 | Entities, enums, error catalogs | builds |
| 4 | `Domain/Analytics` | builds |
| 5 | Analytics unit tests | **all green**, every gate in §3 covered |
| 6 | Infrastructure, EF config, migration, auth | migration applies to the container |
| 7 | Ingestion slices | CSV import works; duplicates counted not inserted |
| 8 | Reference data + observation slices | endpoints return data |
| 9 | Analytics + dashboard slices | endpoints return computed statistics |
| 10 | Seed + backend verification | `dotnet test` green; seeded DB queryable over HTTP |
| 11 | Angular scaffold + design system | `ng build` succeeds; shell renders |
| 12 | Frontend features | every page renders against the live API |
| 13 | Full verification | build + test + `ng build` + smoke calls, all recorded |

### Phase 5 is the real gate

If the statistics are wrong, everything downstream is confidently wrong. Phase 5 must cover, at
minimum: known-value cases computed by hand, every `InsufficientData` boundary, the constant-series
`MAD == 0` path, the materiality floor, seasonality on a rising series (proving the ratio method
removes trend), and backtest method selection.

---

## 8. Conventions

**Backend** — folder per use case; fixed file names (`Command.cs`, `Query.cs`, `Validator.cs`,
`Handler.cs`, `Response.cs`, `Endpoint.cs`); handlers/validators/endpoints `internal sealed`;
only requests and responses public; slices never reference each other; `AppDbContext` used
directly; `Result` for expected failures and `IExceptionHandler` for the rest; cancellation
tokens threaded everywhere; UTC stored; `TimeProvider` injected. Collapse a trivial slice into one
`Slice.cs` rather than writing four eight-line files.

**Frontend** — `core/`, `shared/`, `features/` with alias imports across those boundaries and
relative imports within a feature; `shared/` is a leaf; features never import each other; lazy
routes; `inject()`, `input()`, `output()`, signals, `computed()`, `OnPush`; `httpResource` for
reads and `HttpClient` for mutations; relative URLs only, with the base URL living in one
interceptor; `@if`/`@for` with `track`; no `localStorage` in components.

**Both** — no dead abstractions. No interface until a second implementation or a test fake
exists. No folder that cannot be given a one-line owner and exclusion.

---

## 9. Known risks

| Risk | Mitigation |
|---|---|
| No real municipality data | Synthetic seed through the real ingestion path, labelled as such; real CSV is a drop-in |
| Analytics look right but are wrong | Phase-5 hand-computed unit tests; formulas fixed in §3 before coding |
| Seasonality/forecast shown on too little data | Hard gates in the domain layer, not the UI, so no caller can bypass them |
| Design drifts into generic dashboard | Palette enforced by the build; chart theme hand-written; no emoji; density and border-only surfaces held as rules |
| Scope creep into ML or scraping | §2 out-of-scope list is closed |
