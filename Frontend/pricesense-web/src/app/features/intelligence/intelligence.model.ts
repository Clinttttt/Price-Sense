export interface SeriesContext {
  readonly commodityId: number;
  readonly commodityCode: string;
  readonly commodityName: string;
  readonly unit: string;
  readonly municipalityId: number;
  readonly municipalityName: string;
  readonly firstPeriod: string;
  readonly latestPeriod: string;
  readonly observationCount: number;
}

export interface PricePoint {
  readonly period: string;
  readonly price: number;
}

export type TrendDirection = 'Unknown' | 'Downward' | 'Flat' | 'Upward';

export interface TrendStatistics {
  readonly observationCount: number;
  readonly firstPeriod: string;
  readonly latestPeriod: string;
  readonly latestPrice: number;
  readonly previousPeriodPrice: number | null;
  readonly monthOverMonthPercent: number | null;
  readonly sameMonthLastYearPrice: number | null;
  readonly yearOverYearPercent: number | null;
  readonly averagePrice: number;
  readonly medianPrice: number;
  readonly minimumPrice: number;
  readonly minimumPeriod: string;
  readonly maximumPrice: number;
  readonly maximumPeriod: string;
  readonly rollingAverage3: number | null;
  readonly rollingAverage6: number | null;
  readonly rollingAverage12: number | null;
  readonly percentileRank: number;
  readonly threeMonthTrend: TrendDirection;
  readonly threeMonthSlopePercentPerMonth: number | null;
}

export type VolatilityClass = 'Low' | 'Moderate' | 'High' | 'VeryHigh';

export interface VolatilityResult {
  readonly hasResult: boolean;
  readonly observationCount: number;
  readonly returnCount: number;
  readonly requiredObservations: number;
  readonly monthlyReturnStdDevPercent: number | null;
  readonly meanAbsoluteMonthlyChangePercent: number | null;
  readonly largestMonthlyIncreasePercent: number | null;
  readonly largestMonthlyDecreasePercent: number | null;
  readonly class: VolatilityClass | null;
}

export interface SeasonalMonth {
  readonly month: number;
  readonly monthName: string;
  readonly index: number;
  readonly observationCount: number;
  readonly yearCount: number;
}

export interface SeasonalityResult {
  readonly hasResult: boolean;
  readonly observationCount: number;
  readonly requiredObservations: number;
  readonly qualifyingYears: number;
  readonly ratioCount: number;
  readonly months: readonly SeasonalMonth[];
  readonly peakMonth: number | null;
  readonly troughMonth: number | null;
  readonly strengthIndexPoints: number | null;
}

export type AnomalySeverity = 'Moderate' | 'High' | 'Severe';

export interface PriceAnomaly {
  readonly period: string;
  readonly previousPrice: number;
  readonly price: number;
  readonly changePercent: number;
  readonly modifiedZScore: number;
  readonly severity: AnomalySeverity;
  readonly isIqrOutlier: boolean;
}

export interface AnomalyResult {
  readonly hasResult: boolean;
  readonly observationCount: number;
  readonly returnCount: number;
  readonly requiredObservations: number;
  readonly medianChangePercent: number | null;
  readonly medianAbsoluteDeviation: number | null;
  readonly usedStandardDeviationFallback: boolean;
  readonly anomalies: readonly PriceAnomaly[];
}

export type PressureClassification = 'Declining' | 'Stable' | 'ModerateUpward' | 'StrongUpward';

export interface PressureComponent {
  readonly key: string;
  readonly label: string;
  readonly explanation: string;
  readonly rawValue: number | null;
  readonly rawUnit: string;
  readonly normalized: number | null;
  readonly weight: number;
  readonly isAvailable: boolean;
}

export interface PricePressureResult {
  readonly hasResult: boolean;
  readonly observationCount: number;
  readonly requiredObservations: number;
  readonly score: number | null;
  readonly classification: PressureClassification | null;
  readonly components: readonly PressureComponent[];
  readonly unavailableComponents: readonly string[];
}

export interface ForecastPoint {
  readonly period: string;
  readonly projected: number;
  readonly lowerBound: number | null;
  readonly upperBound: number | null;
}

export interface MethodAccuracy {
  readonly method: string;
  readonly methodName: string;
  readonly evaluatedOrigins: number;
  readonly meanAbsoluteError: number | null;
  readonly rootMeanSquaredError: number | null;
  readonly meanAbsolutePercentageError: number | null;
  readonly isSelected: boolean;
}

export interface ForecastResult {
  readonly hasResult: boolean;
  readonly observationCount: number;
  readonly requiredObservations: number;
  readonly horizon: number;
  readonly selectedMethod: string | null;
  readonly selectedMethodName: string | null;
  readonly residualStandardDeviation: number | null;
  readonly points: readonly ForecastPoint[];
  readonly accuracy: readonly MethodAccuracy[];
}

export type InsightSeverity = 'Info' | 'Watch' | 'Alert';

export interface Insight {
  readonly code: string;
  readonly severity: InsightSeverity;
  readonly title: string;
  readonly detail: string;
  readonly evidence: Readonly<Record<string, string>>;
}

export interface BenchmarkPoint {
  readonly period: string;
  readonly price: number;
}

/**
 * The published provincial series a municipal series is read against.
 *
 * Never a substitute for municipal data — the gap between the two is itself the finding.
 */
export interface BenchmarkComparison {
  readonly hasResult: boolean;
  readonly source: string;
  readonly geography: string;
  readonly psaLabel: string | null;
  readonly observationCount: number;
  readonly latestPeriod: string | null;
  readonly latestPrice: number | null;
  readonly priceAtLocalLatestPeriod: number | null;
  readonly deviationPercent: number | null;
  readonly points: readonly BenchmarkPoint[];
  readonly unavailable: string | null;
}

export interface AnalyticsSummary {
  readonly series: SeriesContext;
  readonly trend: TrendStatistics;
  readonly volatility: VolatilityResult;
  readonly seasonality: SeasonalityResult;
  readonly anomalies: AnomalyResult;
  readonly pressure: PricePressureResult;
  readonly forecast: ForecastResult;
  readonly benchmark: BenchmarkComparison;
  readonly insights: readonly Insight[];
  readonly points: readonly PricePoint[];
}
