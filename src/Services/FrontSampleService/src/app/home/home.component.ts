import { OidcSessionService } from '../shared/oidc-session.service';
import { CommonModule } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';

import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { map, startWith } from 'rxjs';
import { SamplePermissionsService } from '../shared/sample-permissions.service';
import { I18N_KEYS } from '../shared/i18n-keys';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [CommonModule, MatCardModule, MatListModule, MatChipsModule, MatProgressSpinnerModule, MatIconModule, MatDividerModule, TranslateModule],
  templateUrl: './home.component.html',
  styleUrl: './home.component.scss',
})
export class HomeComponent {
  private readonly session = inject(OidcSessionService);
  private readonly permissionsService = inject(SamplePermissionsService);
  private readonly translate = inject(TranslateService);
  private readonly currentLang = toSignal(
    this.translate.onLangChange.pipe(
      map((event) => event.lang),
      startWith(this.translate.currentLang || 'zh'),
    ),
    { initialValue: this.translate.currentLang || 'zh' },
  );

  readonly i18n = I18N_KEYS;

  readonly isAuthenticated = this.session.authenticated;
  readonly userData = this.session.user;
  readonly displayName = computed(() => {
    this.currentLang();
    return this.readFirstString(['name', 'preferred_username', 'email', 'sub'])
      ?? this.translate.instant(this.i18n.common.notAvailable);
  });

  readonly email = computed(() => {
    this.currentLang();
    return this.readFirstString(['email']) ?? this.translate.instant(this.i18n.common.notAvailable);
  });

  readonly userId = computed(() => {
    this.currentLang();
    return this.readFirstString(['sub']) ?? this.translate.instant(this.i18n.common.notAvailable);
  });
  readonly permissions = this.permissionsService.permissions;
  readonly permissionsLoading = this.permissionsService.loading;

  private readFirstString(fields: string[]): string | null {
    const currentUser = this.userData();
    if (!currentUser) {
      return null;
    }

    for (const field of fields) {
      const value = currentUser[field];
      if (typeof value === 'string' && value.trim().length > 0) {
        return value;
      }
    }

    return null;
  }
}
