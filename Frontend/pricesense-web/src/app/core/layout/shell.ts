import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthStore } from '@core/auth/auth-store';
import { Icon, IconName } from '@shared/icon';

interface NavItem {
  readonly path: string;
  readonly label: string;
  readonly icon: IconName;
  readonly description: string;
  /** Starts a new visual group. Analysis views sit above reference views. */
  readonly startsGroup?: boolean;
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
  protected readonly auth = inject(AuthStore);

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

  protected signOut(): void {
    this.auth.signOut();
    void this.router.navigate(['/dashboard']);
  }
}
