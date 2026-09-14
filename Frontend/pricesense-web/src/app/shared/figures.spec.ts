import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Delta, Metric } from './figures';

describe('Delta', () => {
  let fixture: ComponentFixture<Delta>;

  async function render(value: number | null): Promise<string> {
    fixture = TestBed.createComponent(Delta);
    fixture.componentRef.setInput('value', value);
    await fixture.whenStable();

    return (fixture.nativeElement as HTMLElement).textContent?.trim() ?? '';
  }

  it('shows a plus sign for an increase', async () => {
    // The sign is what makes direction readable without colour.
    expect(await render(6.8)).toContain('+6.8%');
  });

  it('shows a minus sign for a decrease', async () => {
    expect(await render(-6.8)).toContain('-6.8%');
  });

  it('renders a dash for a missing value rather than zero', async () => {
    // Zero would claim "no change"; a dash correctly says "not comparable".
    expect(await render(null)).toBe('—');
  });

  /**
   * The accessibility rule the design system states: direction is never conveyed by colour alone.
   * Roughly 8% of men have some colour-vision deficiency, for whom a red-versus-green number with no
   * other cue is unreadable. Each direction must therefore carry a distinct arrow glyph as well.
   */
  it('pairs colour with a direction arrow, never colour alone', async () => {
    for (const [value, expectedClass] of [
      [6.8, 'ps-rise'],
      [-6.8, 'ps-fall'],
    ] as const) {
      fixture = TestBed.createComponent(Delta);
      fixture.componentRef.setInput('value', value);
      await fixture.whenStable();

      const element = fixture.nativeElement as HTMLElement;
      const span = element.querySelector('span');

      expect(span?.classList.contains(expectedClass)).toBe(true);

      // An inline SVG arrow accompanies the colour.
      expect(element.querySelector('svg')).not.toBeNull();
      expect(element.querySelector('svg')?.getAttribute('aria-hidden')).toBe('true');
    }
  });

  it('treats a value inside the dead-band as flat and neutral', async () => {
    fixture = TestBed.createComponent(Delta);
    fixture.componentRef.setInput('value', 0.01);
    await fixture.whenStable();

    const span = (fixture.nativeElement as HTMLElement).querySelector('span');

    // Neither rise nor fall: a rounding-scale change must not be drawn as a movement.
    expect(span?.classList.contains('ps-rise')).toBe(false);
    expect(span?.classList.contains('ps-fall')).toBe(false);
  });

  it('honours the decimals input', async () => {
    fixture = TestBed.createComponent(Delta);
    fixture.componentRef.setInput('value', 6.789);
    fixture.componentRef.setInput('decimals', 2);
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('+6.79%');
  });
});

describe('Metric', () => {
  it('renders the label, value and caption', async () => {
    const fixture = TestBed.createComponent(Metric);
    fixture.componentRef.setInput('label', 'Latest price');
    fixture.componentRef.setInput('value', '\u20B158.20');
    fixture.componentRef.setInput('caption', 'as of August 2026');
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Latest price');
    expect(text).toContain('\u20B158.20');
    expect(text).toContain('as of August 2026');
  });

  it('omits the caption element when none is given', async () => {
    const fixture = TestBed.createComponent(Metric);
    fixture.componentRef.setInput('label', 'Commodities');
    fixture.componentRef.setInput('value', '58');
    await fixture.whenStable();

    // Three spans would mean an empty caption is rendered, which would misalign a row of metrics.
    expect((fixture.nativeElement as HTMLElement).querySelectorAll('span').length).toBe(2);
  });

  it('applies the metric class so figures use tabular numerals', async () => {
    const fixture = TestBed.createComponent(Metric);
    fixture.componentRef.setInput('label', 'Records');
    fixture.componentRef.setInput('value', '19,720');
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).querySelector('.ps-metric')).not.toBeNull();
  });
});
