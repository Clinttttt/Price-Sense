import {
  barColor,
  barLeft,
  barWidth,
  buildMonthlyRecord,
  monthKey,
  previousMonthKey,
  trendLabel,
} from './intelligence.logic';

describe('intelligence logic', () => {
  describe('previousMonthKey', () => {
    it('steps back one month', () => {
      expect(previousMonthKey('2026-04')).toBe('2026-03');
    });

    it('crosses a year boundary', () => {
      expect(previousMonthKey('2026-01')).toBe('2025-12');
    });

    it('pads a single-digit month', () => {
      expect(previousMonthKey('2026-10')).toBe('2026-09');
    });

    it('returns null for something it cannot read', () => {
      expect(previousMonthKey('not-a-month')).toBeNull();
      expect(previousMonthKey('2026-13')).toBeNull();
      expect(previousMonthKey('2026-00')).toBeNull();
    });
  });

  describe('monthKey', () => {
    it('takes the year and month from an ISO date', () => {
      expect(monthKey('2026-08-01')).toBe('2026-08');
    });
  });

  describe('buildMonthlyRecord', () => {
    // March is deliberately missing. The benchmark also has no March, and starts a month earlier
    // than the municipal series — so array positions do not line up.
    const points = [
      { period: '2026-01-01', price: 50 },
      { period: '2026-02-01', price: 51 },
      { period: '2026-04-01', price: 52 },
    ];

    const benchmark = [
      { period: '2025-12-01', price: 54 },
      { period: '2026-01-01', price: 55 },
      { period: '2026-02-01', price: 55.5 },
      { period: '2026-04-01', price: 56 },
    ];

    it('lists the newest month first', () => {
      expect(buildMonthlyRecord(points, benchmark).map((row) => row.period)).toEqual([
        '2026-04-01',
        '2026-02-01',
        '2026-01-01',
      ]);
    });

    it('computes the change against the immediately preceding calendar month', () => {
      const february = buildMonthlyRecord(points, benchmark).find(
        (row) => row.period === '2026-02-01',
      )!;

      // 50 -> 51 is +2%.
      expect(february.changePercent).toBeCloseTo(2, 6);
    });

    it('leaves the change blank across a gap rather than comparing over it', () => {
      // April must not be compared against February: that would report a two-month move as one
      // month's change, which is the exact mistake the backend rule exists to prevent.
      const april = buildMonthlyRecord(points, benchmark).find(
        (row) => row.period === '2026-04-01',
      )!;

      expect(april.changePercent).toBeNull();
    });

    it('leaves the change blank for the first month on record', () => {
      const january = buildMonthlyRecord(points, benchmark).find(
        (row) => row.period === '2026-01-01',
      )!;

      expect(january.changePercent).toBeNull();
    });

    it('aligns the benchmark by period, not by array position', () => {
      // The benchmark array starts a month earlier, so position-based alignment would attach
      // December's figure to January and shift everything after it.
      const rows = buildMonthlyRecord(points, benchmark);

      expect(rows.find((row) => row.period === '2026-01-01')!.benchmark).toBe(55);
      expect(rows.find((row) => row.period === '2026-02-01')!.benchmark).toBe(55.5);
      expect(rows.find((row) => row.period === '2026-04-01')!.benchmark).toBe(56);
    });

    it('computes the deviation against the same month only', () => {
      const january = buildMonthlyRecord(points, benchmark).find(
        (row) => row.period === '2026-01-01',
      )!;

      // 50 against 55 is -9.0909%.
      expect(january.deviationPercent).toBeCloseTo(-9.0909, 3);
    });

    it('leaves the benchmark and deviation blank where no provincial figure exists', () => {
      const rows = buildMonthlyRecord(points, [{ period: '2026-01-01', price: 55 }]);
      const april = rows.find((row) => row.period === '2026-04-01')!;

      expect(april.benchmark).toBeNull();
      expect(april.deviationPercent).toBeNull();
    });

    it('handles an empty benchmark without failing', () => {
      const rows = buildMonthlyRecord(points, []);

      expect(rows.length).toBe(3);
      expect(rows.every((row) => row.benchmark === null)).toBe(true);
    });

    it('returns nothing for an empty series', () => {
      expect(buildMonthlyRecord([], benchmark)).toEqual([]);
    });

    it('does not divide by a zero previous price', () => {
      const rows = buildMonthlyRecord(
        [
          { period: '2026-01-01', price: 0 },
          { period: '2026-02-01', price: 10 },
        ],
        [],
      );

      expect(rows.find((row) => row.period === '2026-02-01')!.changePercent).toBeNull();
    });

    it('handles a contiguous series with no gaps', () => {
      const rows = buildMonthlyRecord(
        [
          { period: '2026-01-01', price: 100 },
          { period: '2026-02-01', price: 110 },
          { period: '2026-03-01', price: 99 },
        ],
        [],
      );

      expect(rows.find((row) => row.period === '2026-02-01')!.changePercent).toBeCloseTo(10, 6);
      expect(rows.find((row) => row.period === '2026-03-01')!.changePercent).toBeCloseTo(-10, 6);
    });
  });

  describe('pressure rubric bars', () => {
    it('grows right from the centre for a positive contribution', () => {
      expect(barLeft(0.5)).toBe(50);
      expect(barWidth(0.5)).toBe(25);
    });

    it('grows left from the centre for a negative contribution', () => {
      expect(barLeft(-0.5)).toBe(25);
      expect(barWidth(-0.5)).toBe(25);
    });

    it('renders nothing at zero', () => {
      expect(barWidth(0)).toBe(0);
    });

    it('fills half the track at full scale', () => {
      expect(barWidth(1)).toBe(50);
      expect(barLeft(-1)).toBe(0);
    });

    it('uses accent upward and primary downward, never a rise or fall colour', () => {
      // Rise and fall are reserved for numeric direction only, never for chrome.
      expect(barColor(0.4)).toBe('var(--color-accent)');
      expect(barColor(-0.4)).toBe('var(--color-primary)');
      expect(barColor(0.4)).not.toContain('rise');
      expect(barColor(-0.4)).not.toContain('fall');
    });
  });

  describe('trendLabel', () => {
    it('describes an unmet gate in words rather than showing the enum name', () => {
      expect(trendLabel('Unknown')).toBe('Not enough data');
    });

    it('passes a real direction through', () => {
      expect(trendLabel('Upward')).toBe('Upward');
      expect(trendLabel('Flat')).toBe('Flat');
    });
  });
});
