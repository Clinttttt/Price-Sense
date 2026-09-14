import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { AuthStore } from '@core/auth/auth-store';
import { describeError } from '@core/http/error-interceptor';
import { Commodity, ReferenceStore } from '@core/reference/reference-store';
import { Metric } from '@shared/figures';
import { Icon } from '@shared/icon';
import { PageHeader } from '@shared/page-header';
import { Empty, Loading } from '@shared/states';
import { formatNumber, formatPeriod, humanizeEnum } from '@shared/format';
import { downloadCsv, slugify, toCsv } from '@shared/csv-export';

/** The categories the API accepts, in the order the monitoring lists use them. */
const CATEGORIES = [
  'Rice',
  'Corn',
  'Rootcrops',
  'Legumes',
  'Condiments',
  'Vegetables',
  'Fruits',
  'CommercialCrops',
  'Meat',
  'Poultry',
  'Eggs',
  'Fish',
  'Other',
] as const;

/** The complete official unit vocabulary. Deliberately not free text. */
const UNITS = ['kg', 'piece', 'litre'] as const;

@Component({
  selector: 'app-catalogue-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, PageHeader, Metric, Icon, Loading, Empty],
  templateUrl: './catalogue-page.html',
})
export class CataloguePage {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthStore);
  protected readonly reference = inject(ReferenceStore);

  protected readonly categories = CATEGORIES;
  protected readonly units = UNITS;

  protected readonly search = signal('');
  protected readonly tierFilter = signal<'all' | 'benchmarked'>('all');

  // Editor state. Null means the panel is closed.
  protected readonly editing = signal<Commodity | null>(null);
  protected readonly isCreating = signal(false);
  protected readonly isSaving = signal(false);
  protected readonly saveError = signal<string | null>(null);
  protected readonly savedMessage = signal<string | null>(null);

  protected readonly formCode = signal('');
  protected readonly formName = signal('');
  protected readonly formCategory = signal<string>('Vegetables');
  protected readonly formUnit = signal<string>('kg');
  protected readonly formIsActive = signal(true);

  protected readonly formatNumber = formatNumber;
  protected readonly formatPeriod = formatPeriod;
  protected readonly humanizeEnum = humanizeEnum;

  constructor() {
    void this.reference.load();
  }

  protected onSearch(value: string): void {
    this.search.set(value);
  }

  protected onTierChange(value: string): void {
    this.tierFilter.set(value === 'benchmarked' ? 'benchmarked' : 'all');
  }

  /** Groups with their commodities filtered; empty groups are dropped so the page has no gaps. */
  protected readonly groups = computed(() => {
    const term = this.search().trim().toLowerCase();
    const benchmarkedOnly = this.tierFilter() === 'benchmarked';

    return this.reference
      .byCategory()
      .map((group) => ({
        ...group,
        commodities: group.commodities.filter((commodity) => {
          if (benchmarkedOnly && commodity.tier !== 'ProvincialBenchmark') {
            return false;
          }

          if (term.length === 0) {
            return true;
          }

          // Code is searchable too: an encoder filling a sheet knows the code, not the full
          // official description.
          return (
            commodity.name.toLowerCase().includes(term) ||
            commodity.code.toLowerCase().includes(term) ||
            (commodity.localName?.toLowerCase().includes(term) ?? false)
          );
        }),
      }))
      .filter((group) => group.commodities.length > 0);
  });

  protected readonly matchCount = computed(() =>
    this.groups().reduce((total, group) => total + group.commodities.length, 0),
  );

  protected readonly unitSummary = computed(() => {
    const units = new Set(this.reference.commodities().map((commodity) => commodity.defaultUnit));

    return [...units].sort().join(' · ');
  });

  protected tierBadge(tier: Commodity['tier']): string {
    return tier === 'ProvincialBenchmark' ? 'ps-badge-primary' : 'ps-badge-neutral';
  }

  protected tierLabel(tier: Commodity['tier']): string {
    if (tier === 'ProvincialBenchmark') {
      return 'PSA benchmark';
    }

    return tier === 'NationalListOnly' ? 'National list' : 'DTI reference';
  }

  protected tierExplanation(tier: Commodity['tier']): string {
    if (tier === 'ProvincialBenchmark') {
      return 'The PSA Retail Price Survey publishes a Surigao del Sur series for this commodity, so a locally collected figure can be checked against a published provincial one.';
    }

    if (tier === 'NationalListOnly') {
      return 'Monitored in the national list, but the Surigao del Sur cell is empty, so no provincial benchmark exists for comparison.';
    }

    return 'Covered by the DTI Suggested Retail Price bulletin, which is national brand-and-pack pricing — a legal reference, not an observation.';
  }

  /** Exports the catalogue as filtered, so it can be circulated as a monitoring reference. */
  protected exportCatalogue(): void {
    const rows = this.groups().flatMap((group) =>
      group.commodities.map((commodity) => ({ group: group.label, commodity })),
    );

    const csv = toCsv(rows, [
      { header: 'Category', value: (row) => row.group },
      { header: 'Code', value: (row) => row.commodity.code },
      { header: 'OfficialDescription', value: (row) => row.commodity.name },
      { header: 'LocalName', value: (row) => row.commodity.localName ?? '' },
      { header: 'Unit', value: (row) => row.commodity.defaultUnit },
      { header: 'MonitoringTier', value: (row) => row.commodity.tier },
      { header: 'PsaSeries', value: (row) => row.commodity.psaLabel ?? '' },
      { header: 'Observations', value: (row) => row.commodity.observationCount },
      { header: 'EarliestPeriod', value: (row) => row.commodity.earliestPeriod?.slice(0, 7) ?? '' },
      { header: 'LatestPeriod', value: (row) => row.commodity.latestPeriod?.slice(0, 7) ?? '' },
    ]);

    downloadCsv('pricesense-monitored-commodities.csv', csv);
  }

  // ── Editor ────────────────────────────────────────────────────────────────────────────────

  protected startCreate(): void {
    this.editing.set(null);
    this.isCreating.set(true);
    this.resetMessages();

    this.formCode.set('');
    this.formName.set('');
    this.formCategory.set('Vegetables');
    this.formUnit.set('kg');
    this.formIsActive.set(true);
  }

  protected startEdit(commodity: Commodity): void {
    this.isCreating.set(false);
    this.editing.set(commodity);
    this.resetMessages();

    this.formCode.set(commodity.code);
    this.formName.set(commodity.name);
    this.formCategory.set(commodity.category);
    this.formUnit.set(commodity.defaultUnit);
    this.formIsActive.set(commodity.isActive);
  }

  protected cancelEdit(): void {
    this.editing.set(null);
    this.isCreating.set(false);
    this.resetMessages();
  }

  protected readonly isEditorOpen = computed(() => this.isCreating() || this.editing() !== null);

  protected save(): void {
    if (this.isSaving()) {
      return;
    }

    this.isSaving.set(true);
    this.resetMessages();

    const body = {
      name: this.formName().trim(),
      category: this.formCategory(),
      defaultUnit: this.formUnit(),
      isActive: this.formIsActive(),
    };

    const target = this.editing();

    // Create posts the code; update does not, because the code is what imports match on and
    // changing it would silently break every future upload that still used the old value.
    const request: Observable<unknown> = target
      ? this.http.put<void>(`/api/commodities/${target.id}`, body)
      : this.http.post<number>('/api/commodities', { ...body, code: this.formCode().trim() });

    request.subscribe({
      next: () => {
        this.savedMessage.set(
          target ? `${body.name} updated.` : `${body.name} added to the catalogue.`,
        );
        this.isSaving.set(false);
        this.editing.set(null);
        this.isCreating.set(false);
        void this.reference.load(true);
      },
      error: (error: unknown) => {
        this.saveError.set(describeError(error));
        this.isSaving.set(false);
      },
    });
  }

  private resetMessages(): void {
    this.saveError.set(null);
    this.savedMessage.set(null);
  }
}
