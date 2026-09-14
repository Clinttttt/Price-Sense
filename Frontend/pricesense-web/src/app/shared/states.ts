import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Icon } from './icon';

/** Skeleton rows sized to the content they replace, so the layout does not jump. */
@Component({
  selector: 'ps-loading',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex flex-col gap-2 p-4" role="status" aria-live="polite">
      <span class="sr-only">Loading</span>
      @for (row of rows(); track $index) {
        <div class="ps-skeleton" [style.height.px]="12" [style.width.%]="row"></div>
      }
    </div>
  `,
})
export class Loading {
  readonly lines = input(3);

  // Uneven widths read as text loading; equal bars read as a broken layout.
  protected rows(): number[] {
    const widths = [92, 64, 78, 55, 84];
    return Array.from({ length: this.lines() }, (_, index) => widths[index % widths.length]);
  }
}

@Component({
  selector: 'ps-empty',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  template: `
    <div class="flex flex-col items-center gap-2 px-4 py-10 text-center">
      <span class="text-ink-400"><ps-icon name="search" [size]="20" /></span>
      <p class="text-md font-semibold text-ink-800">{{ title() }}</p>
      @if (detail()) {
        <p class="max-w-sm text-sm text-ink-500">{{ detail() }}</p>
      }
    </div>
  `,
})
export class Empty {
  readonly title = input('No data');
  readonly detail = input<string | null>(null);
}

@Component({
  selector: 'ps-error',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  template: `
    <div class="flex flex-col items-center gap-2 px-4 py-10 text-center" role="alert">
      <span class="text-rise"><ps-icon name="alert" [size]="20" /></span>
      <p class="text-md font-semibold text-ink-800">Could not load this panel</p>
      <p class="max-w-sm text-sm text-ink-500">{{ message() }}</p>
      @if (showRetry()) {
        <button type="button" class="ps-btn ps-btn-secondary mt-1" (click)="retry.emit()">
          Try again
        </button>
      }
    </div>
  `,
})
export class ErrorPanel {
  readonly message = input.required<string>();
  readonly showRetry = input(false);
  readonly retry = output<void>();
}

/**
 * The insufficient-data state.
 *
 * Deliberately distinct from "empty": rows exist, but not enough of them for this
 * particular statistic to mean anything. Saying exactly how many are needed is
 * what makes the gate a feature rather than a dead panel.
 */
@Component({
  selector: 'ps-insufficient',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  template: `
    <div class="flex flex-col items-center gap-2 px-4 py-8 text-center">
      <span class="text-ink-400"><ps-icon name="info" [size]="18" /></span>
      <p class="text-sm font-semibold text-ink-800">Not enough history yet</p>
      <p class="max-w-md text-sm text-ink-500">
        {{ analytic() }} needs at least {{ required() }} monthly observations.
        This series has {{ available() }}.
      </p>
      @if (note()) {
        <p class="max-w-md text-xs text-ink-500">{{ note() }}</p>
      }
    </div>
  `,
})
export class Insufficient {
  readonly analytic = input.required<string>();
  readonly required = input.required<number>();
  readonly available = input.required<number>();
  readonly note = input<string | null>(null);
}
