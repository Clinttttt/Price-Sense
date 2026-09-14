import { NOT_SOURCED, SOURCE_GROUPS } from './sources.data';

/**
 * The source registry is a hand-maintained table of citations, and a broken one is worse than a
 * missing one: a dead link or an empty publisher undermines the credibility of every other entry on
 * the page. These tests keep it honest at build time.
 */
describe('source registry', () => {
  const allSources = SOURCE_GROUPS.flatMap((group) => group.sources);

  it('has groups, each with at least one source', () => {
    expect(SOURCE_GROUPS.length).toBeGreaterThan(0);
    expect(SOURCE_GROUPS.every((group) => group.sources.length > 0)).toBe(true);
  });

  it('gives every group a unique id', () => {
    const ids = SOURCE_GROUPS.map((group) => group.id);

    expect(new Set(ids).size).toBe(ids.length);
  });

  it('fills in every field on every source', () => {
    // An entry missing a publisher or a purpose is a citation nobody can act on.
    for (const source of allSources) {
      expect(source.title.trim().length).toBeGreaterThan(0);
      expect(source.publisher.trim().length).toBeGreaterThan(0);
      expect(source.usedFor.trim().length).toBeGreaterThan(0);
      expect(source.url.trim().length).toBeGreaterThan(0);
    }
  });

  it('uses absolute https or http URLs only', () => {
    for (const source of allSources) {
      expect(() => new URL(source.url)).not.toThrow();
      expect(['http:', 'https:']).toContain(new URL(source.url).protocol);
    }
  });

  it('cites each URL only once', () => {
    // The same document appearing twice reads as padding.
    const urls = allSources.map((source) => source.url);

    expect(new Set(urls).size).toBe(urls.length);
  });

  it('explains what each source is used for, not merely that it exists', () => {
    // A one-word purpose is not an attribution.
    for (const source of allSources) {
      expect(source.usedFor.length).toBeGreaterThan(30);
    }
  });

  it('names a real publisher rather than a bare domain', () => {
    for (const source of allSources) {
      expect(source.publisher).not.toMatch(/^https?:/);
      expect(source.publisher).not.toMatch(/^www\./);
    }
  });

  it('classifies every source as primary, access route, or published method', () => {
    for (const source of allSources) {
      expect(['primary', 'access-route', 'method']).toContain(source.kind);
    }
  });

  it('cites the statistical methods it uses', () => {
    // Anomaly detection, seasonality and forecasting are the three figures a reader is most likely to
    // challenge, so each must carry a published method behind it.
    const methods = allSources.filter((source) => source.kind === 'method');

    expect(methods.length).toBeGreaterThanOrEqual(3);
  });

  it('states the primary source for the provincial benchmark', () => {    const benchmark = SOURCE_GROUPS.find((group) => group.id === 'benchmark');

    expect(benchmark).toBeDefined();
    expect(benchmark!.sources.some((source) => source.url.includes('openstat.psa.gov.ph'))).toBe(true);
  });

  describe('claims not made', () => {
    it('lists them, with a reason for each', () => {
      expect(NOT_SOURCED.length).toBeGreaterThan(0);

      for (const item of NOT_SOURCED) {
        expect(item.claim.trim().length).toBeGreaterThan(0);
        // The explanation carries the weight; a terse denial explains nothing.
        expect(item.reality.length).toBeGreaterThan(40);
      }
    });

    it('discloses that the demonstration prices are generated', () => {
      // This is the single most important disclosure on the page. If it ever disappears, the platform
      // is presenting generated figures without saying so.
      const disclosed = NOT_SOURCED.some(
        (item) =>
          /generated|synthetic/i.test(item.reality) && /price/i.test(item.claim + item.reality),
      );

      expect(disclosed).toBe(true);
    });

    it('does not repeat a claim', () => {
      const claims = NOT_SOURCED.map((item) => item.claim);

      expect(new Set(claims).size).toBe(claims.length);
    });

    it('discloses that poverty incidence is a modelled estimate, not a measurement', () => {
      // Presenting a small-area estimate as though the town were surveyed directly would misrepresent
      // it, and the overlapping intervals mean a ranking would be unsupportable.
      const disclosed = NOT_SOURCED.some(
        (item) => /poverty/i.test(item.claim) && /estimate|modelled/i.test(item.reality),
      );

      expect(disclosed).toBe(true);
    });

    it('discloses that the reference figures were corrected', () => {
      // The page loses its point if it only ever claims to have been right.
      const disclosed = NOT_SOURCED.some((item) => /restated|superseded|were not/i.test(item.reality));

      expect(disclosed).toBe(true);
    });
  });

  describe('municipal statistics group', () => {
    const municipal = SOURCE_GROUPS.find((group) => group.id === 'municipal');

    it('exists', () => {
      expect(municipal).toBeDefined();
    });

    it('cites the two PSA census tables as primary rather than an aggregator', () => {
      // Population, households, barangays and land area are all machine-verifiable against these two
      // table ids. If either is downgraded to an access route, the claim of primary sourcing is false.
      const primary = municipal!.sources.filter((source) => source.kind === 'primary');

      expect(primary.some((source) => source.title.includes('0131A6DTHP2'))).toBe(true);
      expect(primary.some((source) => source.title.includes('0221A6DLPD0'))).toBe(true);
    });

    it('keeps the aggregator scoped to coastal geography only', () => {
      // PhilAtlas is legitimate for "which sea does this town front" and not for any statistic, so its
      // stated purpose must not creep back into population, area or poverty.
      const aggregator = municipal!.sources.find((source) => source.kind === 'access-route');

      expect(aggregator).toBeDefined();
      expect(aggregator!.usedFor).toMatch(/coastal/i);
      expect(aggregator!.usedFor).not.toMatch(/land area|population|barangay|poverty/i);
    });

    it('cites a PSA release for the poverty estimate', () => {
      const poverty = municipal!.sources.find((source) => /poverty/i.test(source.title));

      expect(poverty).toBeDefined();
      expect(poverty!.publisher).toMatch(/Philippine Statistics Authority/);
      expect(poverty!.kind).toBe('primary');
    });
  });
});
