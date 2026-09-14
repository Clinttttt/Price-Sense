import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export type IconName =
  | 'printer'
  | 'dashboard'
  | 'explore'
  | 'compare'
  | 'alert'
  | 'database'
  | 'arrow-up'
  | 'arrow-down'
  | 'arrow-right'
  | 'minus'
  | 'info'
  | 'upload'
  | 'search'
  | 'check'
  | 'close'
  | 'signout'
  | 'download'
  | 'list'
  | 'map'
  | 'external';

/**
 * A small hand-drawn icon set on a 16px grid.
 *
 * Inline SVG rather than an icon font or emoji: emoji render differently on every
 * platform and carry a tone this interface should not have, and a font would be a
 * network request plus a flash of missing glyphs. Icons inherit `currentColor`, so
 * they cannot introduce a colour outside the palette.
 */
@Component({
  selector: 'ps-icon',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <svg
      [attr.width]="size()"
      [attr.height]="size()"
      viewBox="0 0 16 16"
      fill="none"
      stroke="currentColor"
      [attr.stroke-width]="strokeWidth()"
      stroke-linecap="round"
      stroke-linejoin="round"
      aria-hidden="true"
      focusable="false"
    >
      <path [attr.d]="path()" />
    </svg>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      flex: none;
    }
  `,
})
export class Icon {
  readonly name = input.required<IconName>();
  readonly size = input(16);
  readonly strokeWidth = input(1.5);

  protected readonly path = computed(() => PATHS[this.name()]);
}

const PATHS: Record<IconName, string> = {
  dashboard: 'M2 2.5h5v4.5H2zM9 2.5h5v7H9zM2 9.5h5v4H2zM9 12h5v1.5H9z',
  explore: 'M2 13V6.5M6 13V3M10 13v-4.5M14 13V5',
  compare: 'M3 13V7M8 13V4M13 13V9M1.5 13h13',
  alert: 'M8 2.5 14.5 13h-13zM8 6.5v3M8 11.2v.3',
  database: 'M2.5 4c0-1 2.5-1.8 5.5-1.8S13.5 3 13.5 4v8c0 1-2.5 1.8-5.5 1.8S2.5 13 2.5 12zM2.5 4c0 1 2.5 1.8 5.5 1.8S13.5 5 13.5 4M2.5 8c0 1 2.5 1.8 5.5 1.8S13.5 9 13.5 8',
  'arrow-up': 'M8 13V3M4 7l4-4 4 4',
  'arrow-down': 'M8 3v10M4 9l4 4 4-4',
  'arrow-right': 'M3 8h10M9 4l4 4-4 4',
  minus: 'M3.5 8h9',
  info: 'M8 1.75a6.25 6.25 0 1 0 0 12.5 6.25 6.25 0 0 0 0-12.5M8 7.25v4M8 4.9v.3',
  upload: 'M8 11V2.5M4.5 6 8 2.5 11.5 6M2.5 11v1.5a1 1 0 0 0 1 1h9a1 1 0 0 0 1-1V11',
  search: 'M7 11.5a4.5 4.5 0 1 0 0-9 4.5 4.5 0 0 0 0 9M10.4 10.4 14 14',
  check: 'M3 8.5 6.25 12 13 4.5',
  close: 'M4 4l8 8M12 4l-8 8',
  signout: 'M6 13.5H3.5a1 1 0 0 1-1-1v-9a1 1 0 0 1 1-1H6M10 11l3-3-3-3M13 8H6.5',
  download: 'M8 2.5V11M4.5 7.5 8 11l3.5-3.5M2.5 13.5h11',
  printer: 'M4.5 6V2.5h7V6M4.5 11.5H3a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h10a1 1 0 0 1 1 1v3.5a1 1 0 0 1-1 1h-1.5M4.5 9.5h7v4h-7z',
  list: 'M5.5 4h8M5.5 8h8M5.5 12h8M2.75 4h.01M2.75 8h.01M2.75 12h.01',
  map: 'M6 2.5 2.5 4v9.5L6 12l4 1.5 3.5-1.5V2.5L10 4zM6 2.5V12M10 4v9.5',
  external: 'M9 2.5h4.5V7M13.5 2.5 7.5 8.5M11 9.5v3a1 1 0 0 1-1 1H3.5a1 1 0 0 1-1-1V6a1 1 0 0 1 1-1h3',
};
