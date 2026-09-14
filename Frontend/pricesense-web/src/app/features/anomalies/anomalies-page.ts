import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { httpResource } from '@angular/common/http';
import { ReferenceStore } from '@core/reference/reference-store';
import { Delta, Metric } from '@shared/figures';
import { Icon } from '@shared/icon';
import { PageHeader } from '@shared/page-header';
import { Empty, ErrorPanel, Loading } from '@shared/states';
import { formatMoney, formatNumber, formatPeriod } from '@shared/format';
import { downloadCsv, toCsv } from '@shared/csv-export';
import { AnomalyReport } from './anomalies.model';

type SeverityFilter = 'all' | 'Severe' | 'High' | 'Moderate';

@Component({
  selector: 'app-anomalies-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [PageHeader, Metric, Delta, Icon, Loading, ErrorPanel, Empty],
  templateUrl: './anomalies-page.html',
})
export class AnomaliesPage {
  protected readonly reference = inject(ReferenceStore);

  protected readonly months = signal(12);
  protected readonly severity = signal<SeverityFilter>('all');
  protected readonly municipalityId = signal<number | 'all'>('all');

  protected readonly formatMoney = formatMoney;
  protected readonly formatNumber = formatNumber;
  protected readonly formatPeriod = formatPeriod;

  /**
   * Filtering happens on the server.
   *
   * The page previously read the dashboard payload and filtered in the browser, which shipped every
   * series' anomalies over the wire to discard most of them. Detection still runs over each series'
   * full history — that is what establishes normal — but only the matching results come back.
   */
  protected readonly report = httpResource<AnomalyReport>(() => {
    const params: Record<string, string | number> = { months: this.months() };
    const municipality = this.municipalityId();

    if (municipality !== 'all') {
      params['municipalityId'] = municipality;
    }

    if (this.severity() !== 'all') {
      params['minimumSeverity'] = this.severity();
    }

    return { url: '/api/analytics/anomalies', params };
  });

  constructor() {
    void this.reference.load();
  }

  protected onMonthsChange(value: string): void {
    this.months.set(Number(value));
  }

  protected onSeverityChange(value: string): void {
    this.severity.set(value as SeverityFilter);
  }

  protected onMunicipalityChange(value: string): void {
    this.municipalityId.set(value === 'all' ? 'all' : Number(value));
  }

  protected readonly anomalies = computed(() =>
    this.report.hasValue() ? this.report.value().anomalies : [],
  );

  /** True when the result list was capped, so a partial view is never read as the whole. */
  protected readonly isTruncated = computed(() => {
    if (!this.report.hasValue()) {
      return false;
    }

    const data = this.report.value();

    return data.anomalies.length < data.totalDetected;
  });

  protected severityBadge(severity: string): string {
    if (severity === 'Severe') {
      return 'ps-badge-rise';
    }

    return severity === 'High' ? 'ps-badge-accent' : 'ps-badge-neutral';
  }

  protected exportAnomalies(): void {
    if (!this.report.hasValue()) {
      return;
    }

    const csv = toCsv(this.report.value().anomalies, [
      { header: 'Period', value: (row) => row.period.slice(0, 7) },
      { header: 'Commodity', value: (row) => row.commodityName },
      { header: 'LocalName', value: (row) => row.localName ?? '' },
      { header: 'Municipality', value: (row) => row.municipalityName },
      { header: 'PreviousPrice', value: (row) => row.previousPrice.toFixed(2) },
      { header: 'Price', value: (row) => row.price.toFixed(2) },
      { header: 'Unit', value: (row) => row.unit },
      { header: 'ChangePercent', value: (row) => row.changePercent.toFixed(2) },
      { header: 'ModifiedZScore', value: (row) => row.modifiedZScore.toFixed(2) },
      { header: 'Severity', value: (row) => row.severity },
      { header: 'IsIqrOutlier', value: (row) => (row.isIqrOutlier ? 'yes' : 'no') },
    ]);

    downloadCsv('pricesense-anomalies.csv', csv);
  }
}
