import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Icon, IconName } from './icon';
import { Direction, directionOf, formatPercent } from './format';

/**
 * A signed percentage change.
 *
 * Colour is paired with an arrow and an explicit sign, never used alone: about 8%
 * of men have some form of colour-vision deficiency, and a red-versus-green number
 * with no other cue is unreadable to them.
 */
@Component({
  selector: 'ps-delta',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  template: `
    @if (value() === null || value() === undefined) {
      <span class="text-sm text-ink-400">—</span>
    } @else {
      <span
        class="inline-flex items-center gap-1 tnum font-medium"
        [class.ps-rise]="direction() === 'rise'"
        [class.ps-fall]="direction() === 'fall'"
        [class.text-ink-500]="direction() === 'flat'"
        [style.font-size.rem]="sizeRem()"
      >
        <ps-icon [name]="icon()" [size]="iconSize()" />
        {{ label() }}
      </span>
    }
  `,
})
export class Delta {
  readonly value = input<number | null | undefined>(null);
  readonly decimals = input(1);
  readonly large = input(false);

  protected readonly direction = computed<Direction>(() => directionOf(this.value()));
  protected readonly label = computed(() => formatPercent(this.value(), this.decimals()));
  protected readonly sizeRem = computed(() => (this.large() ? 0.9375 : 0.8125));
  protected readonly iconSize = computed(() => (this.large() ? 14 : 12));

  protected readonly icon = computed<IconName>(() => {
    const direction = this.direction();

    if (direction === 'rise') {
      return 'arrow-up';
    }

    return direction === 'fall' ? 'arrow-down' : 'minus';
  });
}

/** A labelled figure. The label sits above the value so a row of these aligns. */
@Component({
  selector: 'ps-metric',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex flex-col gap-1">
      <span class="ps-label">{{ label() }}</span>
      <span class="ps-metric" [style.font-size.rem]="compact() ? 1.125 : 1.75">
        {{ value() }}
      </span>
      @if (caption()) {
        <span class="text-xs text-ink-500">{{ caption() }}</span>
      }
    </div>
  `,
})
export class Metric {
  readonly label = input.required<string>();
  readonly value = input.required<string>();
  readonly caption = input<string | null>(null);
  readonly compact = input(false);
}
