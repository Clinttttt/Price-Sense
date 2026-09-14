import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { httpResource } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { Metric } from '@shared/figures';
import { Icon } from '@shared/icon';
import { PageHeader } from '@shared/page-header';
import { Empty, ErrorPanel, Loading } from '@shared/states';
import { formatDateTime, formatMoney, formatNumber, formatPeriod, humanizeEnum } from '@shared/format';
import { downloadCsv, toCsv } from '@shared/csv-export';
import { DatasetImportDetail, Observation, PaginatedList } from './data.model';

@Component({
  selector: 'app-import-detail-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, PageHeader, Metric, Icon, Loading, ErrorPanel, Empty],
  templateUrl: './import-detail-page.html',
})
export class ImportDetailPage {
  /** Bound from the route by withComponentInputBinding(). */
  readonly importId = input.required<string>();

  protected readonly page = signal(1);

  protected readonly detail = httpResource<DatasetImportDetail>(
    () => `/api/imports/${this.importId()}`,
  );

  /**
   * The observations this import is currently responsible for.
   *
   * "Currently" is the important word: a later import running in overwrite mode reassigns a row, so
   * this is the live attribution rather than a record of what the file once contained. That is why the
   * count here can differ from the accepted-rows figure, and why both are shown.
   */
  protected readonly observations = httpResource<PaginatedList<Observation>>(() => ({
    url: '/api/observations',
    params: { datasetImportId: this.importId(), page: this.page(), pageSize: 50 },
  }));

  protected readonly formatNumber = formatNumber;
  protected readonly formatMoney = formatMoney;
  protected readonly formatPeriod = formatPeriod;
  protected readonly formatDateTime = formatDateTime;
  protected readonly humanizeEnum = humanizeEnum;

  protected readonly rows = computed(() =>
    this.observations.hasValue() ? this.observations.value().items : [],
  );

  protected readonly pageInfo = computed(() => {
    if (!this.observations.hasValue()) {
      return null;
    }

    const value = this.observations.value();

    return {
      page: value.page,
      totalPages: value.totalPages,
      totalCount: value.totalCount,
      hasPrevious: value.hasPreviousPage,
      hasNext: value.hasNextPage,
    };
  });

  protected nextPage(): void {
    if (this.pageInfo()?.hasNext) {
      this.page.update((current) => current + 1);
    }
  }

  protected previousPage(): void {
    if (this.pageInfo()?.hasPrevious) {
      this.page.update((current) => Math.max(1, current - 1));
    }
  }

  protected exportRows(): void {
    const csv = toCsv(this.rows(), [
      { header: 'Period', value: (row) => row.period.slice(0, 7) },
      { header: 'Commodity', value: (row) => row.commodityName },
      { header: 'Municipality', value: (row) => row.municipalityName },
      { header: 'Price', value: (row) => row.price.toFixed(2) },
      { header: 'Unit', value: (row) => row.unit },
      { header: 'SourceProvider', value: (row) => row.sourceProvider ?? '' },
    ]);

    downloadCsv(`pricesense-import-${this.importId().slice(0, 8)}-rows.csv`, csv);
  }

  protected statusBadge(status: string): string {
    if (status === 'Completed') {
      return 'ps-badge-fall';
    }

    if (status === 'Failed') {
      return 'ps-badge-rise';
    }

    return status === 'CompletedWithErrors' ? 'ps-badge-accent' : 'ps-badge-neutral';
  }
}
