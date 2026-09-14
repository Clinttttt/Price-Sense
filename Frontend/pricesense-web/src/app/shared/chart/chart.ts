import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  OnDestroy,
  afterNextRender,
  effect,
  inject,
  input,
} from '@angular/core';
import * as echarts from 'echarts/core';
import { BarChart, LineChart } from 'echarts/charts';
import {
  GridComponent,
  LegendComponent,
  MarkAreaComponent,
  MarkLineComponent,
  TooltipComponent,
} from 'echarts/components';
import { CanvasRenderer } from 'echarts/renderers';
import type { EChartsOption } from 'echarts';
import { CHART } from './chart-theme';

// Registering only what is used keeps the bundle to the chart types this app draws
// rather than importing the whole library.
echarts.use([
  LineChart,
  BarChart,
  GridComponent,
  TooltipComponent,
  LegendComponent,
  MarkLineComponent,
  MarkAreaComponent,
  CanvasRenderer,
]);

/**
 * Renders an ECharts option set and keeps it sized to its container.
 *
 * The whole imperative lifecycle — init, update, resize, dispose — is contained
 * here so no page has to know ECharts exists beyond building an option object.
 */
@Component({
  selector: 'ps-chart',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '',
  styles: `
    :host {
      display: block;
      width: 100%;
    }
  `,
})
export class Chart implements OnDestroy {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly option = input.required<EChartsOption>();
  readonly height = input(260);

  private instance: echarts.ECharts | null = null;
  private observer: ResizeObserver | null = null;

  constructor() {
    afterNextRender(() => {
      this.instance = echarts.init(this.host.nativeElement, undefined, {
        renderer: 'canvas',
      });

      this.instance.setOption(this.option());

      // A chart in a responsive grid must follow its container, not the window:
      // a sidebar collapse resizes the element without resizing the window.
      this.observer = new ResizeObserver(() => this.instance?.resize());
      this.observer.observe(this.host.nativeElement);
    });

    effect(() => {
      const option = this.option();

      // notMerge, so removing a series actually removes it instead of leaving the
      // previous one drawn underneath.
      this.instance?.setOption(option, { notMerge: true });
    });

    effect(() => {
      this.host.nativeElement.style.height = `${this.height()}px`;
      this.instance?.resize();
    });
  }

  ngOnDestroy(): void {
    this.observer?.disconnect();
    this.instance?.dispose();
  }

  /**
   * Exports the rendered chart as a PNG.
   *
   * A white background is forced rather than inherited: the surface is white in the interface, but a
   * transparent PNG dropped into a document or a slide with a dark background renders the ink-coloured
   * axes and labels invisible. The 2× pixel ratio keeps the text legible when the image is scaled up
   * in a report.
   */
  download(fileName: string): void {
    if (!this.instance) {
      return;
    }

    const url = this.instance.getDataURL({
      type: 'png',
      pixelRatio: 2,
      backgroundColor: CHART.white,
    });

    const link = document.createElement('a');
    link.href = url;
    link.download = fileName.endsWith('.png') ? fileName : `${fileName}.png`;
    link.style.display = 'none';

    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
  }
}
