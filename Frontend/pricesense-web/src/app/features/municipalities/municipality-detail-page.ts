import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { httpResource } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { ReferenceStore } from '@core/reference/reference-store';
import { Delta, Metric } from '@shared/figures';
import { Icon } from '@shared/icon';
import { PageHeader } from '@shared/page-header';
import { Empty, ErrorPanel, Loading } from '@shared/states';
import { Chart } from '@shared/chart/chart';
import { CHART, baseChartOption, categoryAxis, valueAxis } from '@shared/chart/chart-theme';
import { formatMoney, formatNumber, formatPeriod, formatPeriodLong, humanizeEnum } from '@shared/format';
import { downloadCsv, slugify, toCsv } from '@shared/csv-export';
import type { EChartsOption } from 'echarts';
import { MunicipalityProfile } from './municipality.model';

type StandingSort = 'category' | 'cheapest' | 'dearest' | 'vsProvince';

@Component({
  selector: 'app-municipality-detail-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, PageHeader, Metric, Delta, Icon, Loading, ErrorPanel, Empty, Chart],
  templateUrl: './municipality-detail-page.html',
})
export class MunicipalityDetailPage {
  /** Bound from the ':slug' route parameter by withComponentInputBinding(). */
  readonly slug = input.required<string>();

  protected readonly reference = inject(ReferenceStore);

  private readonly levelChartRef = viewChild<Chart>('levelChartRef');
  private readonly categoryChartRef = viewChild<Chart>('categoryChartRef');

  protected readonly from = signal('');
  protected readonly to = signal('');
  protected readonly standingSort = signal<StandingSort>('category');

  protected readonly formatMoney = formatMoney;
  protected readonly formatNumber = formatNumber;
  protected readonly formatPeriod = formatPeriod;
  protected readonly formatPeriodLong = formatPeriodLong;
  protected readonly humanizeEnum = humanizeEnum;

  protected readonly profile = httpResource<MunicipalityProfile>(() => {
    const slug = this.slug();

    if (!slug) {
      return undefined;
    }

    const params: Record<string, string> = {};

    if (this.from()) {
      params['from'] = `${this.from()}-01`;
    }

    if (this.to()) {
      params['to'] = `${this.to()}-01`;
    }

    return { url: `/api/municipalities/${slug}/profile`, params };
  });

  constructor() {
    void this.reference.load();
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

  protected onSortChange(value: string): void {
    this.standingSort.set(value as StandingSort);
  }

  /**
   * Price level against the published provincial series.
   *
   * The cluster line is deliberately not plotted. Each commodity is indexed to its own base, which
   * cancels any constant price difference between municipalities — so on indexed change the five towns
   * move almost identically and two overlapping lines would look like a rendering fault. Position
   * within the cluster is measured on price levels instead, in the standings panel below, where it
   * genuinely differs.
   */
  protected readonly levelChart = computed<EChartsOption>(() => {
    if (!this.profile.hasValue()) {
      return baseChartOption();
    }

    const data = this.profile.value();
    const labels = data.priceLevel.map((point) => formatPeriod(point.period));

    const provincialByPeriod = new Map(
      data.provincialPriceLevel.map((point) => [formatPeriod(point.period), point.index]),
    );

    const provincial: (number | null)[] = labels.map(
      (label) => provincialByPeriod.get(label) ?? null,
    );

    const hasProvincial = provincial.some((value) => value !== null);

    const option: EChartsOption = {
      ...baseChartOption(),
      xAxis: categoryAxis(labels),
      yAxis: valueAxis((value) => value.toFixed(0)),
      series: [
        {
          name: data.municipality.name,
          type: 'line',
          data: data.priceLevel.map((point) => point.index),
          symbol: 'none',
          lineStyle: { color: CHART.primary, width: 2 },
          itemStyle: { color: CHART.primary },
          areaStyle: { color: CHART.primarySoft },
        },
        ...(hasProvincial
          ? [
              {
                name: 'Surigao del Sur (PSA)',
                type: 'line' as const,
                data: provincial,
                symbol: 'none' as const,
                connectNulls: true,
                lineStyle: { color: CHART.ink500, width: 1.5, type: 'dotted' as const },
                itemStyle: { color: CHART.ink500 },
              },
            ]
          : []),
      ],
      legend: {
        show: hasProvincial,
        bottom: 0,
        icon: 'roundRect',
        itemWidth: 10,
        itemHeight: 3,
        itemGap: 16,
        textStyle: { color: CHART.ink500, fontSize: 11, fontFamily: CHART.font },
        data: [data.municipality.name, 'Surigao del Sur (PSA)'],
      },
      grid: { left: 8, right: 12, top: 12, bottom: hasProvincial ? 28 : 8, containLabel: true },
      tooltip: {
        ...baseChartOption().tooltip,
        valueFormatter: (value: unknown) =>
          typeof value === 'number' ? value.toFixed(1) : '—',
      },
    };

    return option;
  });

  /** Category movement as a horizontal bar, because category names are too long for vertical bars. */
  protected readonly categoryChart = computed<EChartsOption>(() => {
    if (!this.profile.hasValue()) {
      return baseChartOption();
    }

    const categories = [...this.profile.value().categories].sort(
      (a, b) => a.changePercent - b.changePercent,
    );

    const option: EChartsOption = {
      ...baseChartOption(),
      grid: { left: 8, right: 44, top: 8, bottom: 8, containLabel: true },
      xAxis: {
        type: 'value',
        axisLine: { show: false },
        axisTick: { show: false },
        splitLine: { lineStyle: { color: CHART.ink100 } },
        axisLabel: { color: CHART.ink500, fontSize: 11, formatter: '{value}%' },
      },
      yAxis: {
        type: 'category',
        data: categories.map((category) => humanizeEnum(category.category)),
        axisLine: { show: false },
        axisTick: { show: false },
        axisLabel: { color: CHART.ink600, fontSize: 11 },
      },
      series: [
        {
          type: 'bar',
          barMaxWidth: 16,
          data: categories.map((category) => ({
            value: Number(category.changePercent.toFixed(1)),
            itemStyle: {
              // Direction only, which is what these two colours are for.
              color: category.changePercent >= 0 ? CHART.rise : CHART.fall,
              borderRadius: category.changePercent >= 0 ? [0, 3, 3, 0] : [3, 0, 0, 3],
            },
          })),
          label: {
            show: true,
            position: 'right',
            color: CHART.ink600,
            fontSize: 11,
            formatter: (params) =>
              `${Number(params.value) > 0 ? '+' : ''}${Number(params.value).toFixed(1)}%`,
          },
        },
      ],
      tooltip: {
        ...baseChartOption().tooltip,
        trigger: 'item',
        formatter: (params: unknown) => {
          const point = params as { name: string; value: number };
          const sign = point.value > 0 ? '+' : '';
          return `<strong>${point.name}</strong><br/>${sign}${point.value.toFixed(1)}% over the range`;
        },
      },
    };

    return option;
  });

  protected readonly sortedStandings = computed(() => {
    if (!this.profile.hasValue()) {
      return [];
    }

    const rows = [...this.profile.value().standings];

    switch (this.standingSort()) {
      case 'cheapest':
        return rows.sort((a, b) => a.deviationFromClusterPercent - b.deviationFromClusterPercent);
      case 'dearest':
        return rows.sort((a, b) => b.deviationFromClusterPercent - a.deviationFromClusterPercent);
      case 'vsProvince':
        return rows.sort(
          (a, b) => (b.deviationFromProvincePercent ?? -999) - (a.deviationFromProvincePercent ?? -999),
        );
      default:
        return rows.sort(
          (a, b) => a.category.localeCompare(b.category) || a.commodityName.localeCompare(b.commodityName),
        );
    }
  });

  protected rankBadge(rank: number, of: number): string {
    if (rank === 1) {
      return 'ps-badge-fall';
    }

    return rank === of && of > 1 ? 'ps-badge-rise' : 'ps-badge-neutral';
  }

  protected bandBadge(band: string): string {
    if (band === 'VeryHigh' || band === 'StrongUpward') {
      return 'ps-badge-rise';
    }

    if (band === 'High' || band === 'ModerateUpward') {
      return 'ps-badge-accent';
    }

    if (band === 'Declining') {
      return 'ps-badge-fall';
    }

    return 'ps-badge-neutral';
  }

  protected severityBadge(severity: string): string {
    if (severity === 'Severe') {
      return 'ps-badge-rise';
    }

    return severity === 'High' ? 'ps-badge-accent' : 'ps-badge-neutral';
  }

  protected downloadLevelChart(): void {
    if (this.profile.hasValue()) {
      this.levelChartRef()?.download(
        `pricesense-${slugify(this.profile.value().municipality.name)}-price-level`,
      );
    }
  }

  protected downloadCategoryChart(): void {
    if (this.profile.hasValue()) {
      this.categoryChartRef()?.download(
        `pricesense-${slugify(this.profile.value().municipality.name)}-categories`,
      );
    }
  }

  protected exportStandings(): void {
    if (!this.profile.hasValue()) {
      return;
    }

    const data = this.profile.value();

    const csv = toCsv(this.sortedStandings(), [
      { header: 'Commodity', value: (row) => row.commodityName },
      { header: 'LocalName', value: (row) => row.localName ?? '' },
      { header: 'Category', value: (row) => row.category },
      { header: 'Municipality', value: () => data.municipality.name },
      { header: 'Period', value: () => data.coverage.latestPeriod?.slice(0, 7) ?? '' },
      { header: 'Price', value: (row) => row.price.toFixed(2) },
      { header: 'Unit', value: (row) => row.unit },
      { header: 'RankAcrossMunicipalities', value: (row) => `${row.rank} of ${row.ofMunicipalities}` },
      { header: 'VsClusterPercent', value: (row) => row.deviationFromClusterPercent.toFixed(2) },
      { header: 'ProvincialPrice', value: (row) => row.provincialPrice?.toFixed(2) ?? '' },
      {
        header: 'VsProvincePercent',
        value: (row) => row.deviationFromProvincePercent?.toFixed(2) ?? '',
      },
    ]);

    downloadCsv(`pricesense-${slugify(data.municipality.name)}-standings.csv`, csv);
  }
}
