---
name: ps-analytics
description: Work on the PriceSense statistical engine — trend, volatility, seasonality, anomaly detection, price pressure, forecasting, or insight rules. Carries the exact formulas, thresholds, and minimum-data gates, plus the rules for testing them.
metadata:
  version: "1.0.0"
---

# PriceSense — Statistical engine

Target: `Backend/src/PriceSense.Api/Domain/Analytics/`. Authoritative spec:
`Docs/PriceSense_Development_Plan.md` §3 — read it before changing a formula.

Task: $ARGUMENTS

## Ground rules

1. **Pure functions only.** Static, over `IReadOnlyList<PricePoint>` where
   `PricePoint(DateOnly Period, decimal Price)` is ascending. No EF, HTTP, DI, DateTime.Now, or
   randomness. A caller must be able to compute any result from a literal array in a test.
2. **Return inputs alongside outputs.** Every result record carries the values used — observation
   count, coverage range, the intermediate figures. Concept §5.3 requires traceability, and the UI
   shows the breakdown.
3. **Gate, do not guess.** Below the minimum observation count, return `InsufficientData` with the
   required count. Never zero-pad, extrapolate backwards, or silently widen a window.
4. **Percent changes compare adjacent calendar periods.** If the expected prior month is absent,
   the result is `null` — never compare against an older point as a substitute.
5. **`decimal` for money, `double` for statistics.** Convert once at the boundary and round only at
   the response edge.
6. **Changing a threshold means changing plan §3 and the tests in the same edit.** A constant that
   exists only in code is undocumented and indefensible in review.

## Fixed constants

| Analytic | Constant | Value |
|---|---|---|
| Trend dead-band | normalised slope | ±0.5 %/month |
| Volatility bands | Low / Moderate / High / Very High | `<2`, `<5`, `<10`, `>=10` (stdev of MoM %) |
| Anomaly | modified Z threshold | 3.5 |
| Anomaly | materiality floor | 5.0 percentage points |
| Anomaly | severity | Moderate 3.5–5, High 5–8, Severe ≥8 |
| Anomaly | MAD constant | 0.6745 |
| IQR outlier | Tukey fence | 1.5 × IQR |
| Pressure weights | MoM / momentum / YoY / seasonal / volatility | 30 / 25 / 25 / 10 / 10 |
| Pressure bands | Declining / Stable / Moderate / Strong | `<-10`, `-10..10`, `10..35`, `>35` |
| Exponential smoothing | alpha | 0.3 |
| WMA | weights on last 3 | 3 / 2 / 1 |
| Forecast interval | z | 1.96 |

## Minimum observations

| Analytic | Gate |
|---|---|
| Descriptive stats | 2 |
| Trend direction | 3 |
| Volatility | 6 |
| Seasonality | 24 observations; a calendar month needs ≥1 detrended ratio |
| Anomalies | 8 |
| Price pressure | 2 (MoM component alone) |
| Forecast | 6 |
| Percentile insight | 12 |

## Two things that are easy to get wrong

**Seasonality must use the centred moving average.** Two simpler methods are wrong and both were
tried: averaging raw prices per calendar month reports "December is expensive" on any rising series
because December is late, and dividing by the year's own mean fixes the between-year level shift but
leaves the within-year climb. Divide by a centred 12-month moving average (13 points, ends
half-weighted) instead. A centred symmetric average of a straight line equals the line at its
centre, so a purely linear series yields ratios of exactly 1 and indices of exactly 100 — that test
is the proof the method works, and it must be exact, not approximate.

**Anomaly detection needs the materiality floor.** Median/MAD is the right choice for small samples,
but on a near-constant series MAD approaches zero and trivial moves produce enormous Z-scores. The
`|change| >= 5pp` floor is what stops a ₱0.50 move on a ₱50 commodity being reported as severe. If
`MAD == 0`, fall back to sample stdev; if that is 0 too, there are no anomalies.

## Testing requirements

Every analytic needs, at minimum:

1. A **hand-computed known-value case** — a small literal series with the expected result worked out
   independently, not copied from the implementation's output. Any other test shape only proves the
   code is self-consistent.
2. **Both sides of each gate** — n = gate−1 returns `InsufficientData`, n = gate returns a value.
3. **A degenerate case** — constant series, single point, empty series, all-identical prices.
4. **A gap case** — a missing month, asserting MoM/YoY correctly return `null`.

Plus, specifically:
- seasonality on a purely linear series → every index exactly 100.0 and strength exactly 0;
- seasonality on a pattern repeating identically each year → the real pattern, hand-computable
  because the centred average is exactly constant;
- anomaly on a constant series with one tiny move → no anomaly (floor holds);
- anomaly on a clear spike → flagged, with the expected severity;
- pressure with missing components → weights renormalised over available components only, and the
  unavailable ones named in the result;
- forecast backtest → the method with the lowest MAPE is the one selected.

Run `dotnet test` from `Backend/` and report the count. Phase 5 of the plan does not pass until
every one of these is green: if the statistics are wrong, everything downstream is confidently wrong.
