import { ChangeDetectionStrategy, Component, computed, effect, inject, signal } from '@angular/core';
import { httpResource } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { ReferenceStore } from '@core/reference/reference-store';
import { Delta, Metric } from '@shared/figures';
import { Icon } from '@shared/icon';
import { PageHeader } from '@shared/page-header';
import { Empty, ErrorPanel, Loading } from '@shared/states';
import { Chart } from '@shared/chart/chart';
import { CHART, baseChartOption, valueAxis } from '@shared/chart/chart-theme';
import { formatMoney, formatPeriodLong, humanizeEnum } from '@shared/format';
import { downloadCsv, slugify, toCsv } from '@shared/csv-export';
import type { EChartsOption } from 'echarts';
import { BenchmarkSeries, CommodityComparison, GeographicComparison } from './comparison.model';
import { PriceMatrix, PriceMatrixRow } from './price-matrix.model';

@Component({
  selector: 'app-comparison-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [PageHeader, Metric, Delta, Icon, Loading, ErrorPanel, Empty, Chart, RouterLink],
  templateUrl: './comparison-page.html',
})
export class ComparisonPage {
  protected readonly reference = inject(ReferenceStore);

  protected readonly commodityId = signal<number | null>(null);
  protected readonly municipalityId = signal<number>(2);
  protected readonly sortBy = signal<'change' | 'volatility'>('change');

  protected readonly formatMoney = formatMoney;
  protected readonly formatPeriodLong = formatPeriodLong;
  protected readonly humanizeEnum = humanizeEnum;

  protected readonly geographic = httpResource<GeographicComparison>(() => {
    const commodity = this.commodityId();

    return commodity === null
      ? undefined
      : { url: '/api/analytics/geographic-comparison', params: { commodityId: commodity } };
  });

  protected readonly commodities = httpResource<CommodityComparison>(() => ({
    url: '/api/analytics/commodity-comparison',
    params: { municipalityId: this.municipalityId() },
  }));

  /**
   * The published provincial series for the selected commodity.
   *
   * Fetched from the dedicated benchmark endpoint rather than an analytics summary, because this page
   * needs the provincial figure without computing a full analytics pass for a municipality it has not
   * chosen.
   */
  protected readonly benchmark = httpResource<BenchmarkSeries>(() => {
    const commodity = this.commodityId();

    return commodity === null
      ? undefined
      : { url: '/api/benchmarks/series', params: { commodityId: commodity } };
  });

  /** The provincial figure for the month being compared, or null if none is published for it. */
  /**
   * Every commodity's standing across the five municipalities for the latest month.
   *
   * The single-commodity chart above answers "who is dearest for rice". This answers the question
   * behind it: is a town consistently dearer, or was that one commodity?
   */
  protected readonly matrix = httpResource<PriceMatrix>(() => '/api/analytics/price-matrix');

  /** Rows worth showing in the matrix: at least two towns reported, so there is a comparison. */
  protected readonly matrixRows = computed(() =>
    (this.matrix.value()?.rows ?? []).filter((row) => row.municipalitiesReporting > 1),
  );

  /**
   * Emphasis for one deviation cell.
   *
   * Direction is carried by the sign and by the rise/fall token on the figure itself, never by a
   * background, so the design rule that those two colours touch only numbers still holds. The neutral
   * tint marks magnitude alone, which is what makes an outlier findable by eye.
   */
  protected deviationClass(deviation: number | null): string {
    if (deviation === null) {
      return 'text-ink-300';
    }

    const magnitude = Math.abs(deviation);
    const direction =
      deviation > 0 ? 'text-rise' : deviation < 0 ? 'text-fall' : 'text-ink-500';

    return magnitude >= 10 ? `${direction} font-semibold` : direction;
  }

  /** A signed percentage, or an em dash where the municipality reported nothing. */
  protected formatDeviation(deviation: number | null): string {
    if (deviation === null) {
      return '—';
    }

    const sign = deviation > 0 ? '+' : '';

    return `${sign}${deviation.toFixed(1)}%`;
  }

  /**
   * Exports the matrix exactly as displayed, one column per municipality.
   *
   * A blank cell rather than a zero where a municipality did not report, so the file cannot be read as
   * a price of nothing by whatever opens it next.
   */
  protected exportMatrix(): void {
    if (!this.matrix.hasValue()) {
      return;
    }

    const grid = this.matrix.value();

    downloadCsv(
      `pricesense-price-position-${slugify(grid.period ?? 'latest')}.csv`,
      toCsv(this.matrixRows(), [
        { header: 'Commodity', value: (row) => row.commodityName },
        { header: 'Category', value: (row) => humanizeEnum(row.category) },
        { header: 'Unit', value: (row) => row.unit },
        { header: 'CarcanmadcarlanAverage', value: (row) => row.averagePrice.toFixed(2) },
        { header: 'MunicipalitiesReporting', value: (row) => String(row.municipalitiesReporting) },
        { header: 'SpreadPercent', value: (row) => row.spreadPercent.toFixed(2) },
        ...grid.municipalities.flatMap((item) => [
          {
            header: `${item.name}Price`,
            value: (row: PriceMatrixRow) =>
              row.cells.find((cell) => cell.municipalityId === item.municipalityId)?.price?.toFixed(
                2,
              ) ?? '',
          },
          {
            header: `${item.name}DeviationPercent`,
            value: (row: PriceMatrixRow) =>
              row.cells
                .find((cell) => cell.municipalityId === item.municipalityId)
                ?.deviationPercent?.toFixed(2) ?? '',
          },
        ]),
      ]),
    );
  }

  protected readonly benchmarkAtPeriod = computed<number | null>(() => {
    if (!this.benchmark.hasValue() || !this.geographic.hasValue()) {
      return null;
    }

    const period = this.geographic.value().comparisonPeriod.slice(0, 7);

    return (
      this.benchmark.value().points.find((point) => point.period.slice(0, 7) === period)?.price ??
      null
    );
  });

  constructor() {
    void this.reference.load();

    effect(() => {
      const selectable = this.reference.selectableCommodities();

      if (this.commodityId() === null && selectable.length > 0) {
        this.commodityId.set(selectable[0].id);
      }
    });
  }

  protected onCommodityChange(value: string): void {
    this.commodityId.set(Number(value));
  }

  protected onMunicipalityChange(value: string): void {
    this.municipalityId.set(Number(value));
  }

  protected onSortChange(value: string): void {
    this.sortBy.set(value === 'volatility' ? 'volatility' : 'change');
  }

  /**
   * Municipality prices for one commodity, ordered cheapest to dearest.
   *
   * A reference line marks the five-municipality average, which is what makes
   * "6.4% above the comparison average" legible without reading the table.
   */
  protected readonly geographicChart = computed<EChartsOption>(() => {
    const data = this.geographic.hasValue() ? this.geographic.value() : null;

    if (!data) {
      return baseChartOption();
    }

    const reporting = data.municipalities
      .filter((row) => row.hasData)
      .slice()
      .sort((a, b) => (a.price ?? 0) - (b.price ?? 0));

    const provincial = this.benchmarkAtPeriod();

    const option: EChartsOption = {
      ...baseChartOption(),
      grid: { left: 8, right: 16, top: 24, bottom: 8, containLabel: true },
      xAxis: {
        type: 'category',
        data: reporting.map((row) => row.municipalityName),
        axisLine: { show: false },
        axisTick: { show: false },
        axisLabel: { color: CHART.ink600, fontSize: 11 },
      },
      yAxis: valueAxis((value) => formatMoney(value, 0)),
      series: [
        {
          type: 'bar',
          barMaxWidth: 44,
          data: reporting.map((row) => ({
            value: row.price,
            itemStyle: {
              // The primary colour throughout; deviation is conveyed by position
              // against the average line, not by a second hue.
              color: CHART.primary,
              borderRadius: [3, 3, 0, 0],
            },
          })),
          label: {
            show: true,
            position: 'top',
            color: CHART.ink600,
            fontSize: 11,
            formatter: (params) => formatMoney(Number(params.value), 2),
          },
          markLine: {
            silent: true,
            symbol: 'none',
            // Two reference lines: the local comparison average, and the published provincial
            // figure. A municipality's position against each answers a different question.
            data: [
              {
                yAxis: data.averagePrice,
                lineStyle: { color: CHART.accent, type: 'dashed', width: 1 },
                label: {
                  formatter: `CARCANMADCARLAN average ${formatMoney(data.averagePrice)}`,
                  position: 'insideEndTop',
                  color: CHART.accent,
                  fontSize: 10,
                },
              },
              ...(provincial !== null
                ? [
                    {
                      yAxis: provincial,
                      lineStyle: { color: CHART.ink500, type: 'dotted' as const, width: 1 },
                      label: {
                        formatter: `Surigao del Sur ${formatMoney(provincial)}`,
                        position: 'insideEndBottom' as const,
                        color: CHART.ink500,
                        fontSize: 10,
                      },
                    },
                  ]
                : []),
            ],
          },
        },
      ],
      tooltip: {
        ...baseChartOption().tooltip,
        valueFormatter: (value: unknown) =>
          typeof value === 'number' ? formatMoney(value) : '—',
      },
    };

    return option;
  });

  protected readonly sortedCommodities = computed(() => {
    const data = this.commodities.hasValue() ? this.commodities.value() : null;

    if (!data) {
      return [];
    }

    const rows = [...data.commodities];

    return this.sortBy() === 'volatility'
      ? rows.sort((a, b) => (b.volatilityPercent ?? -1) - (a.volatilityPercent ?? -1))
      : rows.sort((a, b) => b.changePercent - a.changePercent);
  });

  protected volatilityBadge(className: string | null): string {
    return className === 'VeryHigh' || className === 'High'
      ? 'ps-badge-accent'
      : 'ps-badge-neutral';
  }

  protected readonly unavailable = computed(() => {
    const data = this.geographic.hasValue() ? this.geographic.value() : null;

    return data ? data.municipalities.filter((row) => !row.hasData) : [];
  });

  /** Exports the municipality comparison for the selected commodity and period. */
  protected exportGeographic(): void {
    if (!this.geographic.hasValue()) {
      return;
    }

    const data = this.geographic.value();
    const provincial = this.benchmarkAtPeriod();

    const csv = toCsv(data.municipalities, [
      { header: 'Municipality', value: (row) => row.municipalityName },
      { header: 'Commodity', value: () => data.commodityName },
      { header: 'Period', value: () => data.comparisonPeriod.slice(0, 7) },
      { header: 'Price', value: (row) => row.price?.toFixed(2) ?? '' },
      { header: 'Unit', value: () => data.unit },
      { header: 'CarcanmadcarlanAverage', value: () => data.averagePrice.toFixed(2) },
      { header: 'ProvincialBenchmark', value: () => provincial?.toFixed(2) ?? '' },
      {
        header: 'DeviationFromAveragePercent',
        value: (row) => row.deviationFromAveragePercent?.toFixed(2) ?? '',
      },
      { header: 'MonthOnMonthPercent', value: (row) => row.monthOverMonthPercent?.toFixed(2) ?? '' },
      { header: 'Rank', value: (row) => row.rank ?? '' },
      { header: 'HasData', value: (row) => (row.hasData ? 'yes' : 'no') },
    ]);

    downloadCsv(
      `pricesense-municipalities-${slugify(data.commodityName)}-${data.comparisonPeriod.slice(0, 7)}.csv`,
      csv,
    );
  }

  /** Exports the commodity comparison for the selected municipality, in the displayed sort order. */
  protected exportCommodities(): void {
    if (!this.commodities.hasValue()) {
      return;
    }

    const data = this.commodities.value();

    const csv = toCsv(this.sortedCommodities(), [
      { header: 'Commodity', value: (row) => row.commodityName },
      { header: 'Category', value: (row) => row.category },
      { header: 'Municipality', value: () => data.municipalityName },
      { header: 'FirstPeriod', value: (row) => row.firstPeriod.slice(0, 7) },
      { header: 'FirstPrice', value: (row) => row.firstPrice.toFixed(2) },
      { header: 'LatestPeriod', value: (row) => row.latestPeriod.slice(0, 7) },
      { header: 'LatestPrice', value: (row) => row.latestPrice.toFixed(2) },
      { header: 'Unit', value: (row) => row.unit },
      { header: 'ChangePercent', value: (row) => row.changePercent.toFixed(2) },
      { header: 'VolatilityPercent', value: (row) => row.volatilityPercent?.toFixed(2) ?? '' },
      { header: 'VolatilityClass', value: (row) => row.volatilityClass ?? '' },
      { header: 'Observations', value: (row) => row.observationCount },
    ]);

    downloadCsv(`pricesense-commodities-${slugify(data.municipalityName)}.csv`, csv);
  }
}
