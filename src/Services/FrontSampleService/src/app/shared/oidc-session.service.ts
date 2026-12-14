import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject } from '@angular/core';
import { OidcSecurityService } from 'angular-auth-oidc-client';
import { firstValueFrom } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class OidcSessionService {
  private readonly oidc = inject(OidcSecurityService);
  private readonly http = inject(HttpClient);
  readonly authenticated = computed(() => this.oidc.authenticated().isAuthenticated);
  readonly user = computed(() => this.oidc.userData().userData as Record<string, unknown> | null);

  async refresh(): Promise<void> {
    if (!this.authenticated()) {
      return;
    }

    // A focus check verifies the API session without polling or reintroducing
    // a browser cookie session. A revoked token clears local OIDC state.
    try {
      await firstValueFrom(this.http.get('/api/protected'));
    } catch (error: any) {
      if (error?.status === 401) {
        this.oidc.logoffLocal();
      }
    }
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
