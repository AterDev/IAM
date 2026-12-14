import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./home/home.component').then((m) => m.HomeComponent),
  },
  {
    path: 'home',
    loadComponent: () => import('./home/home.component').then((m) => m.HomeComponent),
  },
  {
    path: 'protected',
    loadComponent: () => import('./protected/protected.component').then((m) => m.ProtectedComponent),
  },
  {
    path: 'authorizations',
    loadComponent: () => import('./authorizations/authorizations.component').then((m) => m.AuthorizationsComponent),
  },
  {
    path: '**',
    redirectTo: '/home',
  },
];
