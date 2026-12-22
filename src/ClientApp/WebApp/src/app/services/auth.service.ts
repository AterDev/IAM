import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { TokenResponseDto } from './api/models/iammod/token-response-dto.model';
import { sha256 } from '@noble/hashes/sha2.js';

const RETURN_URL_STORAGE_KEY = 'iam.admin.returnUrl';
const CODE_VERIFIER_STORAGE_KEY = 'iam.admin.codeVerifier';
const OIDC_STATE_STORAGE_KEY = 'iam.admin.oidcState';
const ID_TOKEN_STORAGE_KEY = 'iam.admin.idToken';
const REFRESH_TOKEN_STORAGE_KEY = 'iam.admin.refreshToken';
const OIDC_CLIENT_ID = 'AdminWebClient';
const OIDC_SCOPE = 'openid profile email offline_access';
const REFRESH_LOCK_NAME = 'iam-admin-refresh-token';
const SUPER_ADMIN_ROLE = 'SuperAdmin';
const ADMIN_USER_ROLE = 'AdminUser';

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  isLogin = false;
  isAdmin = false;
  userName?: string | null = null;
  id?: string | null = null;
  sessionId?: string | null = null;
  readonly sessionExpired = signal(false);
  private refreshRequest: Promise<string | null> | null = null;

  constructor(
    private readonly http: HttpClient,
    @Inject('API_BASE_URL') private readonly baseUrl: string,
  ) {
    this.updateUserLoginState();
    const check = () => void this.checkSession();
    window.addEventListener('focus', check);
    check();
  }

  private async checkSession(): Promise<void> {
    const token = this.getAccessToken();
    if (!this.isLogin) return;
    if (token) {
      try {
        const response = await fetch(`${this.getAuthorityUrl()}/connect/session-status`, {
          headers: { Authorization: `Bearer ${token}` }, cache: 'no-store',
        });
        if (response.status !== 401 || this.getAccessToken() !== token) return;
        if (Number(this.readJwtPayload(token)?.['exp']) <= Date.now() / 1000 &&
            await this.refreshAccessToken()) return;
      } catch {
        return;
      }
    }
    this.clearLocalState(true);
    window.location.replace('/login');
  }

  saveLoginState(username: string, token: string, sessionId?: string | null): void {
    this.isLogin = true;
    this.sessionExpired.set(false);
    this.userName = username;
    this.sessionId = sessionId ?? null;
    this.isAdmin = this.hasAdminRole(this.getRoles(token));
    localStorage.setItem("username", username);
    localStorage.setItem("accessToken", token);
    if (sessionId) {
      localStorage.setItem('sessionId', sessionId);
    } else {
      localStorage.removeItem('sessionId');
    }
  }

  private persistTokenResponse(response: TokenResponseDto): string {
    const accessToken = response.access_token;
    const userName = this.extractUserName(accessToken) ?? this.userName ?? localStorage.getItem('username') ?? 'admin';
    const sessionId = this.extractJwtClaim(accessToken, 'sid');
    const userId = this.extractJwtClaim(accessToken, 'sub');

    this.saveLoginState(userName, accessToken, sessionId);
    this.id = userId;

    if (userId) {
      localStorage.setItem('userId', userId);
    } else {
      localStorage.removeItem('userId');
    }

    if (response.refresh_token) {
      localStorage.setItem(REFRESH_TOKEN_STORAGE_KEY, response.refresh_token);
    }

    if (response.id_token) {
      localStorage.setItem(ID_TOKEN_STORAGE_KEY, response.id_token);
    }

    return accessToken;
  }

  private getAuthorityUrl(): string {
    return window.location.origin;
  }

  private getRedirectUrl(): string {
    return `${window.location.origin}/auth/callback`;
  }

  private createRandomString(bytes = 32): string {
    const buffer = new Uint8Array(bytes);
    crypto.getRandomValues(buffer);
    return this.toBase64Url(buffer);
  }

  private toBase64Url(buffer: Uint8Array): string {
    let binary = '';
    buffer.forEach((byte) => {
      binary += String.fromCharCode(byte);
    });

    return btoa(binary)
      .replace(/\+/g, '-')
      .replace(/\//g, '_')
      .replace(/=+$/g, '');
  }

  private async buildPkceChallenge(verifier: string): Promise<string> {
    const data = new TextEncoder().encode(verifier);
    const subtle = globalThis.crypto?.subtle;
    const digest = subtle
      ? new Uint8Array(await subtle.digest('SHA-256', data))
      : sha256(data);
    return this.toBase64Url(digest);
  }

  private buildAuthorizeUrl(codeChallenge: string, state: string): string {
    const url = new URL(`${this.getAuthorityUrl()}/connect/authorize`);
    url.searchParams.set('response_type', 'code');
    url.searchParams.set('client_id', OIDC_CLIENT_ID);
    url.searchParams.set('redirect_uri', this.getRedirectUrl());
    url.searchParams.set('scope', OIDC_SCOPE);
    url.searchParams.set('state', state);
    url.searchParams.set('code_challenge', codeChallenge);
    url.searchParams.set('code_challenge_method', 'S256');
    return url.toString();
  }

  private pickUserName(userData: Record<string, unknown> | null | undefined): string | null {
    const candidates = [
      userData?.['preferred_username'],
      userData?.['name'],
      userData?.['email'],
      userData?.['sub'],
    ];

    for (const candidate of candidates) {
      if (typeof candidate === 'string' && candidate.trim().length > 0) {
        return candidate;
      }
    }

    return localStorage.getItem('username');
  }

  private extractJwtClaim(token: string, claimName: string): string | null {
    const claims = this.readJwtPayload(token);
    if (!claims) {
      return null;
    }

    const value = claims[claimName];
    return typeof value === 'string' ? value : null;
  }

  getRoles(token = this.getAccessToken() ?? ''): string[] {
    const claims = this.readJwtPayload(token);
    if (!claims) {
      return [];
    }

    const value = claims['roles'] ?? claims['role'] ?? claims['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'];
    if (typeof value === 'string' && value.trim().length > 0) {
      return [value];
    }

    if (Array.isArray(value)) {
      return value.filter((item): item is string => typeof item === 'string' && item.trim().length > 0);
    }

    return [];
  }

  private readJwtPayload(token: string): Record<string, unknown> | null {
    try {
      const payload = token.split('.')[1];
      if (!payload) {
        return null;
      }

      const normalized = payload.replace(/-/g, '+').replace(/_/g, '/');
      const padding = normalized.length % 4 === 0 ? '' : '='.repeat(4 - (normalized.length % 4));
      const decoded = atob(normalized + padding);
      return JSON.parse(decoded) as Record<string, unknown>;
    } catch {
      return null;
    }
  }

  private clearLocalState(expired: boolean): void {
    localStorage.removeItem('username');
    localStorage.removeItem('accessToken');
    localStorage.removeItem('sessionId');
    localStorage.removeItem('userId');
    localStorage.removeItem(ID_TOKEN_STORAGE_KEY);
    localStorage.removeItem(REFRESH_TOKEN_STORAGE_KEY);
    this.isLogin = false;
    this.userName = null;
    this.id = null;
    this.sessionId = null;
    this.isAdmin = false;
    this.sessionExpired.set(expired);
  }

  updateUserLoginState(): void {
    const username = localStorage.getItem('username');
    const token = localStorage.getItem('accessToken');
    const sessionId = localStorage.getItem('sessionId');
    if (token && username) {
      this.userName = username;
      this.isLogin = true;
      this.id = localStorage.getItem('userId');
      this.sessionId = sessionId;
      this.isAdmin = this.hasAdminRole(this.getRoles(token));
    } else {
      this.isLogin = false;
      this.userName = null;
      this.id = null;
      this.sessionId = null;
      this.isAdmin = false;
    }
  }

  getOidcClientId(): string {
    return OIDC_CLIENT_ID;
  }

  private hasAdminRole(roles: string[]): boolean {
    return roles.includes(SUPER_ADMIN_ROLE) || roles.includes(ADMIN_USER_ROLE);
  }

  isAuthenticated(): boolean {
    return this.isLogin;
  }

  peekReturnUrl(): string | null {
    return sessionStorage.getItem(RETURN_URL_STORAGE_KEY);
  }

  consumeReturnUrl(defaultUrl = '/user/list'): string {
    const returnUrl = sessionStorage.getItem(RETURN_URL_STORAGE_KEY);
    sessionStorage.removeItem(RETURN_URL_STORAGE_KEY);
    return returnUrl?.trim() || defaultUrl;
  }

  async startLogin(returnUrl?: string | null): Promise<void> {
    sessionStorage.setItem(RETURN_URL_STORAGE_KEY, returnUrl?.trim() || '/user/list');
    this.sessionExpired.set(false);
    const verifier = this.createRandomString(48);
    const state = this.createRandomString(24);
    const codeChallenge = await this.buildPkceChallenge(verifier);

    sessionStorage.setItem(CODE_VERIFIER_STORAGE_KEY, verifier);
    sessionStorage.setItem(OIDC_STATE_STORAGE_KEY, state);

    window.location.assign(this.buildAuthorizeUrl(codeChallenge, state));
  }

  async completeLogin(code: string, state: string | null): Promise<void> {
    const expectedState = sessionStorage.getItem(OIDC_STATE_STORAGE_KEY);
    const verifier = sessionStorage.getItem(CODE_VERIFIER_STORAGE_KEY);

    if (!code || !state || !expectedState || state !== expectedState || !verifier) {
      throw new Error('Invalid authorization response');
    }

    const body = new URLSearchParams({
      grant_type: 'authorization_code',
      client_id: OIDC_CLIENT_ID,
      code,
      redirect_uri: this.getRedirectUrl(),
      code_verifier: verifier,
    });

    const response = await firstValueFrom(
      this.http.post<TokenResponseDto>(`${this.getAuthorityUrl()}/connect/token`, body.toString(), {
        headers: new HttpHeaders({
          'Content-Type': 'application/x-www-form-urlencoded',
        }),
      }),
    );

    if (!response?.access_token) {
      throw new Error('Token exchange failed');
    }

    this.persistTokenResponse(response);

    sessionStorage.removeItem(CODE_VERIFIER_STORAGE_KEY);
    sessionStorage.removeItem(OIDC_STATE_STORAGE_KEY);
  }

  hasRefreshToken(): boolean {
    return !!localStorage.getItem(REFRESH_TOKEN_STORAGE_KEY);
  }

  async refreshAccessToken(): Promise<string | null> {
    if (this.refreshRequest) {
      return this.refreshRequest;
    }

    const refreshToken = localStorage.getItem(REFRESH_TOKEN_STORAGE_KEY);
    if (!refreshToken) {
      return null;
    }

    const accessToken = this.getAccessToken();
    this.refreshRequest = this.refreshAccessTokenWithLock(refreshToken, accessToken)
      .catch(() => null)
      .finally(() => {
        this.refreshRequest = null;
      });

    return this.refreshRequest;
  }

  private async refreshAccessTokenWithLock(
    refreshToken: string,
    accessToken: string | null,
  ): Promise<string | null> {
    const lockManager = typeof navigator !== 'undefined' ? navigator.locks : undefined;
    if (!lockManager) {
      return this.executeRefreshToken(refreshToken);
    }

    return lockManager.request(REFRESH_LOCK_NAME, { mode: 'exclusive' }, async () => {
      // A different tab may have completed a rotation while this tab was
      // waiting for the lock. Re-read shared storage before using the token
      // captured by the original 401 response.
      const latestRefreshToken = localStorage.getItem(REFRESH_TOKEN_STORAGE_KEY);
      const latestAccessToken = this.getAccessToken();
      if (!latestRefreshToken) {
        return null;
      }

      if (latestRefreshToken !== refreshToken || latestAccessToken !== accessToken) {
        return latestAccessToken;
      }

      return this.executeRefreshToken(latestRefreshToken);
    });
  }

  private async executeRefreshToken(refreshToken: string): Promise<string | null> {
    try {
      const body = new URLSearchParams({
        grant_type: 'refresh_token',
        client_id: OIDC_CLIENT_ID,
        refresh_token: refreshToken,
      });

      const response = await firstValueFrom(
        this.http.post<TokenResponseDto>(`${this.getAuthorityUrl()}/connect/token`, body.toString(), {
          headers: new HttpHeaders({
            'Content-Type': 'application/x-www-form-urlencoded',
          }),
        }),
      );

      if (localStorage.getItem(REFRESH_TOKEN_STORAGE_KEY) !== refreshToken) {
        return this.getAccessToken();
      }
      if (!response?.access_token) {
        this.clearLocalState(true);
        return null;
      }

      return this.persistTokenResponse(response);
    } catch {
      if (localStorage.getItem(REFRESH_TOKEN_STORAGE_KEY) !== refreshToken) {
        return this.getAccessToken();
      }
      this.clearLocalState(true);
      return null;
    }
  }

  private extractUserName(token: string): string | null {
    return this.pickUserName({
      preferred_username: this.extractJwtClaim(token, 'preferred_username'),
      name: this.extractJwtClaim(token, 'name'),
      email: this.extractJwtClaim(token, 'email'),
      sub: this.extractJwtClaim(token, 'sub'),
    });
  }

  user(): { preferred_username?: string; name?: string } | null {
    if (this.isLogin && this.userName) {
      return {
        preferred_username: this.userName,
        name: this.userName
      };
    }
    return null;
  }

  logout(): void {
    this.clearLocalState(true);
  }

  getSessionId(): string | null {
    return this.sessionId ?? localStorage.getItem('sessionId');
  }

  getAccessToken(): string | null {
    return localStorage.getItem('accessToken');
  }

  handleUnauthorized(): void {
    this.clearLocalState(true);
  }

  logoutFromServer(): void {
    const idToken = localStorage.getItem(ID_TOKEN_STORAGE_KEY);
    const logoutUrl = new URL(`${this.getAuthorityUrl()}/connect/logout`);
    logoutUrl.searchParams.set('client_id', OIDC_CLIENT_ID);
    logoutUrl.searchParams.set('post_logout_redirect_uri', window.location.origin);
    if (idToken) {
      logoutUrl.searchParams.set('id_token_hint', idToken);
    }

    this.clearLocalState(false);
    window.location.assign(logoutUrl.toString());
  }
}
