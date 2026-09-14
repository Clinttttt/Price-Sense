import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthStore } from '@core/auth/auth-store';

/** RFC 7807 Problem Details, as returned by the API. */
export interface ProblemDetails {
  readonly title?: string;
  readonly detail?: string;
  readonly status?: number;
  readonly code?: string;
  readonly errors?: Record<string, string[]>;
}

/**
 * Turns a transport error into a message a component can render.
 *
 * Components should never have to know about `HttpErrorResponse` shapes, and the
 * API's `detail` is written for users, so it is preferred over anything invented
 * here.
 */
export function describeError(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return 'Something went wrong. Please try again.';
  }

  if (error.status === 0) {
    return 'Cannot reach the PriceSense API. Check that it is running.';
  }

  const problem = error.error as ProblemDetails | null;

  if (problem?.errors) {
    const first = Object.values(problem.errors).flat()[0];

    if (first) {
      return first;
    }
  }

  return problem?.detail ?? problem?.title ?? `Request failed (${error.status}).`;
}

export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const store = inject(AuthStore);
  const router = inject(Router);

  return next(request).pipe(
    catchError((error: HttpErrorResponse) => {
      // A rejected token means the stored session is useless; keeping it would
      // leave the interface claiming to be signed in while every write fails.
      if (error.status === 401 && store.isAuthenticated()) {
        store.signOut();
        void router.navigate(['/sign-in']);
      }

      return throwError(() => error);
    }),
  );
};
