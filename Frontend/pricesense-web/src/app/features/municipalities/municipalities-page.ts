import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ReferenceStore } from '@core/reference/reference-store';
import { Metric } from '@shared/figures';
import { Icon } from '@shared/icon';
import { PageHeader } from '@shared/page-header';
import { Loading } from '@shared/states';
import { formatNumber, formatPeriod } from '@shared/format';

@Component({
  selector: 'app-municipalities-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, PageHeader, Metric, Icon, Loading],
  templateUrl: './municipalities-page.html',
})
export class MunicipalitiesPage {
  protected readonly reference = inject(ReferenceStore);

  protected readonly formatNumber = formatNumber;
  protected readonly formatPeriod = formatPeriod;

  constructor() {
    void this.reference.load();
  }

  /**
   * Cluster totals. Labelled as computed in the template, because PSA publishes the five municipal
   * figures individually and does not publish this aggregate.
   */
  protected readonly totals = computed(() => {
    const municipalities = this.reference.municipalities();

    return {
      population: municipalities.reduce((sum, item) => sum + item.population, 0),
      households: municipalities.reduce((sum, item) => sum + item.households, 0),
      landArea: municipalities.reduce((sum, item) => sum + item.landAreaSqKm, 0),
      barangays: municipalities.reduce((sum, item) => sum + item.barangays, 0),
    };
  });

  /** Ordered largest first, so the population bars read as a ranking. */
  protected readonly ranked = computed(() =>
    [...this.reference.municipalities()].sort((a, b) => b.population - a.population),
  );

  protected readonly largestPopulation = computed(() =>
    Math.max(1, ...this.reference.municipalities().map((item) => item.population)),
  );

  protected barWidth(population: number): number {
    return (population / this.largestPopulation()) * 100;
  }

  /** Poverty incidence is worth flagging above the cluster's own midpoint. */
  protected povertyBadge(percent: number): string {
    return percent >= 15 ? 'ps-badge-accent' : 'ps-badge-neutral';
  }
}
