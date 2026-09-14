import { TestBed } from '@angular/core/testing';
import { Empty, ErrorPanel, Insufficient, Loading } from './states';

/**
 * The four states every data panel implements. The insufficient-data state carries the most weight:
 * it is how the platform refuses to fabricate a statistic, and refusing silently would look like a
 * bug rather than a deliberate guarantee.
 */
describe('panel states', () => {
  describe('Insufficient', () => {
    async function render(analytic: string, required: number, available: number, note?: string) {
      const fixture = TestBed.createComponent(Insufficient);
      fixture.componentRef.setInput('analytic', analytic);
      fixture.componentRef.setInput('required', required);
      fixture.componentRef.setInput('available', available);

      if (note !== undefined) {
        fixture.componentRef.setInput('note', note);
      }

      await fixture.whenStable();

      return fixture.nativeElement as HTMLElement;
    }

    it('names the analytic and states both counts', async () => {
      // Saying "not enough data" without the numbers gives the user nothing to act on.
      const element = await render('Seasonal analysis', 24, 8);
      const text = element.textContent ?? '';

      expect(text).toContain('Seasonal analysis');
      expect(text).toContain('24');
      expect(text).toContain('8');
    });

    it('shows the optional explanatory note', async () => {
      const element = await render('Short-term projection', 6, 3, 'Forecasts are withheld.');

      expect(element.textContent).toContain('Forecasts are withheld.');
    });

    it('does not render a note element when none is supplied', async () => {
      const element = await render('Anomaly detection', 8, 5);

      expect(element.querySelectorAll('p').length).toBe(2);
    });
  });

  describe('Empty', () => {
    it('renders the title and detail', async () => {
      const fixture = TestBed.createComponent(Empty);
      fixture.componentRef.setInput('title', 'No commodity matches');
      fixture.componentRef.setInput('detail', 'Try a shorter search term.');
      await fixture.whenStable();

      const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

      expect(text).toContain('No commodity matches');
      expect(text).toContain('Try a shorter search term.');
    });

    it('falls back to a default title', async () => {
      const fixture = TestBed.createComponent(Empty);
      await fixture.whenStable();

      expect((fixture.nativeElement as HTMLElement).textContent).toContain('No data');
    });
  });

  describe('ErrorPanel', () => {
    it('announces itself to assistive technology', async () => {
      // An error a screen reader never announces is an error the user never learns about.
      const fixture = TestBed.createComponent(ErrorPanel);
      fixture.componentRef.setInput('message', 'Cannot reach the API.');
      await fixture.whenStable();

      const alert = (fixture.nativeElement as HTMLElement).querySelector('[role="alert"]');

      expect(alert).not.toBeNull();
      expect(alert?.textContent).toContain('Cannot reach the API.');
    });

    it('hides the retry button unless retry is offered', async () => {
      const fixture = TestBed.createComponent(ErrorPanel);
      fixture.componentRef.setInput('message', 'Failed.');
      await fixture.whenStable();

      expect((fixture.nativeElement as HTMLElement).querySelector('button')).toBeNull();
    });

    it('emits retry when the button is pressed', async () => {
      const fixture = TestBed.createComponent(ErrorPanel);
      fixture.componentRef.setInput('message', 'Failed.');
      fixture.componentRef.setInput('showRetry', true);
      await fixture.whenStable();

      let retried = false;
      fixture.componentInstance.retry.subscribe(() => (retried = true));

      (fixture.nativeElement as HTMLElement).querySelector('button')?.click();

      expect(retried).toBe(true);
    });
  });

  describe('Loading', () => {
    it('announces a busy state politely', async () => {
      const fixture = TestBed.createComponent(Loading);
      await fixture.whenStable();

      const element = fixture.nativeElement as HTMLElement;

      expect(element.querySelector('[role="status"]')).not.toBeNull();
      expect(element.querySelector('.sr-only')?.textContent).toContain('Loading');
    });

    it('renders one skeleton bar per requested line', async () => {
      const fixture = TestBed.createComponent(Loading);
      fixture.componentRef.setInput('lines', 5);
      await fixture.whenStable();

      expect((fixture.nativeElement as HTMLElement).querySelectorAll('.ps-skeleton').length).toBe(5);
    });
  });
});
