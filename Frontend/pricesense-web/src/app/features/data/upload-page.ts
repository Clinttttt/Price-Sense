import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { environment } from '@env/environment';
import { describeError } from '@core/http/error-interceptor';
import { ReferenceStore } from '@core/reference/reference-store';
import { Metric } from '@shared/figures';
import { Icon } from '@shared/icon';
import { PageHeader } from '@shared/page-header';
import { formatNumber, formatPeriod, humanizeEnum } from '@shared/format';
import { ImportResult } from './data.model';

/** The month after the latest full month, which is the one most likely being collected. */
function defaultSheetPeriod(): string {
  const now = new Date();
  const target = new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), 1));

  return `${target.getUTCFullYear()}-${String(target.getUTCMonth() + 1).padStart(2, '0')}`;
}

@Component({
  selector: 'app-upload-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, PageHeader, Metric, Icon],
  templateUrl: './upload-page.html',
})
export class UploadPage {
  private readonly http = inject(HttpClient);
  protected readonly reference = inject(ReferenceStore);

  protected readonly file = signal<File | null>(null);
  protected readonly sourceProvider = signal('');
  protected readonly datasetVersion = signal('');
  protected readonly overwrite = signal(false);

  /** Collection-sheet options. Blank means every municipality in one sheet. */
  protected readonly sheetMunicipalityId = signal<number | ''>('');
  protected readonly sheetPeriod = signal(defaultSheetPeriod());

  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly result = signal<ImportResult | null>(null);

  protected readonly formatNumber = formatNumber;
  protected readonly formatPeriod = formatPeriod;
  protected readonly humanizeEnum = humanizeEnum;

  protected onSheetMunicipalityChange(value: string): void {
    this.sheetMunicipalityId.set(value === '' ? '' : Number(value));
  }

  protected onSheetPeriodChange(value: string): void {
    this.sheetPeriod.set(value);
  }

  /**
   * The download URL for a pre-filled collection sheet.
   *
   * A plain link rather than an HttpClient call: the response is a file download, and letting the
   * browser handle it keeps the Content-Disposition filename the server chose. It also means the
   * `apiInterceptor` is bypassed, so the base URL is applied here instead.
   */
  protected readonly collectionSheetUrl = computed(() => {
    const params = new URLSearchParams();
    const municipality = this.sheetMunicipalityId();
    const period = this.sheetPeriod();

    if (municipality !== '') {
      params.set('municipalityId', String(municipality));
    }

    if (period) {
      // The month input gives YYYY-MM; the API normalises any day to the first of the month.
      params.set('period', `${period}-01`);
    }

    return `${environment.apiBaseUrl}/api/imports/template?${params.toString()}`;
  });

  protected readonly blankTemplateUrl = `${environment.apiBaseUrl}/api/imports/template?variant=blank`;

  protected onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.file.set(input.files?.[0] ?? null);
    this.result.set(null);
    this.errorMessage.set(null);
  }

  protected submit(): void {
    const file = this.file();

    if (!file || this.isSubmitting()) {
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);
    this.result.set(null);

    const body = new FormData();
    body.append('file', file, file.name);

    const params = {
      sourceProvider: this.sourceProvider().trim() || 'Unspecified',
      datasetVersion: this.datasetVersion().trim() || 'n/a',
      mode: this.overwrite() ? 'Overwrite' : 'SkipDuplicates',
    };

    this.http.post<ImportResult>('/api/imports/csv', body, { params }).subscribe({
      next: (result) => {
        this.result.set(result);
        this.isSubmitting.set(false);
        // Coverage counts on the data page are now stale.
        void this.reference.load(true);
      },
      error: (error: unknown) => {
        this.errorMessage.set(describeError(error));
        this.isSubmitting.set(false);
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

    return 'ps-badge-accent';
  }
}
