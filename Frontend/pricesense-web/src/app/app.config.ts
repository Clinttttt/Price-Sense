import {
  ApplicationConfig,
  provideBrowserGlobalErrorListeners,
  provideZonelessChangeDetection,
} from '@angular/core';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { provideRouter, withComponentInputBinding, withInMemoryScrolling } from '@angular/router';

import { routes } from './app.routes';
import { authInterceptor } from '@core/auth/auth-interceptor';
import { apiInterceptor } from '@core/http/api-interceptor';
import { errorInterceptor } from '@core/http/error-interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideRouter(
      routes,
      withComponentInputBinding(),
      // Navigating between pages should start at the top; keeping the previous
      // scroll offset on a different page reads as a broken render.
      withInMemoryScrolling({ scrollPositionRestoration: 'top' }),
    ),
    provideHttpClient(
      withFetch(),
      // Order is behaviour, not style: the base URL is applied first, the token
      // second, and the error handler last so it observes the final request.
      withInterceptors([apiInterceptor, authInterceptor, errorInterceptor]),
    ),
  ],
};
