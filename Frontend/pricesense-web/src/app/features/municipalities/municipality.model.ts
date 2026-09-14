export interface IndexPoint {
  readonly period: string;
  readonly index: number;
  readonly commodityCount: number;
}

export interface CategoryMovement {
  readonly category: string;
  readonly commodityCount: number;
  readonly latestIndex: number;
  readonly changePercent: number;
  readonly points: readonly IndexPoint[];
}

export interface CommodityStanding {
  readonly commodityId: number;
  readonly commodityName: string;
  readonly localName: string | null;
  readonly category: string;
  readonly unit: string;
  readonly price: number;
  readonly rank: number;
  readonly ofMunicipalities: number;
  readonly deviationFromClusterPercent: number;
  readonly provincialPrice: number | null;
  readonly deviationFromProvincePercent: number | null;
}

export interface BandCount {
  readonly band: string;
  readonly count: number;
}

export interface Mover {
  readonly commodityId: number;
  readonly commodityName: string;
  readonly unit: string;
  readonly firstPrice: number;
  readonly latestPrice: number;
  readonly changePercent: number;
}

export interface VolatileEntry {
  readonly commodityId: number;
  readonly commodityName: string;
  readonly volatilityPercent: number;
  readonly volatilityClass: string;
}

export interface PressureEntry {
  readonly commodityId: number;
  readonly commodityName: string;
  readonly score: number;
  readonly classification: string;
}

export interface AnomalyEntry {
  readonly commodityId: number;
  readonly commodityName: string;
  readonly period: string;
  readonly previousPrice: number;
  readonly price: number;
  readonly changePercent: number;
  readonly severity: string;
}

export interface MunicipalityFacts {
  readonly id: number;
  readonly code: string;
  readonly name: string;
  readonly slug: string;
  readonly psgcCode: string;
  readonly population: number;
  readonly households: number;
  readonly landAreaSqKm: number;
  readonly populationDensity: number;
  readonly barangays: number;
  readonly incomeClass: string;
  readonly povertyIncidencePercent: number;
  readonly povertyIncidenceLower90: number;
  readonly povertyIncidenceUpper90: number;
  readonly coastalWaters: string;
  readonly economicProfile: string | null;
}

export interface Coverage {
  readonly observationCount: number;
  readonly commoditiesCovered: number;
  readonly commoditiesWithBenchmark: number;
  readonly firstPeriod: string | null;
  readonly latestPeriod: string | null;
  readonly monthsCovered: number;
}

/**
 * Position against the cluster and the province, counted across commodities.
 *
 * Counts rather than a single rank: a town can be cheapest on fish and dearest on rice, and one
 * number would hide that.
 */
export interface Standing {
  readonly commoditiesCompared: number;
  readonly cheapestCount: number;
  readonly dearestCount: number;
  readonly averageDeviationFromClusterPercent: number;
  readonly benchmarkCompared: number;
  readonly aboveProvinceCount: number;
  readonly belowProvinceCount: number;
  readonly averageDeviationFromProvincePercent: number | null;
}

export interface MunicipalityProfile {
  readonly municipality: MunicipalityFacts;
  readonly coverage: Coverage;
  readonly rangeFrom: string | null;
  readonly rangeTo: string | null;
  readonly indexBasePeriod: string | null;

  /**
   * The headline movement: latest index against the same month a year earlier.
   *
   * Same-month by design. Base-to-latest compares different calendar months, so seasonality
   * contaminates it — in this dataset that figure reads as a fall during a sustained rise.
   */
  readonly changeLast12MonthsPercent: number | null;

  /** Base to latest. Only meaningful when both fall in the same calendar month. */
  readonly changeSinceBasePercent: number | null;

  readonly priceLevel: readonly IndexPoint[];
  readonly clusterPriceLevel: readonly IndexPoint[];
  readonly provincialPriceLevel: readonly IndexPoint[];
  readonly categories: readonly CategoryMovement[];
  readonly standing: Standing;
  readonly standings: readonly CommodityStanding[];
  readonly volatilityDistribution: readonly BandCount[];
  readonly pressureDistribution: readonly BandCount[];
  readonly largestIncreases: readonly Mover[];
  readonly largestDecreases: readonly Mover[];
  readonly mostVolatile: readonly VolatileEntry[];
  readonly underStrongPressure: readonly PressureEntry[];
  readonly recentAnomalies: readonly AnomalyEntry[];

  /** Measures that could not be computed, each with the reason. */
  readonly unavailable: readonly string[];
}
