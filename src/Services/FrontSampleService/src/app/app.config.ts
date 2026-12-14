import { catchError, switchMap, throwError } from 'rxjs';
import { ApplicationConfig, importProvidersFrom, inject, provideZoneChangeDetection } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideAuth, withAppInitializerAuthCheck } from 'angular-auth-oidc-client';
import { OidcSecurityService } from 'angular-auth-oidc-client';
import { MatSnackBarModule } from '@angular/material/snack-bar';
import { provideTranslateService } from '@ngx-translate/core';
import { provideTranslateHttpLoader } from '@ngx-translate/http-loader';
import { routes } from './app.routes';

export const languageStorageKey = 'front-sample-lang';
const defaultLanguage = 'zh';

export function getInitialLanguage(): 'zh' | 'en' {
  if (typeof window === 'undefined') {
    return defaultLanguage;
  }

  return window.localStorage.getItem(languageStorageKey) === 'en' ? 'en' : defaultLanguage;
}

export const appConfig: ApplicationConfig = {
  providers: [
    provideZoneChangeDetection(),
    provideRouter(routes),
    provideAuth({
      config: {
        authority: 'https://localhost:9900',
        clientId: 'AngularSampleClient',
        redirectUrl: 'https://localhost:4201/auth/callback',
        postLogoutRedirectUri: 'https://localhost:4201/?logged_out=1',
        responseType: 'code',
        scope: 'openid profile email sample_api',
        silentRenew: false,
        useRefreshToken: false,
        postLoginRoute: '/home',
      },
    }, withAppInitializerAuthCheck()),
    provideHttpClient(withInterceptors([(request, next) => {
      if (!request.url.startsWith('/api/') && !request.url.startsWith('https://localhost:9900/api/')) {
        return next(request);
      }

      const oidc = inject(OidcSecurityService);
      return oidc.getAccessToken().pipe(
        switchMap((token) => next(token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request)),
        catchError((error) => {
          if (error.status === 401) {
            oidc.logoffLocal();
            location.replace('/?logged_out=1');
          }
          return throwError(() => error);
        }),
      );
    }])),
    importProvidersFrom(MatSnackBarModule),
    provideTranslateService({
      fallbackLang: defaultLanguage,
      lang: getInitialLanguage(),
      defaultLanguage: defaultLanguage,
      extend: true,
      useDefaultLang: true,
    }),
    provideTranslateHttpLoader({
      prefix: './assets/i18n/',
      suffix: '.json',
    }),
  ],
};
