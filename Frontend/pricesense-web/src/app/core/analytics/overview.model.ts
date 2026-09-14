/**
 * The dashboard overview contract.
 *
 * In `core/` rather than in the dashboard feature because two features consume it —
 * the dashboard and the anomalies page — and features must never import each other.
 * Routing a shared contract through `core/` is the boundary-preserving way to share
 * it; duplicating the interface would be the alternative and would drift.
 */

export interface CoverageSummary {
  readonly totalObservations: number;
  readonly commoditiesTracked: number;
  readonly municipalitiesCovered: number;
  readonly earliestPeriod: string | null;
  readonly latestPeriod: string | null;
  readonly yearsOfHistory: number;
  readonly importCount: number;
  readonly lastImportedAt: string | null;
}

export interface CommodityMovement {
  readonly commodityId: number;
  readonly commodityName: string;
  readonly unit: string;
  readonly changePercent: number;
  readonly municipalitiesMeasured: number;
}

export interface VolatileCommodity {
  readonly commodityId: number;
  readonly commodityName: string;
  readonly volatilityPercent: number;
  readonly volatilityClass: string;
}

export interface PressuredCommodity {
  readonly commodityId: number;
  readonly commodityName: string;
  readonly municipalityId: number;
  readonly municipalityName: string;
  readonly score: number;
  readonly classification: string;
}

export interface RecentAnomaly {
  readonly commodityId: number;
  readonly commodityName: string;
  readonly municipalityId: number;
  readonly municipalityName: string;
  readonly period: string;
  readonly previousPrice: number;
  readonly price: number;
  readonly changePercent: number;
  readonly severity: string;
}

export interface DashboardOverview {
  readonly coverage: CoverageSummary;
  readonly latestPeriod: string | null;
  readonly averageYearOverYearPercent: number | null;
  readonly seriesMeasured: number;
  readonly mostIncreased: readonly CommodityMovement[];
  readonly mostDecreased: readonly CommodityMovement[];
  readonly mostVolatile: readonly VolatileCommodity[];
  readonly underStrongPressure: readonly PressuredCommodity[];
  readonly recentAnomalies: readonly RecentAnomaly[];
}
