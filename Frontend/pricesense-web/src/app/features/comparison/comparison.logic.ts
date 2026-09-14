import { PriceMatrixMunicipality, PriceMatrixRow } from './price-matrix.model';

/**
 * Pure logic behind the comparison page.
 *
 * Separated from the component for the same reason as the dashboard's: `httpResource` re-fires when its
 * request factory returns a fresh object, so asserting on a component that owns three of them is
 * fragile. The rules worth protecting are here, where a test can reach them directly.
 */

/** Below this many reporting municipalities there is no comparison to draw. */
export const MINIMUM_REPORTING = 2;

/** Deviation beyond this, in either direction, is emphasised as an outlier. */
export const OUTLIER_THRESHOLD_PERCENT = 10;

/**
 * Rows worth showing: at least two municipalities reported.
 *
 * A commodity priced by one town has no average to deviate from, and showing it as 0% would imply the
 * town matched a consensus that does not exist.
 */
export function comparableRows(rows: readonly PriceMatrixRow[]): readonly PriceMatrixRow[] {
  return rows.filter((row) => row.municipalitiesReporting >= MINIMUM_REPORTING);
}

/**
 * Emphasis for one deviation figure.
 *
 * Direction comes from the rise and fall tokens, which the design system restricts to numbers, and is
 * always accompanied by an explicit sign so it never depends on colour alone. Weight carries magnitude,
 * keeping the two signals separate.
 */
export function deviationClass(deviation: number | null): string {
  if (deviation === null) {
    return 'text-ink-300';
  }

  const direction = deviation > 0 ? 'text-rise' : deviation < 0 ? 'text-fall' : 'text-ink-500';

  return Math.abs(deviation) >= OUTLIER_THRESHOLD_PERCENT ? `${direction} font-semibold` : direction;
}

/**
 * A signed percentage, or an em dash where nothing was reported.
 *
 * The dash matters: a municipality that recorded no price is not a municipality that matched the
 * average, and printing 0.0% would say exactly that.
 */
export function formatDeviation(deviation: number | null): string {
  if (deviation === null) {
    return '—';
  }

  const sign = deviation > 0 ? '+' : '';

  return `${sign}${deviation.toFixed(1)}%`;
}

/**
 * One sentence describing where a municipality sits across the whole basket.
 *
 * The counts alone read as a scoreboard. This says what they mean, and says nothing at all when the
 * town reported no prices, rather than describing an average of no observations.
 */
export function describeStanding(item: PriceMatrixMunicipality): string {
  if (item.averageDeviationPercent === null) {
    return `${item.name} reported no prices for this month.`;
  }

  const magnitude = Math.abs(item.averageDeviationPercent).toFixed(1);

  const position =
    item.averageDeviationPercent > 0
      ? `${magnitude}% above`
      : item.averageDeviationPercent < 0
        ? `${magnitude}% below`
        : 'level with';

  return `${item.name} averages ${position} the CARCANMADCARLAN average, cheapest on ${item.cheapestCount} commodities and dearest on ${item.dearestCount}.`;
}

/**
 * The commodities where the five towns disagree most, widest spread first.
 *
 * Spread is the gap from the lowest to the highest reported price, so this surfaces where location
 * matters most to a buyer.
 */
export function widestSpreads(
  rows: readonly PriceMatrixRow[],
  count: number,
): readonly PriceMatrixRow[] {
  return [...comparableRows(rows)]
    .sort((first, second) => second.spreadPercent - first.spreadPercent)
    .slice(0, Math.max(0, count));
}
