import { TestBed } from '@angular/core/testing';
import { AuthStore, Session } from './auth-store';

function session(expiresAtUtc: string): Session {
  return {
    accessToken: 'token',
    expiresAtUtc,
    email: 'admin@pricesense.local',
    displayName: 'PriceSense Administrator',
    role: 'Administrator',
  };
}

describe('AuthStore', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.resetTestingModule();
  });

  it('starts unauthenticated when nothing is stored', () => {
    const store = TestBed.inject(AuthStore);

    expect(store.isAuthenticated()).toBe(false);
    expect(store.accessToken()).toBeNull();
  });

  it('exposes the session after signing in', () => {
    const store = TestBed.inject(AuthStore);
    store.signIn(session(new Date(Date.now() + 3_600_000).toISOString()));

    expect(store.isAuthenticated()).toBe(true);
    expect(store.displayName()).toBe('PriceSense Administrator');
  });

  it('clears the session on sign out', () => {
    const store = TestBed.inject(AuthStore);
    store.signIn(session(new Date(Date.now() + 3_600_000).toISOString()));
    store.signOut();

    expect(store.isAuthenticated()).toBe(false);
    expect(localStorage.getItem('pricesense.session')).toBeNull();
  });

  it('restores a session that has not expired', () => {
    localStorage.setItem(
      'pricesense.session',
      JSON.stringify(session(new Date(Date.now() + 3_600_000).toISOString())),
    );

    expect(TestBed.inject(AuthStore).isAuthenticated()).toBe(true);
  });

  it('discards an expired session instead of presenting a signed-in interface', () => {
    // An expired token would otherwise leave the UI claiming to be signed in while
    // every write silently failed with a 401.
    localStorage.setItem(
      'pricesense.session',
      JSON.stringify(session(new Date(Date.now() - 1_000).toISOString())),
    );

    const store = TestBed.inject(AuthStore);

    expect(store.isAuthenticated()).toBe(false);
    expect(localStorage.getItem('pricesense.session')).toBeNull();
  });

  it('discards malformed stored data rather than throwing on startup', () => {
    localStorage.setItem('pricesense.session', 'not json');

    expect(TestBed.inject(AuthStore).isAuthenticated()).toBe(false);
  });
});
