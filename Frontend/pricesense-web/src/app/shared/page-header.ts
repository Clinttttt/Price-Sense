import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Icon } from './icon';

/**
 * The sticky page header. Sticky because the filter bar it usually contains is
 * what a user reaches for after scrolling a long table.
 */
@Component({
  selector: 'ps-page-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  template: `
    <header class="sticky top-0 z-10 border-b border-ink-200 bg-ink-50/95 backdrop-blur-sm">
      <div class="flex flex-wrap items-end justify-between gap-3 px-6 pt-5 pb-4">
        <div class="flex flex-col gap-1">
          <h1 class="text-xl text-ink-900">{{ title() }}</h1>
          @if (subtitle()) {
            <p class="max-w-2xl text-sm text-ink-500">{{ subtitle() }}</p>
          }
        </div>
        <div class="flex items-end gap-2">
          <ng-content select="[slot=actions]" />
          @if (printable()) {
            <!--
              Printing rather than a generated PDF: the page already states its period, its coverage
              and whether its figures are collected or generated, so the browser's own output carries
              everything a report needs. A second rendering path would be another place for those to
              fall out of step.
            -->
            <button
              type="button"
              class="ps-btn ps-btn-secondary"
              title="Print or save this view as PDF"
              (click)="print()"
            >
              <ps-icon name="printer" [size]="14" />
              Print
            </button>
          }
        </div>
      </div>
      <ng-content select="[slot=filters]" />
    </header>
  `,
})
export class PageHeader {
  readonly title = input.required<string>();
  readonly subtitle = input<string | null>(null);

  /** Whether this page is worth putting on paper. Analytical views are; sign-in is not. */
  readonly printable = input(false);

  protected print(): void {
    window.print();
  }
}
