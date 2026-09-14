import { Routes } from '@angular/router';

/**
 * Every feature is lazy-loaded. `app.routes.ts` names the prefix; the feature owns
 * everything beneath it.
 */
export const routes: Routes = [
  {
    path: 'sign-in',
    title: 'Sign in — PriceSense',
    loadComponent: () => import('@features/auth/sign-in-page').then((m) => m.SignInPage),
  },
  {
    path: '',
    loadComponent: () => import('@core/layout/shell').then((m) => m.Shell),
    children: [
      {
        path: 'dashboard',
        title: 'Dashboard — PriceSense',
        loadComponent: () =>
          import('@features/dashboard/dashboard-page').then((m) => m.DashboardPage),
      },
      {
        path: 'intelligence',
        title: 'Price intelligence — PriceSense',
        loadComponent: () =>
          import('@features/intelligence/intelligence-page').then((m) => m.IntelligencePage),
      },
      {
        path: 'comparison',
        title: 'Comparison — PriceSense',
        loadComponent: () =>
          import('@features/comparison/comparison-page').then((m) => m.ComparisonPage),
      },
      {
        path: 'anomalies',
        title: 'Anomalies — PriceSense',
        loadComponent: () =>
          import('@features/anomalies/anomalies-page').then((m) => m.AnomaliesPage),
      },
      {
        path: 'catalogue',
        title: 'Monitored commodities — PriceSense',
        loadComponent: () =>
          import('@features/catalogue/catalogue-page').then((m) => m.CataloguePage),
      },
      {
        path: 'municipalities',
        loadChildren: () =>
          import('@features/municipalities/municipalities.routes').then((m) => m.MUNICIPALITY_ROUTES),
      },
      {
        path: 'data',
        title: 'Data & provenance — PriceSense',
        loadChildren: () => import('@features/data/data.routes').then((m) => m.DATA_ROUTES),
      },
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
    ],
  },
  { path: '**', redirectTo: 'dashboard' },
];
