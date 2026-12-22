import { Routes } from '@angular/router';
import { AdminGuard } from '../share/auth.guard';

export const IAM_ROUTES: Routes = [
  {
    path: 'user/list',
    loadComponent: () => import('./user/list/list').then(m => m.UserListComponent)
  },
  {
    path: 'user/detail/:id',
    loadComponent: () => import('./user/detail/detail').then(m => m.UserDetailComponent)
  },
  {
    path: 'organization/list',
    loadComponent: () => import('./organization/list/list').then(m => m.OrganizationListComponent)
  },
  {
    path: 'role/list',
    loadComponent: () => import('./role/list/list').then(m => m.RoleListComponent)
  },
  {
    path: 'role/permissions/:id',
    loadComponent: () => import('./role/permissions/permissions').then(m => m.RolePermissionsComponent)
  },
  {
    path: 'role/detail/:id',
    loadComponent: () => import('./role/detail/detail').then(m => m.RoleDetailComponent)
  },
  {
    path: 'client/list',
    loadComponent: () => import('./client/list/list').then(m => m.ClientListComponent)
  },
  {
    path: 'client/detail/:id',
    loadComponent: () => import('./client/detail/detail').then(m => m.ClientDetailComponent)
  },
  {
    path: 'permission/list',
    loadComponent: () => import('./permission/list/list').then(m => m.PermissionListComponent)
  },
  {
    path: 'scope/list',
    loadComponent: () => import('./scope/list/list').then(m => m.ScopeListComponent)
  },
  {
    path: 'scope/detail/:id',
    loadComponent: () => import('./scope/detail/detail').then(m => m.ScopeDetailComponent)
  },
  {
    path: 'resource/list',
    loadComponent: () => import('./resource/list/list').then(m => m.ResourceListComponent)
  },
  {
    path: 'resource/detail/:id',
    loadComponent: () => import('./resource/detail/detail').then(m => m.ResourceDetailComponent)
  },
  {
    path: 'security/session-list',
    loadComponent: () => import('./security/session-list/list').then(m => m.SessionListComponent)
  },
  {
    path: 'security/session-list/:id',
    loadComponent: () => import('./security/session-list/list').then(m => m.SessionListComponent)
  },
  {
    path: 'security/audit-log-list',
    loadComponent: () => import('./security/audit-log-list/list').then(m => m.AuditLogListComponent),
    data: { auditTab: 'logs' }
  },
  {
    path: 'security/password-grant-audit',
    loadComponent: () => import('./security/password-grant-audit/password-grant-audit').then(m => m.PasswordGrantAuditComponent)
  },
  {
    path: 'security/change-password',
    loadComponent: () => import('./security/change-password/change-password').then(m => m.ChangePasswordComponent)
  },
  {
    path: 'security/mfa',
    loadComponent: () => import('./security/mfa/mfa').then(m => m.MfaSettingsComponent)
  },
  {
    path: 'customize/website-settings',
    loadComponent: () => import('./customize/website-settings/website-settings').then(m => m.WebsiteSettingsComponent),
    canActivate: [AdminGuard]
  }
];
