import { CommodityMovement, RecentAnomaly, VolatileCommodity } from '@core/analytics/overview.model';
import { CoverageRow } from './coverage.model';
import {
  coverageTone,
  incompleteMunicipalities,
  isProminentSeverity,
  largestIncrease,
  mostVolatile,
  severeAnomalyCount,
} from './dashboard.logic';

function movement(overrides: Partial<CommodityMovement> = {}): CommodityMovement {
  return {
    commodityId: 1,
    commodityName: 'Well-Milled Rice',
    unit: 'kg',
    changePercent: 4.2,
    municipalitiesMeasured: 5,
    ...overrides,
  };
}

function volatile(overrides: Partial<VolatileCommodity> = {}): VolatileCommodity {
  return {
    commodityId: 1,
    commodityName: 'Galunggong',
    volatilityPercent: 12.4,
    volatilityClass: 'High',
    ...overrides,
  };
}

function anomaly(severity: string): RecentAnomaly {
  return {
    commodityId: 1,
    commodityName: 'Onion',
    municipalityId: 2,
    municipalityName: 'Cantilan',
    period: '2026-08-01',
    previousPrice: 90,
    price: 118,
    changePercent: 31.1,
    severity,
  };
}

function coverageRow(overrides: Partial<CoverageRow> = {}): CoverageRow {
  const reported = overrides.reported ?? 58;
  const monitored = overrides.monitored ?? 58;

  return {
    municipalityId: 1,
    municipalityName: 'Carrascal',
    municipalitySlug: 'carrascal',
    cells: [],
    reported,
    monitored,
    completenessPercent: Math.round((reported / monitored) * 100),
    ...overrides,
  };
}

describe('largestIncrease', () => {
  it('takes the first movement, trusting the ranking the API already applied', () => {
    // Re-sorting here would let the headline disagree with the table beneath it.
    const top = largestIncrease([movement({ changePercent: 8 }), movement({ changePercent: 31 })]);

    expect(top?.changePercent).toBe(8);
  });

  it('returns null when the largest movement is a fall', () => {
    // Labelling a decline as the "largest increase" would be simply wrong.
    expect(largestIncrease([movement({ changePercent: -3 })])).toBeNull();
  });

  it('returns null when nothing moved at all', () => {
    expect(largestIncrease([movement({ changePercent: 0 })])).toBeNull();
    expect(largestIncrease([])).toBeNull();
  });
});

describe('mostVolatile', () => {
  it('takes the first entry', () => {
    expect(mostVolatile([volatile({ volatilityPercent: 12.4 })])?.volatilityPercent).toBe(12.4);
  });

  it('returns null when there is nothing to rank', () => {
    expect(mostVolatile([])).toBeNull();
  });
});

describe('severeAnomalyCount', () => {
  it('counts only the two highest bands', () => {
    const count = severeAnomalyCount([
      anomaly('Severe'),
      anomaly('High'),
      anomaly('Moderate'),
      anomaly('Moderate'),
    ]);

    expect(count).toBe(2);
  });

  it('is zero when nothing reached the higher bands', () => {
    expect(severeAnomalyCount([anomaly('Moderate')])).toBe(0);
    expect(severeAnomalyCount([])).toBe(0);
  });

  it('agrees with the badge rule, so the count and the emphasis cannot diverge', () => {
    for (const severity of ['Severe', 'High']) {
      expect(isProminentSeverity(severity)).toBe(true);
      expect(severeAnomalyCount([anomaly(severity)])).toBe(1);
    }

    for (const severity of ['Moderate', 'Low', '']) {
      expect(isProminentSeverity(severity)).toBe(false);
      expect(severeAnomalyCount([anomaly(severity)])).toBe(0);
    }
  });
});

describe('coverageTone', () => {
  it('distinguishes complete, partial and absent', () => {
    expect(coverageTone(100)).toContain('primary');
    expect(coverageTone(50)).toContain('ink-700');
    expect(coverageTone(0)).toContain('ink-400');
  });

  it('treats anything above complete as complete rather than falling through', () => {
    // Should not be reachable, but a duplicated row must not render as partial coverage.
    expect(coverageTone(120)).toBe(coverageTone(100));
  });

  it('uses only project tokens, never a Tailwind default colour', () => {
    for (const percent of [0, 1, 50, 99, 100]) {
      expect(coverageTone(percent)).not.toMatch(
        /\b(blue|red|green|gray|slate|amber|emerald|teal)-\d{2,3}\b/,
      );
    }
  });
});

describe('incompleteMunicipalities', () => {
  it('names only the municipalities with a gap, worst first', () => {
    const rows = incompleteMunicipalities([
      coverageRow({ municipalityName: 'Carrascal', reported: 58, monitored: 58 }),
      coverageRow({ municipalityName: 'Cantilan', reported: 50, monitored: 58 }),
      coverageRow({ municipalityName: 'Madrid', reported: 20, monitored: 58 }),
    ]);

    expect(rows.map((row) => row.municipalityName)).toEqual(['Madrid', 'Cantilan']);
  });

  it('is empty when every municipality reported everything', () => {
    expect(incompleteMunicipalities([coverageRow()])).toEqual([]);
  });

  it('does not mutate the array it was given', () => {
    const original = [
      coverageRow({ municipalityName: 'Cantilan', reported: 50, monitored: 58 }),
      coverageRow({ municipalityName: 'Madrid', reported: 20, monitored: 58 }),
    ];
    const names = original.map((row) => row.municipalityName);

    incompleteMunicipalities(original);

    expect(original.map((row) => row.municipalityName)).toEqual(names);
  });
});
