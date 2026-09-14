import { CsvColumn, slugify, toCsv } from './csv-export';

interface Row {
  readonly name: string;
  readonly price: number | null;
}

const columns: readonly CsvColumn<Row>[] = [
  { header: 'Name', value: (row) => row.name },
  { header: 'Price', value: (row) => row.price },
];

describe('csv-export', () => {
  describe('toCsv', () => {
    it('writes a header row followed by the data', () => {
      const csv = toCsv([{ name: 'Tomato', price: 60 }], columns);

      expect(csv).toBe('Name,Price\r\nTomato,60\r\n');
    });

    it('writes only the header for an empty set rather than an empty file', () => {
      // An empty file looks like a failed export; a header alone is unambiguous.
      expect(toCsv([], columns)).toBe('Name,Price\r\n');
    });

    it('quotes a field containing a comma', () => {
      // Official commodity descriptions are full of commas, so this is the common case, not an edge.
      const csv = toCsv([{ name: 'Rice, Well-Milled', price: 47.5 }], columns);

      expect(csv).toBe('Name,Price\r\n"Rice, Well-Milled",47.5\r\n');
    });

    it('doubles an embedded quote', () => {
      const csv = toCsv([{ name: 'Squash 12"', price: 35 }], columns);

      expect(csv).toBe('Name,Price\r\n"Squash 12""",35\r\n');
    });

    it('quotes a field containing a newline', () => {
      const csv = toCsv([{ name: 'Line one\nLine two', price: 1 }], columns);

      expect(csv).toBe('Name,Price\r\n"Line one\nLine two",1\r\n');
    });

    it('renders null and undefined as empty rather than the words', () => {
      // "null" in a price column would be read as text by a spreadsheet and break the column type.
      const csv = toCsv([{ name: 'Tilapia', price: null }], columns);

      expect(csv).toBe('Name,Price\r\nTilapia,\r\n');
    });

    it('does not quote a field that needs no quoting', () => {
      // Over-quoting is valid CSV but harder to read and diff.
      expect(toCsv([{ name: 'Okra', price: 48 }], columns)).not.toContain('"');
    });

    it('ends with a trailing newline so the last row is not dropped', () => {
      expect(toCsv([{ name: 'Okra', price: 48 }], columns).endsWith('\r\n')).toBe(true);
    });
  });

  describe('slugify', () => {
    it('lowercases and hyphenates', () => {
      expect(slugify('Rice, Well-Milled')).toBe('rice-well-milled');
    });

    it('strips leading and trailing separators', () => {
      expect(slugify('  Squash!  ')).toBe('squash');
    });

    it('collapses runs of punctuation into one hyphen', () => {
      expect(slugify('Onion, Red Creole (Bermuda Red)')).toBe('onion-red-creole-bermuda-red');
    });

    it('caps the length so a file name stays valid', () => {
      expect(slugify('a'.repeat(200)).length).toBeLessThanOrEqual(60);
    });
  });
});
