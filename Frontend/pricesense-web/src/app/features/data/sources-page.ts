import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { httpResource } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { ReferenceStore } from '@core/reference/reference-store';
import { Metric } from '@shared/figures';
import { Icon } from '@shared/icon';
import { PageHeader } from '@shared/page-header';
import { formatDateTime, formatNumber, formatPeriod } from '@shared/format';
import { DatasetImport, PaginatedList } from './data.model';
import { NOT_SOURCED, SOURCE_GROUPS, SourceKind } from './sources.data';

@Component({
  selector: 'app-sources-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, PageHeader, Metric, Icon],
  templateUrl: './sources-page.html',
})
export class SourcesPage {
  protected readonly reference = inject(ReferenceStore);

  protected readonly groups = SOURCE_GROUPS;
  protected readonly notSourced = NOT_SOURCED;

  protected readonly formatNumber = formatNumber;
  protected readonly formatPeriod = formatPeriod;
  protected readonly formatDateTime = formatDateTime;

  private readonly imports = httpResource<PaginatedList<DatasetImport>>(() => '/api/imports');

  constructor() {
    void this.reference.load();
  }

  /**
   * The live state of the one external source, so the page reports what was actually retrieved rather
   * than what is supposed to be available. A benchmark nobody has synced should say so.
   */
  protected readonly psaSync = computed(() => {
    if (!this.imports.hasValue()) {
      return null;
    }

    const runs = this.imports
      .value()
      .items.filter((item) => item.sourceProvider.includes('PSA OpenSTAT'));

    if (runs.length === 0) {
      return null;
    }

    // Newest first from the API, so the head is the most recent run.
    const latest = runs[0];

    return {
      retrievedAt: latest.importedAt,
      coverageStart: latest.coverageStart,
      coverageEnd: latest.coverageEnd,
      runs: runs.length,
    };
  });

  protected readonly syntheticImport = computed(() => {
    if (!this.imports.hasValue()) {
      return null;
    }

    return (
      this.imports.value().items.find((item) => item.sourceProvider.includes('Synthetic')) ?? null
    );
  });

  protected readonly totalSources = computed(() =>
    this.groups.reduce((total, group) => total + group.sources.length, 0),
  );

  protected kindLabel(kind: SourceKind): string {
    if (kind === 'primary') {
      return 'Primary source';
    }

    return kind === 'access-route' ? 'Access route' : 'Published method';
  }

  protected kindBadge(kind: SourceKind): string {
    return kind === 'primary' ? 'ps-badge-primary' : 'ps-badge-neutral';
  }

  /** The publisher's domain, shown so a reader can see where a link goes before following it. */
  protected domain(url: string): string {
    try {
      return new URL(url).hostname.replace(/^www\./, '');
    } catch {
      return url;
    }
  }
}
