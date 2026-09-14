import { CommodityMovement, RecentAnomaly, VolatileCommodity } from '@core/analytics/overview.model';
import { CoverageRow } from './coverage.model';

/**
 * Pure logic behind the dashboard.
 *
 * Extracted from the component because `httpResource` re-fires whenever its request factory returns a
 * new object, which makes a component driven through `HttpTestingController` unreliable to assert on.
 * These functions take plain data and return plain data, so the behaviour that matters is testable
 * without a TestBed at all.
 */

/** Severity bands that warrant standing out in the headline count. */
const PROMINENT_SEVERITIES = new Set(['Severe', 'High']);

/**
 * The largest year-on-year rise, or null when nothing rose.
 *
 * Takes the API's own ranking rather than re-sorting, so the headline figure and the table beneath it
 * cannot disagree. A movement of zero or below is not an increase and returns null rather than being
 * presented as the "largest".
 */
export function largestIncrease(
  movements: readonly CommodityMovement[],
): CommodityMovement | null {
  const top = movements[0];

  return top !== undefined && top.changePercent > 0 ? top : null;
}

/** The most volatile commodity, in the order the API ranked them. */
export function mostVolatile(items: readonly VolatileCommodity[]): VolatileCommodity | null {
  return items[0] ?? null;
}

/** How many recent anomalies fall in the two highest severity bands. */
export function severeAnomalyCount(anomalies: readonly RecentAnomaly[]): number {
  return anomalies.filter((item) => PROMINENT_SEVERITIES.has(item.severity)).length;
}

/** Whether a severity deserves the emphasised badge. */
export function isProminentSeverity(severity: string): boolean {
  return PROMINENT_SEVERITIES.has(severity);
}

/**
 * Shading for one coverage cell.
 *
 * Three steps only, and project tokens rather than a colour ramp. The question a reader has is "is
 * anything missing", not "rank these towns"; a gradient would invite reading precision into a
 * completeness figure that is really just complete, partial, or absent.
 */
export function coverageTone(percent: number): string {
  if (percent >= 100) {
    return 'bg-primary-soft text-primary';
  }

  if (percent === 0) {
    return 'bg-ink-100 text-ink-400';
  }

  return 'bg-ink-50 text-ink-700';
}

/**
 * Municipalities that did not report everything monitored, worst first.
 *
 * Used to say plainly which towns explain an incomplete month instead of leaving a reader to scan the
 * grid for gaps.
 */
export function incompleteMunicipalities(
  rows: readonly CoverageRow[],
): readonly CoverageRow[] {
  return [...rows]
    .filter((row) => row.reported < row.monitored)
    .sort((first, second) => first.completenessPercent - second.completenessPercent);
}
