import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Commodity, DatasetStatus, Municipality, ReferenceStore } from './reference-store';

function commodity(overrides: Partial<Commodity> = {}): Commodity {
  return {
    id: 1,
    code: 'VEG_TOMATO',
    name: 'Tomato',
    localName: null,
    category: 'Vegetables',
    defaultUnit: 'kg',
    tier: 'ProvincialBenchmark',
    note: null,
    psaLabel: 'TOMATO, 1 KG',
    isActive: true,
    observationCount: 68,
    earliestPeriod: '2021-01-01',
    latestPeriod: '2026-08-01',
    ...overrides,
  };
}

function municipality(overrides: Partial<Municipality> = {}): Municipality {
  return {
    id: 2,
    code: 'CTL',
    name: 'Cantilan',
    slug: 'cantilan',
    psgcCode: '1606805000',
    population: 34_233,
    households: 8_115,
    landAreaSqKm: 240.1,
    populationDensity: 142.6,
    barangays: 17,
    incomeClass: '1st',
    povertyIncidencePercent: 12.31,
    povertyIncidenceLower90: 10.28,
    povertyIncidenceUpper90: 14.34,
    coastalWaters: 'Philippine Sea',
    economicProfile: null,
    observationCount: 3_944,
    earliestPeriod: '2021-01-01',
    latestPeriod: '2026-08-01',
    ...overrides,
  };
}

function datasetStatus(overrides: Partial<DatasetStatus> = {}): DatasetStatus {
  return {
    localDataKind: 'DemonstrationOnly',
    municipalObservations: 19_720,
    demonstrationObservations: 19_720,
    authorizedObservations: 0,
    earliestLocalPeriod: '2021-01-01',
    latestLocalPeriod: '2026-08-01',
    municipalitiesReportingLatest: 5,
    municipalitiesTotal: 5,
    latestBenchmarkPeriod: '2026-08-01',
    lastImportedAt: '2026-09-13T16:37:48Z',
    ...overrides,
  };
}

describe('ReferenceStore', () => {
  let store: ReferenceStore;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    store = TestBed.inject(ReferenceStore);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function load(
    commodities: readonly Commodity[],
    municipalities: readonly Municipality[] = [municipality()],
  ): Promise<void> {
    const promise = store.load(true);

    http.expectOne('/api/municipalities').flush(municipalities);
    http.expectOne('/api/commodities').flush(commodities);
    http.expectOne('/api/dataset/status').flush(datasetStatus());

    await promise;
  }

  it('starts empty and not ready', () => {
    expect(store.commodities()).toEqual([]);
    expect(store.isReady()).toBe(false);
  });

  describe('dataset status', () => {
    it('is null before anything is loaded, so the shell shows no claim', () => {
      // Asserting "authorized" or "demonstration" before the answer is known would be a guess.
      expect(store.datasetStatus()).toBeNull();
    });

    it('reports the provenance the API computed', async () => {
      await load([commodity()]);

      expect(store.datasetStatus()?.localDataKind).toBe('DemonstrationOnly');
      expect(store.datasetStatus()?.demonstrationObservations).toBe(19_720);
      expect(store.datasetStatus()?.authorizedObservations).toBe(0);
    });

    it('carries an authorized status through unchanged', async () => {
      // The store must not interpret or soften the kind; it is the API's computation to make.
      const promise = store.load(true);

      http.expectOne('/api/municipalities').flush([municipality()]);
      http.expectOne('/api/commodities').flush([commodity()]);
      http.expectOne('/api/dataset/status').flush(
        datasetStatus({
          localDataKind: 'Authorized',
          demonstrationObservations: 0,
          authorizedObservations: 240,
        }),
      );

      await promise;

      expect(store.datasetStatus()?.localDataKind).toBe('Authorized');
      expect(store.datasetStatus()?.demonstrationObservations).toBe(0);
    });
  });

  it('loads both lists and reports ready', async () => {
    await load([commodity()]);

    expect(store.commodities().length).toBe(1);
    expect(store.municipalities().length).toBe(1);
    expect(store.isReady()).toBe(true);
    expect(store.error()).toBeNull();
  });

  it('reports an error without throwing when a request fails', async () => {
    const promise = store.load(true);

    http.expectOne('/api/municipalities').error(new ProgressEvent('network'));
    http.expectOne('/api/commodities').flush([]);
    http.expectOne('/api/dataset/status').flush(datasetStatus());

    await promise;

    expect(store.error()).not.toBeNull();
    expect(store.isLoading()).toBe(false);
  });

  describe('byCategory', () => {
    it('groups commodities and preserves the order the server sent', async () => {
      await load([
        commodity({ id: 1, code: 'RICE_SPECIAL', name: 'Rice, Special', category: 'Rice' }),
        commodity({ id: 2, code: 'RICE_REGULAR', name: 'Rice, Regular-Milled', category: 'Rice' }),
        commodity({ id: 3, code: 'VEG_TOMATO', name: 'Tomato', category: 'Vegetables' }),
      ]);

      const groups = store.byCategory();

      expect(groups.map((group) => group.category)).toEqual(['Rice', 'Vegetables']);
      expect(groups[0].commodities.map((item) => item.name)).toEqual([
        'Rice, Special',
        'Rice, Regular-Milled',
      ]);
    });

    it('uses a readable label for a compound category name', async () => {
      // The wire value is compact; a market officer should not have to read "CommercialCrops".
      await load([commodity({ category: 'CommercialCrops' }), commodity({ id: 2, category: 'Rootcrops' })]);

      const labels = store.byCategory().map((group) => group.label);

      expect(labels).toContain('Commercial crops');
      expect(labels).toContain('Root crops');
    });

    it('falls back to the raw category when no label is defined', async () => {
      await load([commodity({ category: 'SomethingNew' })]);

      expect(store.byCategory()[0].label).toBe('SomethingNew');
    });
  });

  describe('selectableCommodities', () => {
    it('excludes commodities with no observations', async () => {
      // A commodity with no history cannot be charted, so offering it in a selector is a dead end.
      await load([
        commodity({ id: 1, observationCount: 68 }),
        commodity({ id: 2, code: 'VEG_UPO', name: 'Common Gourd', observationCount: 0 }),
      ]);

      expect(store.selectableCommodities().map((item) => item.id)).toEqual([1]);
    });
  });

  describe('benchmarkedCount', () => {
    it('counts only commodities with a provincial benchmark', async () => {
      await load([
        commodity({ id: 1, tier: 'ProvincialBenchmark' }),
        commodity({ id: 2, tier: 'NationalListOnly' }),
        commodity({ id: 3, tier: 'RegulatoryReference' }),
        commodity({ id: 4, tier: 'ProvincialBenchmark' }),
      ]);

      expect(store.benchmarkedCount()).toBe(2);
    });
  });

  describe('name lookups', () => {
    it('returns a dash for an unknown id rather than an empty string', async () => {
      await load([commodity({ id: 7, name: 'Tomato' })], [municipality({ id: 2, name: 'Cantilan' })]);

      expect(store.commodityName(7)).toBe('Tomato');
      expect(store.commodityName(999)).toBe('—');
      expect(store.municipalityName(2)).toBe('Cantilan');
      expect(store.municipalityName(999)).toBe('—');
    });
  });

  it('does not refetch on a second load unless forced', async () => {
    await load([commodity()]);

    // No expectOne here: a second request would fail http.verify() in afterEach.
    await store.load();

    expect(store.commodities().length).toBe(1);
  });
});
