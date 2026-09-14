import { HttpInterceptorFn } from '@angular/common/http';
import { environment } from '@env/environment';

/**
 * Prepends the API base URL to every relative request.
 *
 * This is the only place the host appears, which is why no feature service ever
 * knows which environment it is running in and switching environments touches
 * one file.
 */
export const apiInterceptor: HttpInterceptorFn = (request, next) => {
  if (/^https?:\/\//i.test(request.url)) {
    return next(request);
  }

  const path = request.url.startsWith('/') ? request.url : `/${request.url}`;

  return next(request.clone({ url: `${environment.apiBaseUrl}${path}` }));
};
