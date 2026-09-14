import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { httpResource } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { ReferenceStore } from '@core/reference/reference-store';
import { Delta, Metric } from '@shared/figures';
import { Icon } from '@shared/icon';
import { PageHeader } from '@shared/page-header';
import { Empty, ErrorPanel, Loading } from '@shared/states';
import { Chart } from '@shared/chart/chart';
import { CHART, baseChartOption, categoryAxis, valueAxis } from '@shared/chart/chart-theme';
import { formatDateTime, formatMoney, formatNumber, formatPeriod, humanizeEnum } from '@shared/format';
import type { EChartsOption } from 'echarts';
import { DashboardOverview } from '@core/analytics/overview.model';
import { CoverageMatrix } from './coverage.model';

@Component({
  selector: 'app-dashboard-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    PageHeader,
    Metric,
    Delta,
    Icon,
    Loading,
    ErrorPanel,
    Empty,
    Chart,
  ],
  templateUrl: './dashboard-page.html',
})
export class DashboardPage {
  private readonly reference = inject(ReferenceStore);

  protected readonly overview = httpResource<DashboardOverview>(() => '/api/dashboard/overview');

  /**
   * Reporting completeness for the latest month, loaded separately from the overview.
   *
   * Its own request because it answers a different question and because a failure here should not blank
   * the dashboard: not knowing how complete the month is, is far less serious than not knowing what
   * moved.
   */
  protected readonly coverageMatrix = httpResource<CoverageMatrix>(
    () => '/api/dataset/coverage-matrix',
  );

  protected readonly formatMoney = formatMoney;
  protected readonly formatNumber = formatNumber;
  protected readonly formatPeriod = formatPeriod;
  protected readonly formatDateTime = formatDateTime;
  protected readonly humanizeEnum = humanizeEnum;

  constructor() {
    void this.reference.load();
  }

  protected readonly coverage = computed(() => this.overview.value()?.coverage ?? null);

  /**
   * Movement chart: the five largest risers and fallers on one axis.
   *
   * A horizontal bar chart because the labels are commodity names, which are too
   * long to sit under vertical bars without rotating them to the point of being
   * unreadable.
   */
  protected readonly movementChart = computed<EChartsOption>(() => {
    const data = this.overview.value();

    if (!data) {
      return baseChartOption();
    }

    const combined = [...data.mostDecreased]
      .filter((item) => item.changePercent < 0)
      .concat([...data.mostIncreased].filter((item) => item.changePercent > 0))
      .sort((a, b) => a.changePercent - b.changePercent);

    // Declared as EChartsOption so the literal is contextually typed. Returning the
    // literal directly makes TypeScript infer a wider shape that no longer matches.
    const option: EChartsOption = {
      ...baseChartOption(),
      grid: { left: 8, right: 40, top: 8, bottom: 8, containLabel: true },
      tooltip: {
        ...baseChartOption().tooltip,
        trigger: 'item',
        formatter: (params: unknown) => {
          const point = params as { name: string; value: number };
          const sign = point.value > 0 ? '+' : '';
          return `<strong>${point.name}</strong><br/>${sign}${point.value.toFixed(1)}% year on year`;
        },
      },
      xAxis: {
        type: 'value',
        axisLine: { show: false },
        axisTick: { show: false },
        splitLine: { lineStyle: { color: CHART.ink100 } },
        axisLabel: { color: CHART.ink500, fontSize: 11, formatter: '{value}%' },
      },
      yAxis: {
        type: 'category',
        data: combined.map((item) => item.commodityName),
        axisLine: { show: false },
        axisTick: { show: false },
        axisLabel: { color: CHART.ink600, fontSize: 11 },
      },
      series: [
        {
          type: 'bar',
          barMaxWidth: 14,
          data: combined.map((item) => ({
            value: Number(item.changePercent.toFixed(1)),
            // Direction is the only thing these two colours are used for.
            itemStyle: {
              color: item.changePercent > 0 ? CHART.rise : CHART.fall,
              borderRadius: item.changePercent > 0 ? [0, 3, 3, 0] : [3, 0, 0, 3],
            },
          })),
          label: {
            show: true,
            position: 'right',
            color: CHART.ink600,
            fontSize: 11,
            formatter: (params) => `${Number(params.value) > 0 ? '+' : ''}${Number(params.value).toFixed(1)}%`,
          },
        },
      ],
    };

    return option;
  });

  /** Volatility ranking. One series, so no legend. */
  protected readonly volatilityChart = computed<EChartsOption>(() => {
    const data = this.overview.value();

    if (!data) {
      return baseChartOption();
    }

    const items = [...data.mostVolatile].sort(
      (a, b) => a.volatilityPercent - b.volatilityPercent,
    );

    const option: EChartsOption = {
      ...baseChartOption(),
      grid: { left: 8, right: 40, top: 8, bottom: 8, containLabel: true },
      tooltip: {
        ...baseChartOption().tooltip,
        trigger: 'item',
        formatter: (params: unknown) => {
          const point = params as { name: string; value: number };
          return `<strong>${point.name}</strong><br/>${point.value.toFixed(2)}% monthly variation`;
        },
      },
      xAxis: {
        type: 'value',
        axisLine: { show: false },
        axisTick: { show: false },
        splitLine: { lineStyle: { color: CHART.ink100 } },
        axisLabel: { color: CHART.ink500, fontSize: 11, formatter: '{value}%' },
      },
      yAxis: {
        type: 'category',
        data: items.map((item) => item.commodityName),
        axisLine: { show: false },
        axisTick: { show: false },
        axisLabel: { color: CHART.ink600, fontSize: 11 },
      },
      series: [
        {
          type: 'bar',
          barMaxWidth: 14,
          itemStyle: { color: CHART.accent, borderRadius: [0, 3, 3, 0] },
          data: items.map((item) => Number(item.volatilityPercent.toFixed(2))),
          label: {
            show: true,
            position: 'right',
            color: CHART.ink600,
            fontSize: 11,
            formatter: (params) => `${Number(params.value).toFixed(1)}%`,
          },
        },
      ],
    };

    return option;
  });

  /**
   * Shading for one coverage cell.
   *
   * Three steps only, and project tokens rather than a colour ramp: the question is "is anything
   * missing", not "rank these towns". A gradient would invite reading precision into a completeness
   * figure that is really just complete, partial, or absent.
   */
  protected coverageTone(percent: number): string {
    if (percent >= 100) {
      return 'bg-primary-soft text-primary';
    }

    if (percent === 0) {
      return 'bg-ink-100 text-ink-400';
    }

    return 'bg-ink-50 text-ink-700';
  }

  protected severityBadge(severity: string): string {
    return severity === 'Severe' || severity === 'High' ? 'ps-badge-rise' : 'ps-badge-neutral';
  }

  /**
   * The single largest year-on-year rise, or null when nothing rose.
   *
   * Read from the movement list the API already ranked rather than re-sorted here, so the headline
   * and the table below it can never disagree.
   */
  protected readonly largestIncrease = computed(() => {
    const items = this.overview.value()?.mostIncreased ?? [];
    const top = items[0];

    return top !== undefined && top.changePercent > 0 ? top : null;
  });

  /** The most volatile commodity, by the same ranking the panel below uses. */
  protected readonly mostVolatile = computed(() => this.overview.value()?.mostVolatile[0] ?? null);

  /** How many of the recent anomalies fall in the two highest severity bands. */
  protected readonly severeAnomalyCount = computed(
    () =>
      (this.overview.value()?.recentAnomalies ?? []).filter(
        (item) => item.severity === 'Severe' || item.severity === 'High',
      ).length,
  );

  protected volatilityBadge(className: string): string {
    return className === 'VeryHigh' || className === 'High'
      ? 'ps-badge-accent'
      : 'ps-badge-neutral';
  }

  // Both chart panels use the same fixed height so the two cards align.
  protected readonly chartHeight = computed(() => 260);

  protected readonly hasMovement = computed(
    () => (this.overview.value()?.mostIncreased.length ?? 0) > 0,
  );
}
