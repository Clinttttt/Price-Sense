import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export interface Municipality {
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
  readonly observationCount: number;
  readonly earliestPeriod: string | null;
  readonly latestPeriod: string | null;
}

/**
 * How much official backing a commodity's figures have.
 *
 * `ProvincialBenchmark` means the PSA Retail Price Survey publishes a Surigao del Sur series for it,
 * so a locally collected figure can be checked against a published one. The other two mean no such
 * benchmark exists, and the UI must not imply otherwise.
 */
export type MonitoringTier = 'ProvincialBenchmark' | 'NationalListOnly' | 'RegulatoryReference';

export interface Commodity {
  readonly id: number;
  readonly code: string;
  readonly name: string;
  readonly localName: string | null;
  readonly category: string;
  readonly defaultUnit: string;
  readonly tier: MonitoringTier;
  readonly note: string | null;
  readonly psaLabel: string | null;
  readonly isActive: boolean;
  readonly observationCount: number;
  readonly earliestPeriod: string | null;
  readonly latestPeriod: string | null;
}

/**
 * What kind of municipal price records the platform is currently serving.
 *
 * Computed by the API from the provenance of the imports that own the observations, never configured.
 * `DemonstrationOnly` must remain visible in the interface: a screenshot of a generated price is
 * indistinguishable from a real one unless the interface says which it is.
 */
export type LocalDataKind = 'Empty' | 'DemonstrationOnly' | 'Mixed' | 'Authorized';

export interface DatasetStatus {
  readonly localDataKind: LocalDataKind;
  readonly municipalObservations: number;
  readonly demonstrationObservations: number;
  readonly authorizedObservations: number;
  readonly earliestLocalPeriod: string | null;
  readonly latestLocalPeriod: string | null;
  readonly municipalitiesReportingLatest: number;
  readonly municipalitiesTotal: number;
  readonly latestBenchmarkPeriod: string | null;
  readonly lastImportedAt: string | null;
}

export interface CommodityGroup {
  readonly category: string;
  readonly label: string;
  readonly commodities: readonly Commodity[];
}

/**
 * Display labels for the PSA / DA commodity groupings.
 *
 * The enum names are compact for the wire; these are what a market officer would call them.
 */
const CATEGORY_LABELS: Readonly<Record<string, string>> = {
  Rice: 'Rice',
  Corn: 'Corn',
  Rootcrops: 'Root crops',
  Legumes: 'Beans and legumes',
  Condiments: 'Condiments and spices',
  Vegetables: 'Vegetables',
  Fruits: 'Fruits',
  CommercialCrops: 'Commercial crops',
  Meat: 'Livestock',
  Poultry: 'Poultry',
  Eggs: 'Eggs',
  Fish: 'Fish and seafood',
  Other: 'Other',
};

/**
 * Commodities and municipalities, loaded once and shared.
 *
 * In `core/` rather than a feature because four features need the same two lists,
 * and features must not import each other. Loading it once also means the selector
 * dropdowns do not flicker when moving between pages.
 */
@Injectable({ providedIn: 'root' })
export class ReferenceStore {
  private readonly http = inject(HttpClient);

  private readonly municipalitiesSignal = signal<readonly Municipality[]>([]);
  private readonly commoditiesSignal = signal<readonly Commodity[]>([]);
  private readonly datasetStatusSignal = signal<DatasetStatus | null>(null);
  private readonly loadingSignal = signal(false);
  private readonly errorSignal = signal<string | null>(null);

  private loaded = false;

  readonly municipalities = computed(() => this.municipalitiesSignal());
  readonly commodities = computed(() => this.commoditiesSignal());
  readonly datasetStatus = computed(() => this.datasetStatusSignal());
  readonly isLoading = computed(() => this.loadingSignal());
  readonly error = computed(() => this.errorSignal());
  readonly isReady = computed(
    () => this.commoditiesSignal().length > 0 && this.municipalitiesSignal().length > 0,
  );

  /** Only the commodities that actually have observations can be charted. */
  readonly selectableCommodities = computed(() =>
    this.commoditiesSignal().filter((commodity) => commodity.observationCount > 0),
  );

  /**
   * Commodities grouped by category, preserving the server's curated order.
   *
   * Grouping happens here rather than in each page because three views need the same grouping, and
   * a flat 58-item dropdown is genuinely hard to use in a market.
   */
  readonly byCategory = computed<readonly CommodityGroup[]>(() => {
    const groups = new Map<string, Commodity[]>();

    for (const commodity of this.commoditiesSignal()) {
      const existing = groups.get(commodity.category);

      if (existing) {
        existing.push(commodity);
      } else {
        groups.set(commodity.category, [commodity]);
      }
    }

    return [...groups.entries()].map(([category, commodities]) => ({
      category,
      label: CATEGORY_LABELS[category] ?? category,
      commodities,
    }));
  });

  /** How many commodities carry a real PSA provincial benchmark. */
  readonly benchmarkedCount = computed(
    () =>
      this.commoditiesSignal().filter((commodity) => commodity.tier === 'ProvincialBenchmark')
        .length,
  );

  async load(force = false): Promise<void> {
    if (this.loaded && !force) {
      return;
    }

    this.loadingSignal.set(true);
    this.errorSignal.set(null);

    try {
      const [municipalities, commodities, datasetStatus] = await Promise.all([
        firstValueFrom(this.http.get<Municipality[]>('/api/municipalities')),
        firstValueFrom(this.http.get<Commodity[]>('/api/commodities')),
        firstValueFrom(this.http.get<DatasetStatus>('/api/dataset/status')),
      ]);

      this.municipalitiesSignal.set(municipalities);
      this.commoditiesSignal.set(commodities);
      this.datasetStatusSignal.set(datasetStatus);
      this.loaded = true;
    } catch {
      this.errorSignal.set('Could not load commodities and municipalities.');
    } finally {
      this.loadingSignal.set(false);
    }
  }

  commodityName(id: number | null): string {
    return this.commoditiesSignal().find((item) => item.id === id)?.name ?? '—';
  }

  municipalityName(id: number | null): string {
    return this.municipalitiesSignal().find((item) => item.id === id)?.name ?? '—';
  }
}
