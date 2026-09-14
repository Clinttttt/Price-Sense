import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthStore } from '@core/auth/auth-store';
import { ReferenceStore } from '@core/reference/reference-store';
import { Icon, IconName } from '@shared/icon';

interface NavItem {
  readonly path: string;
  readonly label: string;
  readonly icon: IconName;
  readonly description: string;
  /** Starts a new visual group. Analysis views sit above reference views. */
  readonly startsGroup?: boolean;
}

/** How the provenance of the loaded municipal records should be announced. */
interface DataStatusBadge {
  readonly label: string;
  readonly detail: string;
  readonly tone: 'accent' | 'primary' | 'neutral';
}

/** Thousands separators, so a five-figure observation count stays readable in a narrow sidebar. */
function formatCount(value: number): string {
  return new Intl.NumberFormat('en-PH').format(value);
}

/**
 * The application frame: a fixed sidebar, a page outlet, and the session control.
 *
 * A persistent sidebar rather than a top navigation bar because this is a tool
 * people move around inside repeatedly; horizontal space is worth less here than
 * one-click access to every view.
 */
@Component({
  selector: 'app-shell',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Icon],
  templateUrl: './shell.html',
})
export class Shell {
  private readonly router = inject(Router);
  private readonly reference = inject(ReferenceStore);
  protected readonly auth = inject(AuthStore);

  constructor() {
    // The shell needs the dataset status on every page, and the store is idempotent, so requesting it
    // here means no individual page has to remember to.
    void this.reference.load();
  }

  /**
   * The provenance of the municipal records currently loaded.
   *
   * Derived from the API's own count of which imports produced the observations, so it changes by
   * itself when authorized records replace the demonstration history. Nothing here is configured: a
   * hardcoded label would keep claiming "demonstration" long after it stopped being true, or worse,
   * stop claiming it while generated figures were still on screen.
   */
  protected readonly dataStatus = computed<DataStatusBadge | null>(() => {
    const status = this.reference.datasetStatus();

    if (status === null) {
      return null;
    }

    switch (status.localDataKind) {
      case 'DemonstrationOnly':
        return {
          label: 'Demonstration data',
          detail: 'Municipal prices are generated, not collected',
          tone: 'accent',
        };
      case 'Mixed':
        return {
          label: 'Partly demonstration data',
          detail: `${formatCount(status.authorizedObservations)} collected, ${formatCount(
            status.demonstrationObservations,
          )} generated`,
          tone: 'accent',
        };
      case 'Authorized':
        return {
          label: 'Authorized local data',
          detail: `${formatCount(status.authorizedObservations)} collected observations`,
          tone: 'primary',
        };
      case 'Empty':
        return {
          label: 'No local data',
          detail: 'Import a collection sheet to begin',
          tone: 'neutral',
        };
    }
  });

  protected readonly navigation: readonly NavItem[] = [
    {
      path: '/dashboard',
      label: 'Dashboard',
      icon: 'dashboard',
      description: 'Coverage and what moved',
    },
    {
      path: '/intelligence',
      label: 'Intelligence',
      icon: 'explore',
      description: 'One commodity in depth',
    },
    {
      path: '/comparison',
      label: 'Comparison',
      icon: 'compare',
      description: 'Across municipalities',
    },
    {
      path: '/anomalies',
      label: 'Anomalies',
      icon: 'alert',
      description: 'Abnormal movements',
    },
    {
      path: '/catalogue',
      label: 'Commodities',
      icon: 'list',
      description: 'What is monitored',
      startsGroup: true,
    },
    {
      path: '/municipalities',
      label: 'Municipalities',
      icon: 'map',
      description: 'The five towns',
    },
    {
      path: '/data',
      label: 'Data & provenance',
      icon: 'database',
      description: 'Imports and sources',
    },
  ];

  /**
   * When this copy was taken, shown only on paper.
   *
   * Resolved once at construction rather than on every change detection: a report should be stamped
   * with the moment it was produced, not with a time that quietly advances while it is open.
   */
  protected readonly printedOn = `Printed ${new Intl.DateTimeFormat('en-PH', {
    dateStyle: 'long',
    timeStyle: 'short',
  }).format(new Date())}`;

  protected signOut(): void {
    this.auth.signOut();
    void this.router.navigate(['/dashboard']);
  }
}
