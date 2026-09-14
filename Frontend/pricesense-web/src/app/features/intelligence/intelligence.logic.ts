import { BenchmarkPoint, PricePoint } from './intelligence.model';

/**
 * Pure computation for the intelligence page.
 *
 * Extracted from the component because none of it needs Angular: it is a function of the loaded
 * summary and nothing else. Keeping it here means it can be tested directly against literal data
 * rather than through a component's HTTP lifecycle, and the assertions end up checking the rule
 * rather than the plumbing.
 */

export interface MonthlyRecordRow {
  readonly period: string;
  readonly price: number;

  /** Null across a gap and for the first month on record. */
  readonly changePercent: number | null;

  /** The published provincial figure for this same month, or null if none exists. */
  readonly benchmark: number | null;
  readonly deviationPercent: number | null;
}

/** The `YYYY-MM` key of the month before the given one, or null if it cannot be read. */
export function previousMonthKey(key: string): string | null {
  const [yearText, monthText] = key.split('-');
  const year = Number(yearText);
  const month = Number(monthText);

  if (!Number.isInteger(year) || !Number.isInteger(month) || month < 1 || month > 12) {
    return null;
  }

  return month === 1
    ? `${year - 1}-12`
    : `${year}-${String(month - 1).padStart(2, '0')}`;
}

/** The `YYYY-MM` portion of an ISO date. */
export function monthKey(period: string): string {
  return period.slice(0, 7);
}

/**
 * Builds the monthly record, newest first.
 *
 * Two rules are load-bearing and both mirror the backend:
 *
 * - the change is computed only against the **immediately preceding calendar month**, so a gap leaves
 *   it blank rather than reporting a multi-month move as one month's change; and
 * - the benchmark is matched **by period**, not by array position, because the provincial series
 *   starts earlier than the municipal one and can have its own gaps — index alignment would silently
 *   shift every figure.
 */
export function buildMonthlyRecord(
  points: readonly PricePoint[],
  benchmarkPoints: readonly BenchmarkPoint[],
): readonly MonthlyRecordRow[] {
  const benchmarkByPeriod = new Map(
    benchmarkPoints.map((point) => [monthKey(point.period), point.price]),
  );

  const priceByPeriod = new Map(points.map((point) => [monthKey(point.period), point.price]));

  const rows = points.map((point) => {
    const key = monthKey(point.period);
    const previousKey = previousMonthKey(key);
    const previous = previousKey === null ? undefined : priceByPeriod.get(previousKey);
    const benchmark = benchmarkByPeriod.get(key) ?? null;

    return {
      period: point.period,
      price: point.price,
      changePercent:
        previous !== undefined && previous !== 0
          ? ((point.price - previous) / previous) * 100
          : null,
      benchmark,
      deviationPercent:
        benchmark !== null && benchmark !== 0
          ? ((point.price - benchmark) / benchmark) * 100
          : null,
    };
  });

  return [...rows].reverse();
}

/**
 * Geometry for a centre-anchored contribution bar, in percent of track width.
 *
 * The bar grows right from the centre for a positive contribution and left for a negative one, so the
 * sign is visible without reading the number.
 */
export function barLeft(normalized: number): number {
  return normalized >= 0 ? 50 : 50 + normalized * 50;
}

export function barWidth(normalized: number): number {
  return Math.abs(normalized) * 50;
}

/**
 * Colour for a contribution bar.
 *
 * Accent upward, primary downward — deliberately *not* the rise and fall colours, which the design
 * system reserves for numeric direction only and never for chrome.
 */
export function barColor(normalized: number): string {
  return normalized >= 0 ? 'var(--color-accent)' : 'var(--color-primary)';
}

/** A trend of `Unknown` means the gate was not met; say so in words rather than showing the enum. */
export function trendLabel(direction: string): string {
  return direction === 'Unknown' ? 'Not enough data' : direction;
}
