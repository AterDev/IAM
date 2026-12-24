import { TextEncoder } from 'node:util';
import { AuthService } from './auth.service';

describe('Admin menu roles', () => {
  it('reads only the standard roles array claim', () => {
    const auth = Object.create(AuthService.prototype) as AuthService;
    const token = (claims: object) => `header.${btoa(JSON.stringify(claims))}.signature`;
    expect(auth.getRoles(token({ roles: ['AdminUser', 'User'] }))).toEqual(['AdminUser', 'User']);
    expect(auth.getRoles(token({ roles: 'AdminUser' }))).toEqual([]);
    expect(auth.getRoles(token({ role: ['AdminUser', 'User'] }))).toEqual([]);
    expect(auth.getRoles(token({ 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role': 'SuperAdmin' })))
      .toEqual([]);
    expect(auth.getRoles(token({}))).toEqual([]);
  });
});

describe('PKCE S256', () => {
  it('matches RFC 7636 Appendix B without SubtleCrypto', async () => {
    const encoder = Object.getOwnPropertyDescriptor(globalThis, 'TextEncoder');
    const subtle = Object.getOwnPropertyDescriptor(crypto, 'subtle');
    try {
      Object.defineProperty(globalThis, 'TextEncoder', { configurable: true, value: TextEncoder });
      Object.defineProperty(crypto, 'subtle', { configurable: true, value: undefined });
      const challenge = await AuthService.prototype['buildPkceChallenge'](
        'dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk',
      );
      expect(challenge).toBe('E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM');
    } finally {
      if (encoder) Object.defineProperty(globalThis, 'TextEncoder', encoder);
      else Reflect.deleteProperty(globalThis, 'TextEncoder');
      if (subtle) Object.defineProperty(crypto, 'subtle', subtle);
      else Reflect.deleteProperty(crypto, 'subtle');
    }
  });
});

describe('refresh token rotation', () => {
  it('shares one lock and reuses a rotation completed by another tab', async () => {
    const original = Object.getOwnPropertyDescriptor(navigator, 'locks');
    const auth = Object.create(AuthService.prototype) as AuthService;
    const request = jest.fn(async (_name, _options, run) => {
      await Promise.resolve();
      localStorage.setItem('iam.admin.refreshToken', 'rotated');
      localStorage.setItem('accessToken', 'new');
      return run();
    });
    try {
      Object.defineProperty(navigator, 'locks', { configurable: true, value: { request } });
      localStorage.setItem('iam.admin.refreshToken', 'initial');
      localStorage.setItem('accessToken', 'old');
      const tokens = await Promise.all([auth.refreshAccessToken(), auth.refreshAccessToken()]);
      expect(tokens).toEqual(['new', 'new']);
      expect(request).toHaveBeenCalledTimes(1);
    } finally {
      localStorage.removeItem('iam.admin.refreshToken');
      localStorage.removeItem('accessToken');
      if (original) Object.defineProperty(navigator, 'locks', original);
      else Reflect.deleteProperty(navigator, 'locks');
    }
  });
});
