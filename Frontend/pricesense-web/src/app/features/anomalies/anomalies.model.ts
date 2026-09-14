export interface DetectedAnomaly {
  readonly commodityId: number;
  readonly commodityName: string;
  readonly localName: string | null;
  readonly unit: string;
  readonly municipalityId: number;
  readonly municipalityName: string;
  readonly period: string;
  readonly previousPrice: number;
  readonly price: number;
  readonly changePercent: number;
  readonly modifiedZScore: number;
  readonly severity: string;
  readonly isIqrOutlier: boolean;
}

export interface AnomalyReport {
  readonly windowStart: string | null;
  readonly latestPeriod: string | null;

  /** Every commodity-and-municipality series looked at. */
  readonly seriesScanned: number;

  /**
   * Series with enough history for detection to run.
   *
   * Reported separately from `seriesScanned` so an empty result can be read correctly: it
   * distinguishes "nothing abnormal happened" from "not enough history to tell".
   */
  readonly seriesEligible: number;

  readonly totalDetected: number;
  readonly severeCount: number;
  readonly increaseCount: number;
  readonly decreaseCount: number;

  /** The published detection constants, so the method is stated rather than hidden. */
  readonly requiredObservations: number;
  readonly modifiedZThreshold: number;
  readonly materialityFloorPercent: number;

  readonly anomalies: readonly DetectedAnomaly[];
}
