/**
 * Deviation from the five-municipality average for every commodity in one month.
 *
 * Measured on price levels rather than an index: indexing each commodity to its own base cancels the
 * constant multiplier that separates the municipalities, so an index matrix reads as near-identical
 * everywhere and answers nothing.
 */
export interface PriceMatrixCell {
  readonly municipalityId: number;
  /** Null where the municipality reported nothing. Not zero, which would be a price. */
  readonly price: number | null;
  readonly deviationPercent: number | null;
}

export interface PriceMatrixRow {
  readonly commodityId: number;
  readonly commodityName: string;
  readonly category: string;
  readonly unit: string;
  readonly averagePrice: number;
  readonly municipalitiesReporting: number;
  readonly spreadPercent: number;
  readonly cells: readonly PriceMatrixCell[];
}

export interface PriceMatrixMunicipality {
  readonly municipalityId: number;
  readonly name: string;
  readonly slug: string;
  readonly cheapestCount: number;
  readonly dearestCount: number;
  readonly averageDeviationPercent: number | null;
}

export interface PriceMatrix {
  readonly period: string | null;
  readonly municipalities: readonly PriceMatrixMunicipality[];
  readonly rows: readonly PriceMatrixRow[];
}
