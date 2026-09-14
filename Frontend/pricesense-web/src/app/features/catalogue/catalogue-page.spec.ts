import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { Commodity } from '@core/reference/reference-store';
import { CataloguePage } from './catalogue-page';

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

const catalogue: readonly Commodity[] = [
  commodity({ id: 1, code: 'VEG_TOMATO', name: 'Tomato', category: 'Vegetables' }),
  commodity({
    id: 2,
    code: 'VEG_AMPALAYA',
    name: 'Bitter Gourd, Fruit',
    localName: 'Ampalaya',
    category: 'Vegetables',
  }),
  commodity({
    id: 3,
    code: 'FSH_TILAPIA',
    name: 'Tilapia, Medium',
    localName: 'Tilapia',
    category: 'Fish',
    tier: 'NationalListOnly',
    psaLabel: 'FRESH FISH, TILAPIA, MEDIUM, 1 KG',
  }),
  commodity({
    id: 4,
    code: 'CND_SUGAR_REFINED',
    name: 'Sugar, Refined',
    category: 'Condiments',
    tier: 'RegulatoryReference',
    psaLabel: null,
  }),
];

describe('CataloguePage', () => {
  let fixture: ComponentFixture<CataloguePage>;
  let page: CataloguePage;
  let http: HttpTestingController;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });

    fixture = TestBed.createComponent(CataloguePage);
    page = fixture.componentInstance;
    http = TestBed.inject(HttpTestingController);

    // The component loads reference data in its constructor.
    http.expectOne('/api/municipalities').flush([]);
    http.expectOne('/api/commodities').flush(catalogue);
    // The shell requests dataset provenance through the same store, so the call must be satisfied.
    http.expectOne('/api/dataset/status').flush(null);

    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  /** Reaches the protected members the template binds to. */
  function internals() {
    return page as unknown as {
      search: { set: (value: string) => void };
      tierFilter: { set: (value: 'all' | 'benchmarked') => void };
      groups: () => readonly { category: string; commodities: readonly Commodity[] }[];
      matchCount: () => number;
      unitSummary: () => string;
      tierLabel: (tier: Commodity['tier']) => string;
      tierBadge: (tier: Commodity['tier']) => string;
    };
  }

  it('groups everything when unfiltered', () => {
    const api = internals();

    expect(api.matchCount()).toBe(4);
    expect(api.groups().map((group) => group.category)).toEqual([
      'Vegetables',
      'Fish',
      'Condiments',
    ]);
  });

  it('matches on the official description', () => {
    const api = internals();
    api.search.set('tomato');

    expect(api.matchCount()).toBe(1);
    expect(api.groups()[0].commodities[0].code).toBe('VEG_TOMATO');
  });

  it('matches on the local name', () => {
    // A market officer knows "Ampalaya", not "Bitter Gourd, Fruit".
    const api = internals();
    api.search.set('ampalaya');

    expect(api.matchCount()).toBe(1);
    expect(api.groups()[0].commodities[0].code).toBe('VEG_AMPALAYA');
  });

  it('matches on the code', () => {
    // Whoever fills a collection sheet is looking at codes.
    const api = internals();
    api.search.set('FSH_');

    expect(api.matchCount()).toBe(1);
    expect(api.groups()[0].commodities[0].name).toBe('Tilapia, Medium');
  });

  it('ignores case and surrounding whitespace', () => {
    const api = internals();
    api.search.set('  TOMATO  ');

    expect(api.matchCount()).toBe(1);
  });

  it('drops groups left empty by a filter rather than showing a gap', () => {
    const api = internals();
    api.search.set('tomato');

    expect(api.groups().length).toBe(1);
    expect(api.groups()[0].category).toBe('Vegetables');
  });

  it('filters to commodities with a provincial benchmark', () => {
    const api = internals();
    api.tierFilter.set('benchmarked');

    expect(api.matchCount()).toBe(2);
    expect(
      api
        .groups()
        .flatMap((group) => group.commodities)
        .every((item) => item.tier === 'ProvincialBenchmark'),
    ).toBe(true);
  });

  it('combines the search term and the benchmark filter', () => {
    const api = internals();
    api.search.set('tilapia');
    api.tierFilter.set('benchmarked');

    // Tilapia matches the term but has no provincial benchmark.
    expect(api.matchCount()).toBe(0);
  });

  it('summarises the units actually in use', () => {
    expect(internals().unitSummary()).toBe('kg');
  });

  it('labels each tier so the badge never overstates what exists', () => {
    const api = internals();

    expect(api.tierLabel('ProvincialBenchmark')).toBe('PSA benchmark');
    expect(api.tierLabel('NationalListOnly')).toBe('National list');
    expect(api.tierLabel('RegulatoryReference')).toBe('DTI reference');
  });

  it('gives only a benchmarked commodity the primary badge', () => {
    const api = internals();

    expect(api.tierBadge('ProvincialBenchmark')).toBe('ps-badge-primary');
    expect(api.tierBadge('NationalListOnly')).toBe('ps-badge-neutral');
    expect(api.tierBadge('RegulatoryReference')).toBe('ps-badge-neutral');
  });

  it('hides the add-commodity action from an unauthenticated visitor', () => {
    // Reads are public; the API rejects the write anyway, but showing a form nobody can submit is
    // a dead end.
    const element = fixture.nativeElement as HTMLElement;
    const labels = [...element.querySelectorAll('button')].map((button) => button.textContent ?? '');

    expect(labels.some((label) => label.includes('Add commodity'))).toBe(false);
  });
});
