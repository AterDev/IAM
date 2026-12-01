import { Routes } from '@angular/router';

export const USER_CENTER_ROUTES: Routes = [
  {
    path: 'entitlement-definitions',
    loadComponent: () => import('./entitlement-definitions/list').then(m => m.EntitlementDefinitionListComponent)
  },
  {
    path: 'user-entitlements',
    loadComponent: () => import('./user-entitlements/list').then(m => m.UserEntitlementListComponent)
  }
];
