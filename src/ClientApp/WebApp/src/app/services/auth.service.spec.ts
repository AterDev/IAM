import { TextEncoder } from 'node:util';
import { AuthService } from './auth.service';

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
