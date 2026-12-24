import { HttpErrorResponse, HttpRequest } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router } from '@angular/router';
import { firstValueFrom, throwError } from 'rxjs';
import { CustomerHttpInterceptor } from './customer-http.interceptor';
import { TranslateService } from '@ngx-translate/core';
import { AuthService } from './services/auth.service';

describe('CustomerHttpInterceptor', () => {
  const open = jest.fn();
  const getCurrentLang = jest.fn(() => 'zh');
  beforeEach(() => {
    open.mockClear();
    TestBed.configureTestingModule({ providers: [
      CustomerHttpInterceptor,
      { provide: TranslateService, useValue: { getCurrentLang } },
      { provide: MatSnackBar, useValue: { open } },
      { provide: Router, useValue: {} },
      { provide: AuthService, useValue: { hasRefreshToken: () => true, refreshAccessToken: async () => 'fresh' } },
    ] });
  });

  it('uses the active language and respects an explicit language header', async () => {
    const interceptor = TestBed.inject(CustomerHttpInterceptor);
    const handle = jest.fn().mockReturnValue(throwError(() => new HttpErrorResponse({ status: 404 })));
    const request = new HttpRequest('GET', '/api');
    getCurrentLang.mockReturnValue('en');
    try {
      await expect(firstValueFrom(interceptor.intercept(request, { handle })))
        .rejects.toMatchObject({ detail: 'Resource not found. Refresh and try again.' });
      expect(handle.mock.calls[0][0].headers.get('Accept-Language')).toBe('en-US');
      const explicit = request.clone({ setHeaders: { 'Accept-Language': 'zh' } });
      await expect(firstValueFrom(interceptor.intercept(explicit, { handle }))).rejects.toMatchObject({ status: 404 });
      expect(handle.mock.calls[1][0].headers.get('Accept-Language')).toBe('zh');
    } finally {
      getCurrentLang.mockReturnValue('zh');
    }
  });

  it.each([
    [400, { detail: 'Invalid code', title: 'Bad Request' }, 'Invalid code'],
    [409, { Detail: 'Duplicate name' }, 'Duplicate name'],
    [500, { Detail: 'Failed', TraceId: 'abc' }, 'Failed 追踪标识 abc'],
    [400, { error_description: 'Invalid grant' }, 'Invalid grant'],
    [404, null, '未找到请求的资源，请刷新后重试。'],
  ] as const)('displays the response for %i', async (status, error, detail) => {
    const interceptor = TestBed.inject(CustomerHttpInterceptor);
      await expect(firstValueFrom(interceptor.handleError(new HttpErrorResponse({ status, error }))))
        .rejects.toEqual({ status, detail, handledByInterceptor: true });
    expect(open).toHaveBeenCalledWith(detail, '了解', expect.anything());
  });

  it('parses a problem-details Blob and displays its Detail field', async () => {
    const interceptor = TestBed.inject(CustomerHttpInterceptor);
    const blob = new Blob([
      JSON.stringify({ Title: 'error', Detail: '权限编码已被使用，请更换编码。', Status: 400 }),
    ], { type: 'application/problem+json' });

    await expect(firstValueFrom(interceptor.handleError(new HttpErrorResponse({ status: 400, error: blob }))))
      .rejects.toEqual({ status: 400, detail: '权限编码已被使用，请更换编码。', handledByInterceptor: true });
    expect(open).toHaveBeenCalledWith('权限编码已被使用，请更换编码。', '了解', expect.anything());
  });

  it('keeps the retry failure instead of the original 401', async () => {
    const interceptor = TestBed.inject(CustomerHttpInterceptor);
    const handle = jest.fn()
      .mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 401 })))
      .mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 403, error: { detail: 'Denied' } })));
    await expect(firstValueFrom(interceptor.intercept(new HttpRequest('GET', '/api'), { handle })))
      .rejects.toEqual({ status: 403, detail: 'Denied', handledByInterceptor: true });
    expect(open).toHaveBeenCalledTimes(1);
  });
});
