# PriceSense — Project Rules

Full plan: `Docs/PriceSense_Development_Plan.md`. Scope: `Docs/PriceSense_CARCANMADCARLAN_Project_Concept.md`.
Detailed procedures are skills: `/ps-slice`, `/ps-feature`, `/ps-analytics`, `/ps-verify`.

## Layout

```
Backend/  PriceSense.sln, docker-compose.yml, src/PriceSense.Api/, tests/PriceSense.Api.Tests/
Frontend/ pricesense-web/
Docs/     concept + development plan
```

## Non-negotiable

1. **Every displayed number is reproducible** from stored observations by a formula documented in
   plan §3. No LLM produces any figure or interpretation. If a feature would break this, reject it.
2. **Analytics are pure static functions** in `Domain/Analytics/`, over
   `IReadOnlyList<PricePoint>`. No EF, HTTP, DI, or clock inside them.
3. **Minimum-observation gates live in the domain layer**, not the UI. Every analytic can return
   `InsufficientData`. Never fabricate or zero-pad a statistic.
4. **Writes require auth; reads are public.** Never add a write endpoint without
   `.RequireAuthorization()`.
5. `UNIQUE (commodity_id, municipality_id, period)` is how duplicates are prevented. Do not
   reimplement dedup in application code.
6. Periods are month-granular `DateOnly` pinned to day 1. UTC for timestamps. `TimeProvider` only.
7. Never call the latest observation "today's price". It is "as of {Month Year}".

## Backend conventions

Folder per use case under `Features/{Area}/{UseCase}/`. Fixed file names: `Command.cs`, `Query.cs`,
`Validator.cs`, `Handler.cs`, `Response.cs`, `Endpoint.cs` — the folder carries the name, so the
type is `Create.Command`. `Handler`/`Validator`/`Endpoint` are `internal sealed`; only requests and
responses are public. Collapse a slice under ~60 lines into one `Slice.cs`.

`Result` for expected failures, `IExceptionHandler` for the rest. Error codes only in
`Domain/Errors/{Entity}Errors.cs`. `AppDbContext` directly — no repository, no unit of work.
`AsNoTracking()` and projection straight into the response on reads. Thread `CancellationToken`
everywhere. Slices never reference each other or `DependencyInjection/`.

Excluded by decision: OpenTelemetry, caching, rate limiting, idempotency, MediatR.

## Frontend conventions

`core/` (wiring) · `shared/` (dumb UI, a leaf) · `features/` (one lazy folder each). Cross-root
imports use `@core/*`, `@shared/*`, `@features/*`; within a feature use relative paths. Features
never import each other.

`inject()`, `input()`, `output()`, signals, `computed()`, `OnPush`, `protected` for
template-only members. `httpResource` for reads, `HttpClient` for mutations. Relative URLs only —
the base URL lives in `apiInterceptor`. `@if`/`@for` with `track`. No `localStorage` in components,
no `environment` import outside `core/`.

## Design rules

Four colours: `--ps-ink-*` (9-step neutral, ~90% of the UI), `--ps-primary #155E75`,
`--ps-accent #B45309` (second data series only), plus `--ps-rise #B42318` / `--ps-fall #067647`
**on numbers only, never on chrome**. Tailwind's default palette is disabled — only project tokens
resolve.

Inter; `tabular-nums` on every figure. 4px spacing scale. Surfaces are white with a 1px
`--ps-ink-200` border and 8px radius — **borders, not shadows**. Compact density (36px table rows):
this is an instrument, not a landing page.

No emoji, ever — icons are inline SVG. No chart junk: horizontal gridlines only, no axis lines, no
gradients, no legend for a single series. Every panel handles loading / empty / error /
insufficient-data. Direction is never colour alone — always colour plus a sign or arrow.

## Verification

After any backend change: `dotnet build` then `dotnet test`. After any frontend change:
`ng build`. Fix failures before reporting. State what was verified and what was not.
