export interface MunicipalityPrice {
  readonly municipalityId: number;
  readonly municipalityName: string;
  readonly hasData: boolean;
  readonly period: string | null;
  readonly price: number | null;
  readonly deviationFromAveragePercent: number | null;
  readonly rank: number | null;
  readonly monthOverMonthPercent: number | null;
}

export interface GeographicComparison {
  readonly commodityId: number;
  readonly commodityName: string;
  readonly unit: string;
  readonly comparisonPeriod: string;
  readonly averagePrice: number;
  readonly municipalitiesWithData: number;
  readonly lowestPrice: number | null;
  readonly cheapestMunicipality: string | null;
  readonly highestPrice: number | null;
  readonly mostExpensiveMunicipality: string | null;
  readonly spreadPercent: number | null;
  readonly municipalities: readonly MunicipalityPrice[];
}

export interface CommodityChange {
  readonly commodityId: number;
  readonly commodityName: string;
  readonly category: string;
  readonly unit: string;
  readonly observationCount: number;
  readonly firstPeriod: string;
  readonly firstPrice: number;
  readonly latestPeriod: string;
  readonly latestPrice: number;
  readonly changePercent: number;
  readonly volatilityPercent: number | null;
  readonly volatilityClass: string | null;
}

export interface CommodityComparison {
  readonly municipalityId: number;
  readonly municipalityName: string;
  readonly from: string | null;
  readonly to: string | null;
  readonly commodities: readonly CommodityChange[];
  readonly volatilityBands: string;
}

export interface BenchmarkSeriesPoint {
  readonly period: string;
  readonly price: number;
}

/** The published provincial series, from the dedicated benchmark endpoint. */
export interface BenchmarkSeries {
  readonly commodityId: number;
  readonly commodityName: string;
  readonly unit: string;
  readonly source: string;
  readonly geography: string;
  readonly psaLabel: string | null;
  readonly retrievedAt: string | null;
  readonly observationCount: number;
  readonly firstPeriod: string | null;
  readonly latestPeriod: string | null;
  readonly points: readonly BenchmarkSeriesPoint[];
}
