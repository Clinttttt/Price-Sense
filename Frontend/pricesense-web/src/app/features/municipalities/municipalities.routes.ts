import { Routes } from '@angular/router';

export const MUNICIPALITY_ROUTES: Routes = [
  {
    path: '',
    title: 'CARCANMADCARLAN — PriceSense',
    loadComponent: () => import('./municipalities-page').then((m) => m.MunicipalitiesPage),
  },
  {
    // The slug arrives as an input via withComponentInputBinding().
    path: ':slug',
    loadComponent: () =>
      import('./municipality-detail-page').then((m) => m.MunicipalityDetailPage),
  },
];
