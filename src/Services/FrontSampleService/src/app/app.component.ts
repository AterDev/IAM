import { CommonModule } from '@angular/common';
import { OidcSessionService } from './shared/oidc-session.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { Router } from '@angular/router';

import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { SamplePermissionsService } from './shared/sample-permissions.service';
import { I18N_KEYS } from './shared/i18n-keys';
import { getInitialLanguage, languageStorageKey } from './app.config';

interface NavigationItem {
  labelKey: string;
  icon: string;
  path: string;
  requiresAuth?: boolean;
}

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [
    CommonModule,
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    MatToolbarModule,
    MatSidenavModule,
    MatButtonModule,
    MatIconModule,
    MatListModule,
    MatDividerModule,
    MatButtonToggleModule,
    TranslateModule,
  ],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss',
})
export class AppComponent implements OnInit {
  private readonly session = inject(OidcSessionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly permissionsService = inject(SamplePermissionsService);
  private readonly translate = inject(TranslateService);

  readonly isAuthenticated = this.session.authenticated;
  readonly userData = this.session.user;
  readonly sidenavOpened = signal(true);
  readonly isInitialized = signal(false);
  readonly displayName = signal('');
  readonly loggedOut = signal(false);
  currentLanguage: 'zh' | 'en' = getInitialLanguage();
  readonly i18n = I18N_KEYS;

  readonly navigationItems: NavigationItem[] = [
    { labelKey: I18N_KEYS.navigation.home, icon: 'home', path: '/home' },
    { labelKey: I18N_KEYS.navigation.protected, icon: 'shield', path: '/protected', requiresAuth: true },
    { labelKey: I18N_KEYS.navigation.authorizations, icon: 'fact_check', path: '/authorizations', requiresAuth: true },
  ];

  readonly permissionEntries = this.permissionsService.permissions;
  readonly permissionsLoading = this.permissionsService.loading;



  async ngOnInit() {
    this.translate.use(this.currentLanguage);
    this.updateDisplayName();

    this.translate.onLangChange
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.currentLanguage = this.translate.currentLang === 'en' ? 'en' : 'zh';
        this.updateDisplayName();
      });

    if (!this.isAuthenticated() && location.pathname === '/' && !location.search) {
      this.session.checkSingleSignOn();
      return;
    }
    await this.refreshSession(true);
    if (typeof window !== 'undefined') {
      window.addEventListener('focus', this.handleWindowFocus);
      this.destroyRef.onDestroy(() => window.removeEventListener('focus', this.handleWindowFocus));
    }

  }

  setLanguage(lang: string) {
    const nextLanguage = lang === 'en' ? 'en' : 'zh';
    this.currentLanguage = nextLanguage;

    if (typeof window !== 'undefined') {
      window.localStorage.setItem(languageStorageKey, nextLanguage);
    }

    this.translate.use(nextLanguage);
  }

  returnToLogin(): void {
    this.loggedOut.set(false);
    void this.router.navigateByUrl('/', { replaceUrl: true });
  }

  login() {
    if (!this.isInitialized()) {
      return;
    }

    this.session.login();
  }

  logout() {
    this.session.logout();
  }

  private readonly handleWindowFocus = (): void => {
    if (!this.isAuthenticated() && !this.loggedOut() && document.visibilityState === 'visible') {
      this.session.checkSingleSignOn();
      return;
    }
    void this.refreshSession();
  };

  private async refreshSession(initial = false): Promise<void> {
    try {
      const wasAuthenticated = this.isAuthenticated();
      await this.session.refresh();
      this.updateDisplayName();
      if (this.isAuthenticated()) {
        this.loggedOut.set(false);
        this.permissionsService.loadForCurrentUser();
      } else {
        const params = new URLSearchParams(location.search);
        const lostRemoteSession = wasAuthenticated && !initial;
        this.loggedOut.set(params.has('logged_out') || lostRemoteSession);
        if (lostRemoteSession && !params.has('logged_out')) {
          window.history.replaceState({}, '', '/?logged_out=1');
        }
        this.clearLocalSession();
      }
    } catch (error) {
      console.error('OIDC 会话检查失败', error);
      this.clearLocalSession();
    } finally {
      this.isInitialized.set(true);
    }
  }

  private pickDisplayName(userData: Record<string, unknown> | null): string | null {
    if (!userData) {
      return null;
    }

    const candidates = [
      userData['name'],
      userData['preferred_username'],
      userData['email'],
      userData['sub'],
    ];

    for (const candidate of candidates) {
      if (typeof candidate === 'string' && candidate.trim().length > 0) {
        return candidate;
      }
    }

    return null;
  }

  private updateDisplayName(): void {
    this.displayName.set(this.pickDisplayName(this.userData()) ?? this.translate.instant(this.i18n.session.guest));
  }

  private clearLocalSession(): void {
    this.session.clear();
    this.permissionsService.reset();
    this.updateDisplayName();

  }

}
