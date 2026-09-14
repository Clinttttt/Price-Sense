import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthStore, Session } from '@core/auth/auth-store';
import { describeError } from '@core/http/error-interceptor';
import { Icon } from '@shared/icon';

@Component({
  selector: 'app-sign-in-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, Icon],
  templateUrl: './sign-in-page.html',
})
export class SignInPage {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthStore);
  private readonly router = inject(Router);

  protected readonly email = signal('');
  protected readonly password = signal('');
  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected submit(): void {
    if (this.isSubmitting()) {
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    this.http
      .post<Session>('/api/auth/login', { email: this.email(), password: this.password() })
      .subscribe({
        next: (session) => {
          this.auth.signIn(session);
          void this.router.navigateByUrl(this.returnUrl());
        },
        error: (error: unknown) => {
          this.errorMessage.set(describeError(error));
          this.isSubmitting.set(false);
        },
      });
  }

  private returnUrl(): string {
    const requested = new URLSearchParams(window.location.search).get('returnUrl');

    // Only same-origin relative paths are honoured; an absolute URL here would be
    // an open redirect.
    return requested?.startsWith('/') ? requested : '/data';
  }
}
