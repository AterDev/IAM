import { Injectable, inject } from '@angular/core';
import { HttpRequest, HttpHandler, HttpEvent, HttpInterceptor, HttpErrorResponse } from '@angular/common/http';

import { catchError, switchMap } from 'rxjs/operators';
import { MatSnackBar } from '@angular/material/snack-bar';
import { from, Observable, of, throwError } from 'rxjs';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { AuthService } from './services/auth.service';

export interface InterceptorError {
  detail: string;
  status: number;
  handledByInterceptor: true;
}

@Injectable()
export class CustomerHttpInterceptor implements HttpInterceptor {
  private snb = inject(MatSnackBar);
  private router = inject(Router);
  private auth = inject(AuthService);
  private readonly translate = inject(TranslateService);

  private get english(): boolean {
    return this.translate.getCurrentLang()?.toLowerCase().split('-')[0] === 'en';
  }

  private readonly refreshAttemptHeader = 'X-Refresh-Attempt';
  
  intercept(request: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    if (!request.headers.has('Accept-Language')) {
      request = request.clone({ setHeaders: { 'Accept-Language': this.english ? 'en-US' : 'zh-CN' } });
    }
    return next.handle(request)
      .pipe(
        catchError((error: HttpErrorResponse) => {
          if (this.shouldRefreshToken(request, error)) {
            return from(this.auth.refreshAccessToken()).pipe(
              catchError(() => of(null)),
              switchMap((accessToken) => {
                if (!accessToken) {
                  return this.handleError(error);
                }

                const retriedRequest = request.clone({
                  setHeaders: {
                    Authorization: `Bearer ${accessToken}`,
                    [this.refreshAttemptHeader]: 'true',
                  },
                });

                return next.handle(retriedRequest).pipe(
                  catchError((retryError: HttpErrorResponse) => this.handleError(retryError))
                );
              })
            );
          }

          return this.handleError(error);
        })
      );
  }

  private shouldRefreshToken(request: HttpRequest<any>, error: HttpErrorResponse): boolean {
    if (error.status !== 401) {
      return false;
    }

    if (request.headers.has(this.refreshAttemptHeader)) {
      return false;
    }

    if (request.url.includes('/connect/token')) {
      return false;
    }

    return this.auth.hasRefreshToken();
  }

  handleError(error: HttpErrorResponse) {
    if (error.error instanceof Blob) {
      return this.readBlob(error.error).pipe(
        switchMap((text: string) => {
          let errorBody = error.error;
          try {
            errorBody = JSON.parse(text);
          } catch (e) {
            console.error('Error parsing error blob', e);
          }
          const newError = new HttpErrorResponse({
            error: errorBody,
            headers: error.headers,
            status: error.status,
            url: error.url || undefined
          });
          return this.showError(newError);
        })
      );
    }
    return this.showError(error);
  }

  private readBlob(blob: Blob): Observable<string> {
    if (typeof blob.text === 'function') {
      return from(blob.text());
    }

    return new Observable<string>((subscriber) => {
      const reader = new FileReader();
      reader.onload = () => {
        subscriber.next(typeof reader.result === 'string' ? reader.result : '');
        subscriber.complete();
      };
      reader.onerror = () => subscriber.error(reader.error);
      reader.readAsText(blob);
    });
  }

  showError(error: HttpErrorResponse) {
    const { status, error: body } = error;
    const message = [body?.detail, body?.Detail, body?.error_description, body?.errorDescription,
      body?.message, body?.title].find((value): value is string => typeof value === 'string' && !!value.trim());
    let detail = message || this.fallbackMessage(status);
    if (status === 401) {
      if (message === 'session_revoked') {
        detail = this.english ? 'Your session has been revoked. Sign in again.' : '当前会话已被撤销，请重新登录。';
      }
      this.auth.handleUnauthorized();
      this.router.navigate(['/login'], { queryParams: { returnUrl: this.router.url } });
    }
    const traceId = body?.traceId ?? body?.TraceId;
    if (status >= 500 && typeof traceId === 'string') {
      detail += (this.english ? ' Trace ID ' : ' 追踪标识 ') + traceId;
    }
    this.snb.open(detail, this.english ? 'OK' : '了解', { duration: 10000 });
    // The interceptor already showed this message. Consumers can use the marker
    // to reset local state without opening a second, generic snackbar.
    const result: InterceptorError = { detail, status, handledByInterceptor: true };
    return throwError(() => result);
  }

  private fallbackMessage(status: number): string {
    // These fallbacks must also work when the translation files fail to load.
    if (this.english) {
      switch (status) {
        case 0: return 'Unable to connect. Check your network connection.';
        case 400: return 'Check the submitted values and try again.';
        case 401: return 'Please sign in again.';
        case 403: return 'Your account cannot perform this action.';
        case 404: return 'Resource not found. Refresh and try again.';
        case 409: return 'Data conflict. Refresh and check for duplicates.';
        case 429: return 'Too many requests. Try again later.';
        default: return 'Request failed (HTTP ' + status + '). Try again later.';
      }
    }
    switch (status) {
      case 0: return '无法连接服务器，请检查网络连接。';
      case 400: return '请求参数有误，请检查填写内容。';
      case 401: return '登录状态无效，请重新登录。';
      case 403: return '当前账号无权执行此操作。';
      case 404: return '未找到请求的资源，请刷新后重试。';
      case 409: return '数据发生冲突，请刷新并检查重复项。';
      case 429: return '请求过于频繁，请稍后重试。';
      default: return '请求失败（HTTP ' + status + '），请稍后重试。';
    }
  }
}
