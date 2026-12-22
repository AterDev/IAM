import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject } from '@angular/core';
import { OidcSecurityService } from 'angular-auth-oidc-client';
import { firstValueFrom } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class OidcSessionService {
  private readonly oidc = inject(OidcSecurityService);
  private readonly http = inject(HttpClient);
  private refreshRequest: Promise<string> | null = null;
  private readonly refreshLockName = 'front-sample-oidc-refresh-token';
  readonly authenticated = computed(() => this.oidc.authenticated().isAuthenticated);
  readonly user = computed(() => this.oidc.userData().userData as Record<string, unknown> | null);

  async refresh(): Promise<void> {
    if (!this.authenticated()) {
      return;
    }

    // The API interceptor handles refresh and clears a revoked session.
    // Network failures alone do not imply logout.
    await firstValueFrom(this.http.get('/api/protected')).catch(() => undefined);
  }

  refreshAccessToken(rejectedToken: string): Promise<string> {
    if (this.refreshRequest) {
      return this.refreshRequest;
    }

    const refresh = async (): Promise<string> => {
      // Re-read after acquiring the lock. Another tab may have rotated or logged out.
      const latest = await firstValueFrom(this.oidc.getAccessToken());
      if (latest !== rejectedToken) {
        return latest;
      }

      const result = await firstValueFrom(this.oidc.forceRefreshSession());
      return result.isAuthenticated ? result.accessToken : '';
    };

    this.refreshRequest = (navigator.locks
      ? navigator.locks.request(this.refreshLockName, refresh)
      : refresh())
      .catch(() => '')
      .finally(() => {
        this.refreshRequest = null;
      });
    return this.refreshRequest;
  }

  clear(): void {
    this.oidc.logoffLocal();
  }

  checkSingleSignOn(): void {
    this.oidc.authorize(undefined, { customParams: { prompt: 'none' } });
  }

  login(): void {
    this.oidc.authorize();
  }

  logout(): void {
    this.oidc.logoff().subscribe();
  }
}
