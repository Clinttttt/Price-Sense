/**
 * Display formatting. Pure functions, no dependencies — `shared/` is a leaf.
 *
 * All figures are rendered with a fixed number of decimals rather than a
 * "smart" variable precision: in a column, varying decimal counts misalign the
 * digits and make two comparable numbers look different in kind.
 */

const PESO = '\u20B1';

/** A month period as it appears everywhere in the UI, e.g. "Aug 2026". */
export function formatPeriod(period: string | null | undefined): string {
  if (!period) {
    return '—';
  }

  const date = new Date(`${period.slice(0, 10)}T00:00:00Z`);

  if (Number.isNaN(date.getTime())) {
    return '—';
  }

  return date.toLocaleDateString('en-PH', { month: 'short', year: 'numeric', timeZone: 'UTC' });
}

export function formatPeriodLong(period: string | null | undefined): string {
  if (!period) {
    return '—';
  }

  const date = new Date(`${period.slice(0, 10)}T00:00:00Z`);

  if (Number.isNaN(date.getTime())) {
    return '—';
  }

  return date.toLocaleDateString('en-PH', { month: 'long', year: 'numeric', timeZone: 'UTC' });
}

export function formatMoney(value: number | null | undefined, decimals = 2): string {
  if (value === null || value === undefined) {
    return '—';
  }

  return (
    PESO +
    value.toLocaleString('en-PH', {
      minimumFractionDigits: decimals,
      maximumFractionDigits: decimals,
    })
  );
}

/** A signed percentage. The sign is always shown so direction never relies on colour alone. */
export function formatPercent(value: number | null | undefined, decimals = 1): string {
  if (value === null || value === undefined) {
    return '—';
  }

  const sign = value > 0 ? '+' : '';

  return `${sign}${value.toFixed(decimals)}%`;
}

export function formatNumber(value: number | null | undefined, decimals = 0): string {
  if (value === null || value === undefined) {
    return '—';
  }

  return value.toLocaleString('en-PH', {
    minimumFractionDigits: decimals,
    maximumFractionDigits: decimals,
  });
}

export function formatDateTime(value: string | null | undefined): string {
  if (!value) {
    return '—';
  }

  const date = new Date(value);

  if (Number.isNaN(date.getTime())) {
    return '—';
  }

  return date.toLocaleString('en-PH', {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
}

/** Splits a PascalCase enum name for display, e.g. "VeryHigh" to "Very High". */
export function humanizeEnum(value: string | null | undefined): string {
  if (!value) {
    return '—';
  }

  return value.replace(/([a-z])([A-Z])/g, '$1 $2');
}

export type Direction = 'rise' | 'fall' | 'flat';

export function directionOf(value: number | null | undefined, deadband = 0.05): Direction {
  if (value === null || value === undefined || Math.abs(value) <= deadband) {
    return 'flat';
  }

  return value > 0 ? 'rise' : 'fall';
}
