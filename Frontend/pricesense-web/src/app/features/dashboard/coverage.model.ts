/**
 * How completely each municipality reported each commodity group in one month.
 *
 * Every cross-municipality figure assumes the towns reported roughly the same basket. This is how a
 * reader checks that assumption instead of taking it on trust.
 */
export interface CoverageCell {
  readonly category: string;
  readonly reported: number;
  readonly monitored: number;
  readonly completenessPercent: number;
}

export interface CoverageRow {
  readonly municipalityId: number;
  readonly municipalityName: string;
  readonly municipalitySlug: string;
  readonly cells: readonly CoverageCell[];
  readonly reported: number;
  readonly monitored: number;
  readonly completenessPercent: number;
}

export interface CoverageMatrix {
  readonly period: string | null;
  readonly categories: readonly string[];
  readonly municipalities: readonly CoverageRow[];
  readonly reported: number;
  readonly monitored: number;
  readonly isComplete: boolean;
}
