import type { EChartsOption } from 'echarts';

/**
 * Chart tokens, mirroring the CSS design tokens.
 *
 * Duplicated as literals because ECharts renders to canvas and cannot read CSS
 * custom properties. Any change here must be mirrored in `styles.css`.
 */
export const CHART = {
  primary: '#155E75',
  primarySoft: 'rgba(21, 94, 117, 0.10)',
  accent: '#B45309',
  accentSoft: 'rgba(180, 83, 9, 0.10)',
  rise: '#B42318',
  fall: '#067647',
  ink900: '#101828',
  ink600: '#4B5563',
  ink500: '#6B7280',
  ink300: '#CBD1DA',
  ink200: '#E3E6EB',
  ink100: '#EEF0F4',
  white: '#FFFFFF',
  font: "'Inter Variable', Inter, system-ui, sans-serif",
} as const;

/** The comparison series order: primary, then accent, then muted ink steps. */
export const SERIES_COLORS: readonly string[] = [
  CHART.primary,
  CHART.accent,
  '#4B7F91',
  '#8A6A3F',
  '#7C8794',
];

/**
 * Shared chart defaults.
 *
 * Everything removed here is removed on purpose: vertical gridlines, axis lines,
 * axis ticks, and the default drop shadow are chart junk that competes with the
 * data. What is kept is a single set of light horizontal gridlines, because
 * reading a value off a line chart needs them.
 */
export function baseChartOption(): EChartsOption {
  return {
    animationDuration: 240,
    textStyle: {
      fontFamily: CHART.font,
      fontSize: 11,
      color: CHART.ink600,
    },
    grid: {
      left: 8,
      right: 12,
      top: 16,
      bottom: 4,
      containLabel: true,
    },
    tooltip: {
      trigger: 'axis',
      backgroundColor: CHART.white,
      borderColor: CHART.ink200,
      borderWidth: 1,
      padding: [8, 10],
      textStyle: { color: CHART.ink900, fontSize: 12, fontFamily: CHART.font },
      // A vertical guide line reads more precisely than a shaded band.
      axisPointer: {
        type: 'line',
        lineStyle: { color: CHART.ink300, width: 1, type: 'dashed' },
      },
      extraCssText: 'box-shadow: 0 4px 16px -4px rgba(16,24,40,0.14); border-radius: 6px;',
    },
  };
}

/**
 * X axis for a monthly time series.
 *
 * `boundaryGap` is a parameter rather than something callers override by spreading:
 * the axis union type widens when spread, and `boundaryGap` means different things
 * on a line (false, points sit on the ticks) and a bar (true, bars sit between).
 */
export function categoryAxis(
  labels: readonly string[],
  boundaryGap = false,
): EChartsOption['xAxis'] {
  return {
    type: 'category',
    data: [...labels],
    boundaryGap,
    axisLine: { show: false },
    axisTick: { show: false },
    splitLine: { show: false },
    axisLabel: {
      color: CHART.ink500,
      fontSize: 11,
      // Dense monthly series would otherwise overprint their own labels.
      hideOverlap: true,
      margin: 10,
    },
  };
}

/** Y axis for a price or index value. */
export function valueAxis(formatter?: (value: number) => string): EChartsOption['yAxis'] {
  return {
    type: 'value',
    scale: true,
    axisLine: { show: false },
    axisTick: { show: false },
    splitLine: { lineStyle: { color: CHART.ink100, width: 1 } },
    axisLabel: {
      color: CHART.ink500,
      fontSize: 11,
      margin: 8,
      formatter: formatter ? (value: number) => formatter(value) : undefined,
    },
  };
}
