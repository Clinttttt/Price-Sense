import { Routes } from '@angular/router';
import { authGuard } from '@core/auth/auth-guard';

export const DATA_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () => import('./imports-page').then((m) => m.ImportsPage),
  },
  {
    path: 'upload',
    // The API rejects an unauthenticated upload anyway; the guard exists so a user
    // is not shown a form they cannot submit.
    canActivate: [authGuard],
    loadComponent: () => import('./upload-page').then((m) => m.UploadPage),
  },
  {
    // Declared before the ':importId' route, which would otherwise swallow 'sources'.
    path: 'sources',
    title: 'Data sources — PriceSense',
    loadComponent: () => import('./sources-page').then((m) => m.SourcesPage),
  },
  {
    path: ':importId',
    loadComponent: () => import('./import-detail-page').then((m) => m.ImportDetailPage),
  },
];
