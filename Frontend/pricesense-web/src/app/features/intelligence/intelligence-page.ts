import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { httpResource } from '@angular/common/http';
import { ReferenceStore } from '@core/reference/reference-store';
import { Delta, Metric } from '@shared/figures';
import { Icon } from '@shared/icon';
import { PageHeader } from '@shared/page-header';
import { ErrorPanel, Insufficient, Loading } from '@shared/states';
import { Chart } from '@shared/chart/chart';
import { CHART, baseChartOption, categoryAxis, valueAxis } from '@shared/chart/chart-theme';
import {
  formatMoney,
  formatNumber,
  formatPercent,
  formatPeriod,
  formatPeriodLong,
  humanizeEnum,
} from '@shared/format';
import { downloadCsv, slugify, toCsv } from '@shared/csv-export';
import {
  barColor,
  barLeft,
  barWidth,
  buildMonthlyRecord,
  trendLabel,
} from './intelligence.logic';
import type { EChartsOption } from 'echarts';
import { AnalyticsSummary } from './intelligence.model';

@Component({
  selector: 'app-intelligence-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [PageHeader, Metric, Delta, Icon, Loading, ErrorPanel, Insufficient, Chart],
  templateUrl: './intelligence-page.html',
})
export class IntelligencePage {
  private readonly route = inject(ActivatedRoute);
  protected readonly reference = inject(ReferenceStore);

  /** Chart instances, so their rendered output can be saved as an image. */
  private readonly priceChartRef = viewChild<Chart>('priceChartRef');
  private readonly seasonalityChartRef = viewChild<Chart>('seasonalityChartRef');

  protected readonly commodityId = signal<number | null>(null);
  protected readonly municipalityId = signal<number>(2);

  /** Empty means unbounded, which is how the page starts: show everything on record. */
  protected readonly from = signal('');
  protected readonly to = signal('');

  protected readonly formatMoney = formatMoney;
  protected readonly formatNumber = formatNumber;
  protected readonly formatPercent = formatPercent;
  protected readonly formatPeriod = formatPeriod;
  protected readonly formatPeriodLong = formatPeriodLong;
  protected readonly humanizeEnum = humanizeEnum;

  /**
   * Re-requests whenever a selection changes, and cancels the in-flight call.
   * Returning undefined while the commodity list is still loading keeps it from
   * firing a request for a commodity that does not exist yet.
   */
  protected readonly summary = httpResource<AnalyticsSummary>(() => {
    const commodity = this.commodityId();

    if (commodity === null) {
      return undefined;
    }

    const params: Record<string, string | number> = {
      commodityId: commodity,
      municipalityId: this.municipalityId(),
    };

    // The API normalises any day to the first of its month, so a month input maps straight on.
    if (this.from()) {
      params['from'] = `${this.from()}-01`;
    }

    if (this.to()) {
      params['to'] = `${this.to()}-01`;
    }

    return { url: '/api/analytics/summary', params };
  });

  constructor() {
    void this.reference.load();

    // A commodity may arrive from the route, so the catalogue can hand a reader straight to the
    // analysis for the row they were looking at. Read once rather than kept in sync: after arriving,
    // the selector owns the choice, and rewriting the URL on every change would make the back button
    // step through selections instead of leaving the page.
    const requested = Number(this.route.snapshot.queryParamMap.get('commodityId'));

    if (Number.isInteger(requested) && requested > 0) {
      this.commodityId.set(requested);
    }

    // Otherwise default to the first commodity that actually has observations, so the page renders a
    // real card on first load rather than an empty selector.
    effect(() => {
      const commodities = this.reference.selectableCommodities();

      if (this.commodityId() === null && commodities.length > 0) {
        this.commodityId.set(commodities[0].id);
      }
    });
  }

  protected onCommodityChange(value: string): void {
    this.commodityId.set(Number(value));
  }

  protected onMunicipalityChange(value: string): void {
    this.municipalityId.set(Number(value));
  }

  protected onFromChange(value: string): void {
    this.from.set(value);
  }

  protected onToChange(value: string): void {
    this.to.set(value);
  }

  protected clearRange(): void {
    this.from.set('');
    this.to.set('');
  }

  protected readonly hasRange = computed(() => this.from() !== '' || this.to() !== '');

  /**
   * Exports the series as it is currently filtered, with the provincial benchmark alongside where one
   * exists so the two can be compared outside the application.
   */
  protected exportSeries(): void {
    if (!this.summary.hasValue()) {
      return;
    }

    const data = this.summary.value();
    const benchmarkByPeriod = new Map(
      data.benchmark.points.map((point) => [point.period.slice(0, 7), point.price]),
    );

    const csv = toCsv(data.points, [
      { header: 'Period', value: (point) => point.period.slice(0, 7) },
      { header: 'Commodity', value: () => data.series.commodityName },
      { header: 'CommodityCode', value: () => data.series.commodityCode },
      { header: 'Municipality', value: () => data.series.municipalityName },
      { header: 'Price', value: (point) => point.price.toFixed(2) },
      { header: 'Unit', value: () => data.series.unit },
      {
        header: 'ProvincialBenchmark',
        value: (point) => benchmarkByPeriod.get(point.period.slice(0, 7))?.toFixed(2) ?? '',
      },
      { header: 'BenchmarkGeography', value: () => data.benchmark.geography },
    ]);

    const name = `${slugify(data.series.commodityName)}-${slugify(data.series.municipalityName)}`;

    downloadCsv(`pricesense-${name}.csv`, csv);
  }

  /**
   * Price history with the fitted rolling average and the forecast continuation.
   *
   * The projection is drawn dashed and in the accent colour, and its interval as a
   * faint band, so it can never be mistaken for observed data.
   */
  protected readonly priceChart = computed<EChartsOption>(() => {
    const data = this.summary.hasValue() ? this.summary.value() : null;

    if (!data) {
      return baseChartOption();
    }

    const observedLabels = data.points.map((point) => formatPeriod(point.period));
    const forecastLabels = data.forecast.points.map((point) => formatPeriod(point.period));
    const labels = [...observedLabels, ...forecastLabels];

    const observed: (number | null)[] = data.points.map((point) => point.price);
    const padding: (number | null)[] = forecastLabels.map(() => null);

    // The projection starts from the last observed value so the two lines join
    // instead of appearing as a floating fragment.
    const lastObserved = observed.length > 0 ? observed[observed.length - 1] : null;
    const projected: (number | null)[] = [
      ...observed.slice(0, -1).map(() => null),
      lastObserved,
      ...data.forecast.points.map((point) => point.projected),
    ];

    const lower: (number | null)[] = [
      ...observed.slice(0, -1).map(() => null),
      lastObserved,
      ...data.forecast.points.map((point) => point.lowerBound),
    ];

    const band: (number | null)[] = [
      ...observed.slice(0, -1).map(() => null),
      0,
      ...data.forecast.points.map((point) =>
        point.upperBound !== null && point.lowerBound !== null
          ? point.upperBound - point.lowerBound
          : null,
      ),
    ];

    // The provincial benchmark, aligned to the same label axis by period rather than by position —
    // PSA's coverage starts earlier and can have gaps, so index alignment would shift the line.
    const benchmarkByPeriod = new Map(
      data.benchmark.points.map((point) => [formatPeriod(point.period), point.price]),
    );

    const benchmarkLine: (number | null)[] = labels.map(
      (label) => benchmarkByPeriod.get(label) ?? null,
    );

    const hasBenchmark = data.benchmark.hasResult && benchmarkLine.some((value) => value !== null);

    const option: EChartsOption = {
      ...baseChartOption(),
      xAxis: categoryAxis(labels),
      yAxis: valueAxis((value) => formatMoney(value, 0)),
      series: [
        // Two stacked invisible series render the interval as a band without
        // needing a custom series type.
        {
          name: 'Interval floor',
          type: 'line',
          stack: 'interval',
          data: lower,
          lineStyle: { opacity: 0 },
          symbol: 'none',
          silent: true,
        },
        {
          name: 'Projection range',
          type: 'line',
          stack: 'interval',
          data: band,
          lineStyle: { opacity: 0 },
          areaStyle: { color: CHART.accentSoft },
          symbol: 'none',
          silent: true,
        },
        {
          name: 'Observed price',
          type: 'line',
          data: [...observed, ...padding],
          smooth: false,
          symbol: 'circle',
          symbolSize: 3,
          showSymbol: false,
          lineStyle: { color: CHART.primary, width: 2 },
          itemStyle: { color: CHART.primary },
          areaStyle: { color: CHART.primarySoft },
        },
        {
          name: 'Projection',
          type: 'line',
          data: projected,
          symbol: 'circle',
          symbolSize: 5,
          lineStyle: { color: CHART.accent, width: 2, type: 'dashed' },
          itemStyle: { color: CHART.accent },
        },
        // Drawn thin and in muted ink so it reads as context rather than competing with the
        // municipal series it exists to frame.
        ...(hasBenchmark
          ? [
              {
                name: 'Surigao del Sur (PSA)',
                type: 'line' as const,
                data: benchmarkLine,
                symbol: 'none' as const,
                connectNulls: true,
                lineStyle: { color: CHART.ink500, width: 1.5, type: 'dotted' as const },
                itemStyle: { color: CHART.ink500 },
              },
            ]
          : []),
      ],
      legend: {
        show: true,
        bottom: 0,
        icon: 'roundRect',
        itemWidth: 10,
        itemHeight: 3,
        itemGap: 16,
        textStyle: { color: CHART.ink500, fontSize: 11, fontFamily: CHART.font },
        data: hasBenchmark
          ? ['Observed price', 'Projection', 'Surigao del Sur (PSA)']
          : ['Observed price', 'Projection'],
      },
      grid: { left: 8, right: 12, top: 12, bottom: 28, containLabel: true },
      tooltip: {
        ...baseChartOption().tooltip,
        valueFormatter: (value: unknown) =>
          typeof value === 'number' ? formatMoney(value) : '—',
      },
    };

    return option;
  });

  /** Seasonal index, with 100 marked so above and below the trend read instantly. */
  protected readonly seasonalityChart = computed<EChartsOption>(() => {
    const data = this.summary.hasValue() ? this.summary.value() : null;

    if (!data?.seasonality.hasResult) {
      return baseChartOption();
    }

    const months = data.seasonality.months;

    const option: EChartsOption = {
      ...baseChartOption(),
      xAxis: categoryAxis(
        months.map((month) => month.monthName.slice(0, 3)),
        true,
      ),
      yAxis: valueAxis((value) => value.toFixed(0)),
      series: [
        {
          type: 'bar',
          barMaxWidth: 22,
          data: months.map((month) => ({
            value: month.index,
            itemStyle: {
              // Above or below the detrended baseline, not good or bad.
              color: month.index >= 100 ? CHART.accent : CHART.primary,
              borderRadius: month.index >= 100 ? [3, 3, 0, 0] : [0, 0, 3, 3],
            },
          })),
          markLine: {
            silent: true,
            symbol: 'none',
            data: [{ yAxis: 100 }],
            lineStyle: { color: CHART.ink300, type: 'dashed', width: 1 },
            label: {
              formatter: 'trend level (100)',
              position: 'insideEndTop',
              color: CHART.ink500,
              fontSize: 10,
            },
          },
        },
      ],
      tooltip: {
        ...baseChartOption().tooltip,
        formatter: (params: unknown) => {
          const items = params as { name: string; value: number }[];
          const point = items[0];
          const delta = point.value - 100;
          const sign = delta > 0 ? '+' : '';
          return `<strong>${point.name}</strong><br/>Index ${point.value.toFixed(1)}<br/>${sign}${delta.toFixed(1)}% vs trend`;
        },
      },
    };

    return option;
  });

  protected volatilityBadge(className: string | null): string {
    return className === 'VeryHigh' || className === 'High'
      ? 'ps-badge-accent'
      : 'ps-badge-neutral';
  }

  protected pressureBadge(classification: string | null): string {
    if (classification === 'StrongUpward') {
      return 'ps-badge-rise';
    }

    if (classification === 'ModerateUpward') {
      return 'ps-badge-accent';
    }

    if (classification === 'Declining') {
      return 'ps-badge-fall';
    }

    return 'ps-badge-neutral';
  }

  protected insightBadge(severity: string): string {
    if (severity === 'Alert') {
      return 'ps-badge-rise';
    }

    return severity === 'Watch' ? 'ps-badge-accent' : 'ps-badge-neutral';
  }

  /** The name of the historically highest month, or null when seasonality is gated. */
  protected readonly peakMonthName = computed(() => {
    const seasonality = this.summary.hasValue() ? this.summary.value().seasonality : null;

    if (!seasonality?.hasResult || seasonality.peakMonth === null) {
      return null;
    }

    return (
      seasonality.months.find((month) => month.month === seasonality.peakMonth)?.monthName ?? null
    );
  });

  /**
   * The monthly record, newest first, with the month-over-month change and the provincial figure
   * alongside. The rules live in `intelligence.logic` so they can be tested against literal data.
   */
  protected readonly monthlyRecord = computed(() =>
    this.summary.hasValue()
      ? buildMonthlyRecord(this.summary.value().points, this.summary.value().benchmark.points)
      : [],
  );

  protected readonly barLeft = barLeft;
  protected readonly barWidth = barWidth;
  protected readonly barColor = barColor;
  protected readonly trendLabel = trendLabel;

  /** Saves a chart as a PNG, named after what it shows so a folder of them stays readable. */
  protected downloadPriceChart(): void {
    if (!this.summary.hasValue()) {
      return;
    }

    const data = this.summary.value();

    this.priceChartRef()?.download(
      `pricesense-${slugify(data.series.commodityName)}-${slugify(data.series.municipalityName)}-history`,
    );
  }

  protected downloadSeasonalityChart(): void {
    if (!this.summary.hasValue()) {
      return;
    }

    const data = this.summary.value();

    this.seasonalityChartRef()?.download(
      `pricesense-${slugify(data.series.commodityName)}-${slugify(data.series.municipalityName)}-seasonality`,
    );
  }

  protected readonly evidenceEntries = (evidence: Readonly<Record<string, string>>) =>
    Object.entries(evidence);
}
