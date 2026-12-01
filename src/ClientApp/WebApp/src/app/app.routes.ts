import { Routes } from '@angular/router';
import { Login } from './pages/login/login';
import { LayoutComponent } from './layout/layout';
import { Notfound } from './pages/notfound/notfound';
import { AuthGuard } from './modules/share/auth.guard';

export const routes: Routes = [
  { path: 'login', component: Login },
  {
    path: 'auth/callback',
    loadComponent: () => import('./pages/auth-callback/callback').then(m => m.AuthCallbackComponent)
  },
  {
    path: 'external-auth/callback',
    loadComponent: () => import('./pages/external-auth-callback/external-auth-callback').then(m => m.ExternalAuthCallbackComponent)
  },
  { 
    path: 'register', 
    loadComponent: () => import('./pages/register/register').then(m => m.Register)
  },
  { 
    path: 'forgot-password', 
    loadComponent: () => import('./pages/forgot-password/forgot-password').then(m => m.ForgotPassword)
  },
  { 
    path: 'device-code', 
    loadComponent: () => import('./pages/device-code/device-code').then(m => m.DeviceCode)
  },
  { 
    path: 'authorize', 
    loadComponent: () => import('./pages/authorize/authorize').then(m => m.Authorize)
  },
  {
    path: '',
    component: LayoutComponent,
    canActivate: [AuthGuard],
    canActivateChild: [AuthGuard],
    children: [
      {
        path: '',
        redirectTo: 'user/list',
        pathMatch: 'full'
      },
      {
        path: '',
        loadChildren: () => import('./modules/iam/iam.routes').then(m => m.IAM_ROUTES)
      },
      {
        path: '',
        loadChildren: () => import('./modules/user-center/user-center.routes').then(m => m.USER_CENTER_ROUTES)
      }
    ],
  },
  
  { path: '', redirectTo: '/login', pathMatch: 'full' },
  { path: '**', component: Notfound },
];
