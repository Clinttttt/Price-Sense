import {
  comparableRows,
  describeStanding,
  deviationClass,
  formatDeviation,
  widestSpreads,
} from './comparison.logic';
import { PriceMatrixMunicipality, PriceMatrixRow } from './price-matrix.model';

function row(overrides: Partial<PriceMatrixRow> = {}): PriceMatrixRow {
  return {
    commodityId: 1,
    commodityName: 'Well-Milled Rice',
    category: 'Rice',
    unit: 'kg',
    averagePrice: 55.34,
    municipalitiesReporting: 5,
    spreadPercent: 12.6,
    cells: [],
    ...overrides,
  };
}

function standing(overrides: Partial<PriceMatrixMunicipality> = {}): PriceMatrixMunicipality {
  return {
    municipalityId: 2,
    name: 'Cantilan',
    slug: 'cantilan',
    cheapestCount: 5,
    dearestCount: 18,
    averageDeviationPercent: 5.4,
    ...overrides,
  };
}

describe('comparableRows', () => {
  it('drops commodities only one municipality reported', () => {
    // One town is not a comparison: it would deviate 0% from an average consisting of itself.
    const rows = comparableRows([
      row({ commodityId: 1, municipalitiesReporting: 1 }),
      row({ commodityId: 2, municipalitiesReporting: 2 }),
    ]);

    expect(rows.map((item) => item.commodityId)).toEqual([2]);
  });

  it('keeps a commodity two municipalities reported', () => {
    expect(comparableRows([row({ municipalitiesReporting: 2 })]).length).toBe(1);
  });
});

describe('deviationClass', () => {
  it('marks direction with the rise and fall tokens', () => {
    expect(deviationClass(4)).toContain('text-rise');
    expect(deviationClass(-4)).toContain('text-fall');
  });

  it('treats exactly average as neither up nor down', () => {
    expect(deviationClass(0)).toBe('text-ink-500');
  });

  it('emphasises outliers by weight rather than by another colour', () => {
    // Magnitude and direction stay separate signals, so neither has to carry both meanings.
    expect(deviationClass(12)).toContain('font-semibold');
    expect(deviationClass(-12)).toContain('font-semibold');
    expect(deviationClass(9.9)).not.toContain('font-semibold');
  });

  it('renders a missing figure as muted rather than as a direction', () => {
    // A municipality that reported nothing has no direction to show.
    expect(deviationClass(null)).toBe('text-ink-300');
    expect(deviationClass(null)).not.toContain('rise');
    expect(deviationClass(null)).not.toContain('fall');
  });

  it('never puts rise or fall on a background', () => {
    // The design rule is that these two colours touch numbers only, never chrome.
    for (const value of [5, -5, 0, 40, null]) {
      expect(deviationClass(value)).not.toMatch(/\b(bg|border)-(rise|fall)\b/);
    }
  });
});

describe('formatDeviation', () => {
  it('always carries an explicit sign, so colour is never the only cue', () => {
    expect(formatDeviation(4.25)).toBe('+4.3%');
    expect(formatDeviation(-4.25)).toBe('-4.3%');
  });

  it('shows an em dash where nothing was reported', () => {
    // Not 0.0%, which would claim the municipality matched the average.
    expect(formatDeviation(null)).toBe('—');
  });

  it('shows a plain zero without a sign', () => {
    expect(formatDeviation(0)).toBe('0.0%');
  });
});

describe('describeStanding', () => {
  it('says which side of the average a municipality sits on', () => {
    expect(describeStanding(standing({ averageDeviationPercent: 5.4 }))).toContain('5.4% above');
    expect(describeStanding(standing({ averageDeviationPercent: -4 }))).toContain('4.0% below');
  });

  it('reports a town level with the average without a direction', () => {
    expect(describeStanding(standing({ averageDeviationPercent: 0 }))).toContain('level with');
  });

  it('says nothing about position when the municipality reported no prices', () => {
    const sentence = describeStanding(standing({ averageDeviationPercent: null }));

    expect(sentence).toBe('Cantilan reported no prices for this month.');
    expect(sentence).not.toContain('above');
    expect(sentence).not.toContain('below');
  });

  it('includes both standings counts', () => {
    const sentence = describeStanding(standing({ cheapestCount: 18, dearestCount: 7 }));

    expect(sentence).toContain('cheapest on 18');
    expect(sentence).toContain('dearest on 7');
  });
});

describe('widestSpreads', () => {
  it('ranks by spread, widest first', () => {
    const rows = widestSpreads(
      [
        row({ commodityId: 1, spreadPercent: 5 }),
        row({ commodityId: 2, spreadPercent: 63 }),
        row({ commodityId: 3, spreadPercent: 20 }),
      ],
      2,
    );

    expect(rows.map((item) => item.commodityId)).toEqual([2, 3]);
  });

  it('excludes commodities that only one municipality reported', () => {
    // A single quote has a spread of zero, but it is absence rather than agreement.
    const rows = widestSpreads(
      [row({ commodityId: 1, municipalitiesReporting: 1, spreadPercent: 99 })],
      3,
    );

    expect(rows).toEqual([]);
  });

  it('does not mutate the array it was given', () => {
    const original = [row({ commodityId: 1, spreadPercent: 5 }), row({ commodityId: 2, spreadPercent: 63 })];

    widestSpreads(original, 2);

    expect(original.map((item) => item.commodityId)).toEqual([1, 2]);
  });

  it('handles a request for nothing', () => {
    expect(widestSpreads([row()], 0)).toEqual([]);
    expect(widestSpreads([row()], -1)).toEqual([]);
  });
});
