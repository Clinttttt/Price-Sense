import { computed, Injectable, signal } from '@angular/core';

export interface Session {
  readonly accessToken: string;
  readonly expiresAtUtc: string;
  readonly email: string;
  readonly displayName: string;
  readonly role: string;
}

const STORAGE_KEY = 'pricesense.session';

/**
 * Holds the signed-in session.
 *
 * The writable signal is private and only a computed view is exposed, so nothing
 * outside this store can change authentication state. This is also the only place
 * that touches storage — components never read it directly.
 */
@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly session = signal<Session | null>(this.restore());

  readonly current = computed(() => this.session());
  readonly isAuthenticated = computed(() => this.session() !== null);
  readonly displayName = computed(() => this.session()?.displayName ?? null);
  readonly accessToken = computed(() => this.session()?.accessToken ?? null);

  signIn(session: Session): void {
    this.session.set(session);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
  }

  signOut(): void {
    this.session.set(null);
    localStorage.removeItem(STORAGE_KEY);
  }

  private restore(): Session | null {
    const raw = localStorage.getItem(STORAGE_KEY);

    if (!raw) {
      return null;
    }

    try {
      const session = JSON.parse(raw) as Session;

      // An expired token would otherwise present a signed-in interface whose every
      // write silently fails with a 401.
      if (new Date(session.expiresAtUtc).getTime() <= Date.now()) {
        localStorage.removeItem(STORAGE_KEY);
        return null;
      }

      return session;
    } catch {
      localStorage.removeItem(STORAGE_KEY);
      return null;
    }
  }
}
