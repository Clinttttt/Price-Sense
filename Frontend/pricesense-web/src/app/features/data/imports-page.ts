import { HttpClient, httpResource } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthStore } from '@core/auth/auth-store';
import { describeError } from '@core/http/error-interceptor';
import { ReferenceStore } from '@core/reference/reference-store';
import { Icon } from '@shared/icon';
import { PageHeader } from '@shared/page-header';
import { Empty, ErrorPanel, Loading } from '@shared/states';
import { formatDateTime, formatNumber, formatPeriod, humanizeEnum } from '@shared/format';
import { DatasetImport, PaginatedList, PsaSyncResult } from './data.model';

@Component({
  selector: 'app-imports-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, PageHeader, Icon, Loading, ErrorPanel, Empty],
  templateUrl: './imports-page.html',
})
export class ImportsPage {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthStore);
  protected readonly reference = inject(ReferenceStore);

  protected readonly imports = httpResource<PaginatedList<DatasetImport>>(() => '/api/imports');

  protected readonly isSyncing = signal(false);
  protected readonly syncError = signal<string | null>(null);
  protected readonly syncResult = signal<PsaSyncResult | null>(null);

  protected readonly formatNumber = formatNumber;
  protected readonly formatPeriod = formatPeriod;
  protected readonly formatDateTime = formatDateTime;
  protected readonly humanizeEnum = humanizeEnum;

  constructor() {
    void this.reference.load();
  }

  /**
   * Pulls the PSA provincial series.
   *
   * Nine years across more than fifty series takes tens of seconds — the client paces itself under
   * PSA's rate limit — so the button reports progress rather than appearing to hang.
   */
  protected syncPsa(): void {
    if (this.isSyncing()) {
      return;
    }

    this.isSyncing.set(true);
    this.syncError.set(null);
    this.syncResult.set(null);

    this.http.post<PsaSyncResult>('/api/benchmarks/psa/sync', {}).subscribe({
      next: (result) => {
        this.syncResult.set(result);
        this.isSyncing.set(false);
        this.imports.reload();
      },
      error: (error: unknown) => {
        this.syncError.set(describeError(error));
        this.isSyncing.set(false);
      },
    });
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
