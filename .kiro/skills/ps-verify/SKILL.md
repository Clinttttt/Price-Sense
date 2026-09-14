---
name: ps-verify
description: Run the PriceSense verification gate — backend build, tests, database migration, frontend build, and API smoke checks. Use before reporting a phase complete or when asked whether the project is in a working state.
metadata:
  version: "2.0.0"
---

# PriceSense — Verification gate

Scope: $ARGUMENTS (default: everything)

Report only what you actually ran. An unverified claim is worse than an admitted gap, because it
gets built on.

## 0. Stop stale processes first

`dotnet run` spawns a child `PriceSense.Api.exe`, so killing whatever holds port 5119 can leave an
orphan that locks the build output and produces a confusing `MSB3027 file is locked` error:

```powershell
Get-Process -Name "PriceSense.Api" -ErrorAction SilentlyContinue | Stop-Process -Force
```

## 1. Database

```powershell
cd C:\dev\CLIENTS\PRICESENSE\Backend
docker compose up -d
docker compose ps
```

Postgres listens on host port **5434** (5433 was taken by another project). Wait for *healthy*
before touching EF — a connection refused here looks exactly like a broken migration.

## 2. Backend

```powershell
cd C:\dev\CLIENTS\PRICESENSE\Backend
dotnet build
dotnet test
dotnet ef database update --project src\PriceSense.Api
```

Expect **315 tests**: analytics engine, architecture invariants, CSV import parsing, PSA CSV parsing,
and reference-data integrity. `dotnet test` reporting zero tests is a failure, not a pass.

## 3. Frontend

```powershell
cd C:\dev\CLIENTS\PRICESENSE\Frontend\pricesense-web
npm run build
npx ng test --watch=false
```

Expect **150 tests**. Angular treats template type errors as build errors, so `npm run build` is a
real check on bindings. The dev server runs on **4300**, not 4200.

## 4. API smoke

Start the API, then confirm the things most likely to be silently broken:

```powershell
# reference data resolves
curl.exe -s http://localhost:5119/api/municipalities
curl.exe -s http://localhost:5119/api/commodities

# analytics compute, and the provincial benchmark is attached
curl.exe -s "http://localhost:5119/api/analytics/summary?commodityId=1&municipalityId=2"

# the collection sheet is generated and importable
curl.exe -s -o NUL -w "%{http_code} %{content_type}" "http://localhost:5119/api/imports/template?municipalityId=2"

# published provincial series (use a real commodity id from /api/commodities)
curl.exe -s "http://localhost:5119/api/benchmarks/series?commodityId=27"

# anomalies, windowed and severity-filtered server-side
curl.exe -s "http://localhost:5119/api/analytics/anomalies?months=12&minimumSeverity=Severe"

# provenance runs both ways: rows currently attributed to an import
curl.exe -s "http://localhost:5119/api/observations?datasetImportId=<id>&pageSize=5"

# writes are actually protected — all three must be 401
curl.exe -s -o NUL -w "%{http_code}" -X POST http://localhost:5119/api/commodities
curl.exe -s -o NUL -w "%{http_code}" -X PUT  http://localhost:5119/api/commodities/1
curl.exe -s -o NUL -w "%{http_code}" -X POST http://localhost:5119/api/benchmarks/psa/sync
```

The authorization checks matter most. Note that `POST /api/imports/csv` returns 415 without a
multipart body — send a real file to see the 401.

### Expected data shape

```
municipalities        5
commodities          58   (52 with a PSA provincial benchmark)
price_observations   19,720   synthetic, provider "Synthetic — Demo"
benchmark_observations 5,290  real, PSA OpenSTAT, Surigao del Sur, 2018-01..2026-08
```

## 5. Architecture and design invariants

Enforced by test rather than inspection — `ArchitectureTests` covers slice isolation, internal
handlers and endpoints, `Domain` independence, and handler reachability. Beyond those, check by grep
and name which method you used:

- no raw hex colour outside `chart-theme.ts` and `index.html`;
- no Tailwind default-palette class (`bg-blue-500` and friends must not resolve);
- no emoji in any template;
- no statistic computed outside `Domain/Analytics/`;
- no `CancellationToken.None`.

## 6. The claims that must stay true

These are the project's load-bearing promises. If any fails, the failure is not cosmetic:

- **Provincial and municipal figures never mix.** They live in separate tables; a benchmark is never
  written into a municipal gap. Verifiable directly: query `/api/observations?datasetImportId=` with a
  PSA sync's import id — it must return **zero** municipal rows, because that sync wrote only to
  `benchmark_observations`.
- **Every displayed number is reproducible** from stored observations by a documented formula.
- **Gated analytics refuse rather than fabricate.** Shrink a date range on the Intelligence page
  until seasonality and forecast report insufficient data — that behaviour is the feature.
- **Synthetic data is labelled synthetic** on the Data & provenance page.

## Report format

State, per item: what you ran, the result, and anything you could not verify and why. Then give the
verdict — pass or fail. Do not soften a failure into a caveat.
