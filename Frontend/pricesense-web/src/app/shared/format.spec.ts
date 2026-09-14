import {
  directionOf,
  formatMoney,
  formatNumber,
  formatPercent,
  formatPeriod,
  humanizeEnum,
} from './format';

describe('format', () => {
  describe('formatPeriod', () => {
    it('renders a month and year from an ISO date', () => {
      expect(formatPeriod('2026-08-01')).toBe('Aug 2026');
    });

    it('returns a dash for a missing period rather than an empty cell', () => {
      expect(formatPeriod(null)).toBe('—');
      expect(formatPeriod(undefined)).toBe('—');
    });

    it('returns a dash for an unparseable value instead of Invalid Date', () => {
      expect(formatPeriod('not-a-date')).toBe('—');
    });
  });

  describe('formatMoney', () => {
    it('prefixes the peso sign and always shows two decimals', () => {
      // Fixed decimals matter: varying precision misaligns a column of prices.
      expect(formatMoney(58.2)).toBe('\u20B158.20');
      expect(formatMoney(1234.5)).toBe('\u20B11,234.50');
    });

    it('returns a dash for a null value', () => {
      expect(formatMoney(null)).toBe('—');
    });
  });

  describe('formatPercent', () => {
    it('always shows the sign so direction never depends on colour', () => {
      expect(formatPercent(6.8)).toBe('+6.8%');
      expect(formatPercent(-6.8)).toBe('-6.8%');
    });

    it('does not sign zero', () => {
      expect(formatPercent(0)).toBe('0.0%');
    });

    it('returns a dash for a null value', () => {
      expect(formatPercent(null)).toBe('—');
    });
  });

  describe('directionOf', () => {
    it('treats a value inside the dead-band as flat', () => {
      // Without a dead-band, a rounding-scale change is drawn as a real movement.
      expect(directionOf(0.02)).toBe('flat');
      expect(directionOf(-0.02)).toBe('flat');
    });

    it('classifies movement outside the dead-band', () => {
      expect(directionOf(1.5)).toBe('rise');
      expect(directionOf(-1.5)).toBe('fall');
    });

    it('treats a missing value as flat rather than throwing', () => {
      expect(directionOf(null)).toBe('flat');
    });
  });

  describe('humanizeEnum', () => {
    it('splits a PascalCase name for display', () => {
      expect(humanizeEnum('VeryHigh')).toBe('Very High');
      expect(humanizeEnum('StrongUpward')).toBe('Strong Upward');
    });

    it('leaves a single word unchanged', () => {
      expect(humanizeEnum('Low')).toBe('Low');
    });
  });

  describe('formatNumber', () => {
    it('groups thousands', () => {
      expect(formatNumber(8840)).toBe('8,840');
    });
  });
});
