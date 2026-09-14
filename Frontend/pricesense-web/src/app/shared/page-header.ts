import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * The sticky page header. Sticky because the filter bar it usually contains is
 * what a user reaches for after scrolling a long table.
 */
@Component({
  selector: 'ps-page-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="sticky top-0 z-10 border-b border-ink-200 bg-ink-50/95 backdrop-blur-sm">
      <div class="flex flex-wrap items-end justify-between gap-3 px-6 pt-5 pb-4">
        <div class="flex flex-col gap-1">
          <h1 class="text-xl text-ink-900">{{ title() }}</h1>
          @if (subtitle()) {
            <p class="max-w-2xl text-sm text-ink-500">{{ subtitle() }}</p>
          }
        </div>
        <ng-content select="[slot=actions]" />
      </div>
      <ng-content select="[slot=filters]" />
    </header>
  `,
})
export class PageHeader {
  readonly title = input.required<string>();
  readonly subtitle = input<string | null>(null);
}
