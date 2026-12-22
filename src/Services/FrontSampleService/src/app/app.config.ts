import { catchError, from, switchMap, throwError } from 'rxjs';
import { ApplicationConfig, importProvidersFrom, inject, provideZoneChangeDetection } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  OidcSecurityService,
  AbstractSecurityStorage,
  DefaultLocalStorageService,
  provideAuth,
  withAppInitializerAuthCheck,
} from 'angular-auth-oidc-client';
import { OidcSessionService } from './shared/oidc-session.service';
import { MatSnackBarModule } from '@angular/material/snack-bar';
import { provideTranslateService } from '@ngx-translate/core';
import { provideTranslateHttpLoader } from '@ngx-translate/http-loader';
import { routes } from './app.routes';

export const languageStorageKey = 'front-sample-lang';
const clientId = 'AngularSampleClient';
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
        clientId,
        configId: clientId,
        customParamsEndSessionRequest: { client_id: clientId },
        redirectUrl: 'https://localhost:4201/auth/callback',
        postLogoutRedirectUri: 'https://localhost:4201/?logged_out=1',
        responseType: 'code',
        scope: 'openid profile email sample_api',
        silentRenew: false,
        useRefreshToken: true,
        postLoginRoute: '/home',
      },
    }, withAppInitializerAuthCheck()),
    // Keep the OIDC state shared by same-origin tabs. The library defaults to
    // sessionStorage, which leaves each tab with an independent refresh token.
    { provide: AbstractSecurityStorage, useClass: DefaultLocalStorageService },
    provideHttpClient(withInterceptors([(request, next) => {
      if (!request.url.startsWith('/api/') && !request.url.startsWith('https://localhost:9900/api/')) {
        return next(request);
      }

      const oidc = inject(OidcSecurityService);
      const session = inject(OidcSessionService);
      const send = (token: string) => next(token
        ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
        : request);

      return oidc.getAccessToken().pipe(
        switchMap(token => send(token).pipe(
          catchError(error => {
            if (error.status !== 401 || !token) {
              return throwError(() => error);
            }

            return from(session.refreshAccessToken(token)).pipe(
              switchMap(latest => latest ? send(latest) : throwError(() => error)),
            );
          }),
        )),
        catchError(error => {
          if (error.status === 401) {
            session.clear();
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
