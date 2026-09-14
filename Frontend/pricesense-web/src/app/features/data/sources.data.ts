/**
 * The platform's source registry.
 *
 * Every entry here was read directly during research and is cited to a primary publisher wherever the
 * figure originates with one. Two rules govern what may be added:
 *
 * 1. **Primary over secondary.** Where a statistic originates with the Philippine Statistics Authority
 *    or another agency, that agency is cited even if the value was read through an aggregator. Where an
 *    aggregator was the practical access route, it is named as such rather than passed off as the source.
 * 2. **Nothing unverified.** A claim that could not be traced to a published document does not appear
 *    here at all — it appears in the "not sourced" list on the same page, which is what makes the rest
 *    of this list worth trusting.
 */

export type SourceKind = 'primary' | 'access-route' | 'method';

export interface Source {
  readonly title: string;
  readonly publisher: string;
  readonly url: string;
  /** What this source is actually used for in the platform. */
  readonly usedFor: string;
  readonly kind: SourceKind;
}

export interface SourceGroup {
  readonly id: string;
  readonly heading: string;
  /** What the group covers, and how far the sourcing goes. */
  readonly summary: string;
  readonly sources: readonly Source[];
}

export const SOURCE_GROUPS: readonly SourceGroup[] = [
  {
    id: 'benchmark',
    heading: 'Provincial price benchmark',
    summary:
      'The only external data the platform reads. PSA publishes monthly retail prices at province level, which is why it can frame municipal figures but can never replace them.',
    sources: [
      {
        title: 'OpenSTAT — Retail Prices of Agricultural Commodities, tables 0042M4ARN01 to 11',
        publisher: 'Philippine Statistics Authority',
        url: 'https://openstat.psa.gov.ph/PXWeb/api/v1/en/DB/2M/2018NEW/0042M4ARN01.px',
        usedFor:
          'Every provincial benchmark figure, retrieved for Surigao del Sur (geolocation code 166800000) across eleven commodity-group tables.',
        kind: 'primary',
      },
      {
        title: 'OpenSTAT PX-Web API',
        publisher: 'Philippine Statistics Authority',
        url: 'https://openstat.psa.gov.ph/PXWeb/api/v1/en/DB',
        usedFor:
          'The API the sync calls. Public, unauthenticated, and rate-limited; the platform paces its requests accordingly.',
        kind: 'primary',
      },
      {
        title: 'Consumer Price Index special release, Surigao del Sur',
        publisher: 'PSA Regional Statistical Services Office, Caraga',
        url: 'https://rssocaraga.psa.gov.ph/system/files/attachment-dir/SDS-SR-CPI_August2024.pdf',
        usedFor:
          'Confirms the Retail Price Survey as the instrument behind the provincial price figures.',
        kind: 'primary',
      },
    ],
  },
  {
    id: 'definitions',
    heading: 'Commodity descriptions, groupings and units',
    summary:
      'Every monitored commodity carries an official description and unit, so a price collected here is comparable with a published one rather than only with itself.',
    sources: [
      {
        title: 'Retail Price Survey commodity classification',
        publisher: 'Philippine Statistics Authority',
        url: 'https://openstat.psa.gov.ph/PXWeb/api/v1/en/DB/2M/2018NEW/0042M4ARN11.px',
        usedFor:
          'Commodity descriptions, the twelve group names, and the three-value unit vocabulary of kilogram, piece and litre.',
        kind: 'primary',
      },
      {
        title: 'Bantay Presyo price monitoring',
        publisher: 'Department of Agriculture',
        url: 'https://www.da.gov.ph/price-monitoring/',
        usedFor:
          'Commodity specifications and the rule that bundled greens are priced per kilogram with the bundle count recorded as a specification, not as a unit. Price levels are not used: this instrument covers Metro Manila markets only.',
        kind: 'primary',
      },
      {
        title: 'Suggested Retail Price bulletin for basic necessities and prime commodities',
        publisher: 'Department of Trade and Industry',
        url: 'https://www.dti.gov.ph/wp-content/uploads/2025/08/BNPCSRPBULLETIN01FEBRUARY2025.002.pdf',
        usedFor:
          'Scope for processed goods such as refined sugar and cooking oil, and the statutory split between basic necessities and prime commodities. Used as a legal reference, never as an observation, because it is brand-and-pack pricing with no geography.',
        kind: 'primary',
      },
      {
        title: 'Regional price monitoring, Caraga',
        publisher: 'Department of Agriculture Regional Field Office XIII',
        url: 'https://caraga.da.gov.ph/price-monitoring/',
        usedFor:
          'Checked for municipal coverage of the five towns. The only Surigao del Sur market published is Luha Public Market in Tandag, which is outside this cluster.',
        kind: 'primary',
      },
    ],
  },
  {
    id: 'municipal',
    heading: 'Municipal statistics',
    summary:
      'Population, households, barangay counts, land area, income class and poverty incidence for the five municipalities. All figures are PSA; none are estimated or interpolated by this platform.',
    sources: [
      {
        title:
          'OpenSTAT table 0131A6DTHP2 — Total Population, Household Population, and Number of Households by Province, City, Municipality, and Barangay, Region XIII (Caraga), 01 July 2024',
        publisher: 'Philippine Statistics Authority',
        url: 'https://openstat.psa.gov.ph/PXWeb/api/v1/en/DB/1A/PO_2024/0131A6DTHP2.px',
        usedFor:
          'Population, household counts and barangay counts for all five municipalities, read directly from the 2024 Census of Population. Barangay counts are derived by counting the barangay rows within each municipality.',
        kind: 'primary',
      },
      {
        title:
          'OpenSTAT table 0221A6DLPD0 — Population, Land Area, Population Density, and Percent Change in Population Density by Region, Province, and City/Municipality: 2015, 2020, and 2024',
        publisher: 'Philippine Statistics Authority',
        url: 'https://openstat.psa.gov.ph/PXWeb/api/v1/en/DB/1A/PO_2024/0221A6DLPD0.px',
        usedFor:
          'Land area in square kilometres. PSA publishes its own population density alongside the area, and population divided by these areas reproduces it exactly. This platform previously used the areas from PSA 2015 Census Report No. 3, which PSA has since restated substantially — Carmen 160.01 km² against 291.44 — so figures elsewhere citing the older report will not agree with these.',
        kind: 'primary',
      },
      {
        title:
          '2023 City- and Municipal-Level Poverty Estimates (released as "881 Cities and Municipalities Recorded Poverty Incidence of 20 Percent or Lower in 2023", 6 February 2026)',
        publisher: 'Philippine Statistics Authority',
        url: 'https://archive.org/details/2-2023-sae-with-psgc-no-huc-06-feb-2026',
        usedFor:
          'Poverty incidence for 2023 and the 90% confidence interval shown with it, read from the published statistical annex by PSGC code. These are small-area estimates modelled from the Family Income and Expenditure Survey, not direct measurements. Linked to an archived copy of PSA\u2019s own data file because PSA\u2019s file server refuses automated requests.',
        kind: 'primary',
      },
      {
        title: '2024 Census of Population counts declared official by the President',
        publisher: 'Philippine Statistics Authority',
        url: 'https://psa.gov.ph/content/2024-census-population-popcen-population-counts-declared-official-president',
        usedFor:
          'Establishes the reference date of 1 July 2024 and that the counts above were declared official on 17 July 2025.',
        kind: 'primary',
      },
      {
        title: 'Local government income reclassification, BLGF Memorandum Circular 020.2024',
        publisher: 'Bureau of Local Government Finance, Department of Finance',
        url: 'https://santafe-nvizcaya.gov.ph/wp-content/uploads/2025/01/04.-BLGF-MC-No.-020.2024.pdf',
        usedFor:
          'Income class for each municipality under Republic Act 11964, effective 1 January 2025.',
        kind: 'primary',
      },
      {
        title: 'Surigao del Sur municipal profiles',
        publisher: 'PhilAtlas (compiling PSA data)',
        url: 'https://www.philatlas.com/mindanao/caraga/surigao-del-sur.html',
        usedFor:
          'Coastal status and the body of water each municipality fronts. This is geography rather than a statistic and PSA publishes no "coastal" field, so an aggregator is the practical route; it is checkable against any map.',
        kind: 'access-route',
      },
    ],
  },
  {
    id: 'local',
    heading: 'Local grounding for the commodity list',
    summary:
      'The fish and commercial-crop selections are grounded in research on this coast specifically, rather than copied from a national list.',
    sources: [
      {
        title: 'Catch composition of surit fishing in Cantilan, Surigao del Sur (Avenido et al., 2018)',
        publisher: 'Science International',
        url: 'http://sci-int.com/pdf/636543918724044999.edited.pdf',
        usedFor:
          'Catch monitoring conducted in Cantilan. Found squid dominant alongside mackerel, scads and silverside, which is why those species head the fish list. Also records anchovy being sold both as food and as bait, a dual market noted on that commodity.',
        kind: 'primary',
      },
      {
        title: 'Freshwater fish survey of the Daniog River, Lanuza (Estal-Mercado, 2018)',
        publisher: 'Science International',
        url: 'http://sci-int.com/pdf/636541574473448742.edited.pdf',
        usedFor: 'Grounds tilapia as locally significant despite having no provincial benchmark.',
        kind: 'primary',
      },
      {
        title: 'Danggit enterprise in Surigao del Sur; Lanuza Marine Park',
        publisher: 'Haribon Foundation',
        url: 'https://goharibon.wordpress.com/2015/10/15/haribon-launches-danggit-enterprise-in-surigao-del-sur/',
        usedFor:
          'Documents a deliberate shift toward rabbitfish in Lanuza Bay as a more resilient reef species, which is why danggit is monitored despite having no provincial benchmark.',
        kind: 'primary',
      },
      {
        title: 'Caraga Regional Development Council Resolution No. 33, series of 2021',
        publisher: 'Philippine Coconut Authority',
        url: 'https://www.pca.gov.ph/images/pdf/issuances/20210624_Resolution_RDCRes33.pdf',
        usedFor:
          'Coconut area of roughly 272,000 hectares in Caraga, about 46 per cent of the region’s agricultural land — the reason coconut is given prominence in the catalogue.',
        kind: 'primary',
      },
      {
        title: 'Lanuza Bay Development Alliance report',
        publisher: 'Environmental Science for Social Change',
        url: 'https://essc.org.ph/content/wp-content/uploads/2011/03/essc-pwg_report_lanuza_bay_development_alliance_surigao_del_sur1.pdf',
        usedFor:
          'Establishes that the formal inter-local body for this coast is the Lanuza Bay Development Alliance, whose membership differs from these five municipalities. This is why the platform never describes CARCANMADCARLAN as an alliance.',
        kind: 'primary',
      },
    ],
  },
  {
    id: 'climate',
    heading: 'Climate and hazard context',
    summary:
      'Used only to describe the region, never to adjust a figure. No price in this platform is modelled from weather.',
    sources: [
      {
        title: 'Climatological Normals 1991–2020, Surigao and Hinatuan stations',
        publisher: 'PAGASA, Department of Science and Technology',
        url: 'https://pubfiles.pagasa.dost.gov.ph/pagasaweb/files/cad/CLIMATOLOGICAL%20NORMALS%20(1991-2020)/SURIGAO.pdf',
        usedFor:
          'The two synoptic stations bracketing the cluster. Establish a November to March wet season peaking in January, and no truly dry month — the inverse of Luzon.',
        kind: 'primary',
      },
      {
        title: 'Tropical cyclone hazard rating, Surigao del Sur',
        publisher: 'ThinkHazard (World Bank / GFDRR)',
        url: 'https://thinkhazard.org/en/report/24278-philippines-region-xiii-caraga-surigao-del-sur/CY',
        usedFor:
          'Cyclone exposure rated high for the province. Used as context for why supply disruption is plausible here; the platform does not attribute any specific price movement to a storm.',
        kind: 'primary',
      },
    ],
  },
  {
    id: 'methods',
    heading: 'Statistical methods',
    summary:
      'Every figure is produced by one of these published methods. None is a proprietary score, and no model or language model generates any number or interpretation.',
    sources: [
      {
        title: 'Modified Z-score using the median and median absolute deviation',
        publisher: 'Iglewicz & Hoaglin, How to Detect and Handle Outliers (1993)',
        url: 'https://www.itl.nist.gov/div898/handbook/eda/section3/eda35h.htm',
        usedFor:
          'Anomaly detection, at the standard threshold of 3.5. Chosen over the ordinary Z-score because a single spike inflates the standard deviation it would be measured against, making the classic test miss the case it exists for.',
        kind: 'method',
      },
      {
        title: 'Classical multiplicative decomposition by centred moving average',
        publisher: 'NIST/SEMATECH e-Handbook of Statistical Methods',
        url: 'https://www.itl.nist.gov/div898/handbook/pmc/section4/pmc4.htm',
        usedFor:
          'Seasonal indices. Dividing by a centred twelve-month average removes the trend exactly, so a steadily rising price is never reported as a seasonal pattern.',
        kind: 'method',
      },
      {
        title: 'Interquartile range outlier criterion',
        publisher: 'NIST/SEMATECH e-Handbook of Statistical Methods',
        url: 'https://www.itl.nist.gov/div898/handbook/prc/section1/prc16.htm',
        usedFor:
          'A secondary confirmation reported alongside the modified Z-score, never used alone to flag a movement.',
        kind: 'method',
      },
      {
        title: 'Forecast accuracy measures and rolling-origin evaluation',
        publisher: 'Hyndman & Athanasopoulos, Forecasting: Principles and Practice',
        url: 'https://otexts.com/fpp3/accuracy.html',
        usedFor:
          'Mean absolute error, root mean squared error and mean absolute percentage error, computed by rolling one-step-ahead backtest. The projection method is selected by measured accuracy, not assumed.',
        kind: 'method',
      },
    ],
  },
  {
    id: 'crosschecks',
    heading: 'Considered and rejected',
    summary:
      'Sources examined during research and deliberately not used. Recording why is part of the audit trail.',
    sources: [
      {
        title: 'Real Time Prices data',
        publisher: 'World Bank Microdata Library',
        url: 'https://microdata.worldbank.org/catalog/6172',
        usedFor:
          'Reaches Surigao del Sur, but combines direct measurement with machine-learning estimation of missing values. Rejected because this platform requires every figure to be reproducible from a recorded observation.',
        kind: 'primary',
      },
      {
        title: 'Food prices for the Philippines',
        publisher: 'World Food Programme, via Humanitarian Data Exchange',
        url: 'https://data.humdata.org/dataset/ea251823-8694-47b4-82d0-7d27f00e8aba',
        usedFor:
          'Carries one Surigao del Sur market series. Suitable as an independent cross-check on PSA, not as a municipal source, so it is not ingested.',
        kind: 'primary',
      },
      {
        title: 'Fish and fishery product price monitoring',
        publisher: 'Bureau of Fisheries and Aquatic Resources',
        url: 'https://www.bfar.da.gov.ph/market-development-services/fish-and-fishery-product-price-monitoring-service/',
        usedFor:
          'Checked for Caraga fish prices. Every published file covers Metro Manila, so nothing is usable here.',
        kind: 'primary',
      },
    ],
  },
];

/**
 * Claims the platform deliberately does not make.
 *
 * This list exists because a sourced claim is only as credible as the honesty about the unsourced
 * ones. Anything a reader might reasonably assume is measured, but is not, belongs here.
 */
export const NOT_SOURCED: readonly { readonly claim: string; readonly reality: string }[] = [
  {
    claim: 'Municipal price levels in the demonstration database',
    reality:
      'Generated, not observed. No agency publishes municipality-level retail prices for these five towns, so the seeded history is synthetic. It is written through a real import record whose provider reads “Synthetic — Demo”, and only the rice and coconut base levels are anchored to an observed PSA provincial figure.',
  },
  {
    claim: 'A harvest or lean-month calendar for Caraga',
    reality:
      'None was located for palay, coconut or any other commodity in Surigao del Sur. The platform therefore never labels a month “harvest” or “lean”; seasonal indices are derived from the observations only.',
  },
  {
    claim: 'A December demand peak for meat, poultry or eggs',
    reality:
      'Not verified for this region by any source consulted. Where the demonstration data shows one, that is a generation parameter and is never presented as a finding.',
  },
  {
    claim: 'Month-by-month typhoon frequency',
    reality:
      'Cyclone exposure for the province is documented as high, but no monthly distribution for this coast was obtained. The platform does not attribute any price movement to a named storm.',
  },
  {
    claim: 'A public market in each of the five municipalities',
    reality:
      'The existence, location and market days of a public market in any of the five could not be confirmed from an official source. Establishing this is a first step toward real local collection.',
  },
  {
    claim: 'Filipino names for every commodity',
    reality:
      'Local names appear only where an official monitoring description states the pair. Common names such as Talong, Kalabasa and Repolyo are left blank because no official description confirmed them, and the cluster’s own languages are Surigaonon and Cebuano rather than Tagalog.',
  },
  {
    claim: 'A five-municipality population total published by PSA',
    reality:
      'PSA publishes the five municipal figures individually. The cluster total of 102,386 shown here is summed from them by this platform and is labelled as such.',
  },
  {
    claim: 'That the municipal reference figures were always right',
    reality:
      'They were not. Land area came from PSA 2015 Census Report No. 3, which PSA has since restated substantially — Carmen 160.01 km² against 291.44 — and the household counts were out for all five. The staleness was caught because PSA publishes population density beside land area, and the older areas did not reproduce it. The figures now come from the PSA tables named above and a test pins them. Sources elsewhere still quoting 160.01 for Carmen are citing the 2015 vintage, not an error.',
  },
  {
    claim: 'That poverty incidence was measured in these municipalities',
    reality:
      'It was not. PSA\u2019s municipal poverty figures are small-area estimates modelled from the Family Income and Expenditure Survey, which does not sample every municipality directly. That is why the 90% interval is shown beside each figure. The intervals overlap heavily — Carrascal 7.40–13.95%, Cantilan 10.28–14.34%, Madrid 9.62–14.58% — so this platform never ranks the five by poverty, and neither should a reader.',
  },
  {
    claim: 'That "Carmen" is unambiguous in this region',
    reality:
      'Caraga contains two municipalities named Carmen, and PSA\u2019s national poverty file lists seven across the country. The one in this platform is Carmen, Surigao del Sur, PSGC 1606806000, with a 2024 population of 11,859 — not the Carmen in Agusan del Norte with 23,304. Any figure re-derived from a PSA table must be scoped by province or PSGC, and a test guards against the confusion.',
  },
];
