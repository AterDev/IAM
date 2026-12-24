import { OidcSessionService } from '../shared/oidc-session.service';
import { OidcSecurityService } from 'angular-auth-oidc-client';
import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatListModule } from '@angular/material/list';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { SnackbarService } from '../shared/snackbar.service';
import { I18N_KEYS } from '../shared/i18n-keys';

@Component({
  selector: 'app-protected',
  standalone: true,
  imports: [
    CommonModule,
    MatCardModule,
    MatButtonModule,
    MatListModule,
    MatProgressSpinnerModule,
    MatExpansionModule,
    TranslateModule,
  ],
  templateUrl: './protected.component.html',
})
export class ProtectedComponent {
  private readonly http = inject(HttpClient);
  private readonly snackbar = inject(SnackbarService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translate = inject(TranslateService);

  readonly userData = inject(OidcSessionService).user;
  readonly tokenRoles = signal<string[]>([]);
  readonly apiResponse = signal<unknown>(null);
  readonly loading = signal(false);
  readonly i18n = I18N_KEYS;

  constructor() {
    inject(OidcSecurityService).getPayloadFromAccessToken().pipe(takeUntilDestroyed()).subscribe((payload) => {
      const roles = payload?.roles;
      if (Array.isArray(roles) && roles.every((role): role is string => typeof role === 'string')) {
        this.tokenRoles.set(roles);
      }
    });
  }

  rolesLabel(): string {
    return this.tokenRoles().join(', ') || this.translate.instant(this.i18n.common.notAvailable);
  }

  callPublicApi() {
    this.invokeApi('/api/public', this.i18n.protected.publicApiSuccess, this.i18n.protected.publicApiError);
  }

  callProtectedApi() {
    this.invokeApi('/api/protected', this.i18n.protected.protectedApiSuccess, this.i18n.protected.protectedApiError);
  }

  callWeatherApi() {
    this.invokeApi('/api/weatherforecast', this.i18n.protected.weatherSuccess, this.i18n.protected.weatherError);
  }

  private invokeApi(url: string, successKey: string, errorKey: string) {
    this.loading.set(true);
    this.apiResponse.set(null);

    this.http.get(url)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.apiResponse.set(response);
          this.loading.set(false);
          this.snackbar.showSuccess(this.translate.instant(successKey));
        },
        error: (err) => {
          this.handleError(err, errorKey);
        },
      });
  }

  private handleError(err: { status?: number; error?: { message?: string }; message?: string }, messageKey: string) {
    this.loading.set(false);
    const message = this.translate.instant(messageKey);

    if (err.status === 401) {
      this.snackbar.showError(`${message}: ${this.translate.instant(this.i18n.protected.errors.unauthorized401)}`);
      return;
    }

    if (err.status === 403) {
      this.snackbar.showError(`${message}: ${this.translate.instant(this.i18n.protected.errors.forbidden403)}`);
      return;
    }

    if (err.status === 0) {
      this.snackbar.showError(`${message}: ${this.translate.instant(this.i18n.protected.errors.apiUnavailable)}`);
      return;
    }

    this.snackbar.showError(`${message}: ${err.error?.message || err.message || this.translate.instant(this.i18n.common.unknownError)}`);
  }
}
