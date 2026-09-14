/**
 * Client-side CSV export.
 *
 * Generated from the data already on screen rather than by a second server round trip, which keeps
 * one property that matters for a platform built on reproducibility: what you export is exactly what
 * you were looking at. A separate export endpoint could return a different result if the underlying
 * data changed between the view loading and the download, and the file would carry no sign of it.
 *
 * Pure functions with no Angular dependency — `shared/` is a leaf.
 */

export interface CsvColumn<TRow> {
  readonly header: string;
  readonly value: (row: TRow) => string | number | null | undefined;
}

/** Quotes a field per RFC 4180, but only when it actually needs it. */
function escapeField(value: string | number | null | undefined): string {
  if (value === null || value === undefined) {
    return '';
  }

  const text = String(value);

  return /[",\r\n]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text;
}

export function toCsv<TRow>(rows: readonly TRow[], columns: readonly CsvColumn<TRow>[]): string {
  const lines = [columns.map((column) => escapeField(column.header)).join(',')];

  for (const row of rows) {
    lines.push(columns.map((column) => escapeField(column.value(row))).join(','));
  }

  // Trailing newline: some tools drop the last row without one.
  return `${lines.join('\r\n')}\r\n`;
}

/**
 * Triggers a download of the given CSV text.
 *
 * The UTF-8 BOM is deliberate: without it Excel on Windows opens the file as the system codepage and
 * mangles the peso sign and any accented local name.
 */
export function downloadCsv(fileName: string, csv: string): void {
  const blob = new Blob([`\uFEFF${csv}`], { type: 'text/csv;charset=utf-8' });
  const url = URL.createObjectURL(blob);

  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.style.display = 'none';

  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);

  // Released on the next tick; revoking immediately can cancel the download in some browsers.
  setTimeout(() => URL.revokeObjectURL(url), 0);
}

/** A filename-safe slug, so a commodity name never produces an invalid file name. */
export function slugify(value: string): string {
  return value
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '')
    .slice(0, 60);
}
