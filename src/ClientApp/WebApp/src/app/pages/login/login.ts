import { ChangeDetectionStrategy, ChangeDetectorRef, Component, inject, OnInit } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { toSignal } from '@angular/core/rxjs-interop';
import { catchError, of } from 'rxjs';
import { SysConfigService } from 'src/app/services/api/services/sys-config.service';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { AuthService } from 'src/app/services/auth.service';
import { I18N_KEYS } from 'src/app/modules/share/i18n-keys';

@Component({
  selector: 'app-login',
  imports: [
    MatButtonModule,
    TranslateModule
  ],
  templateUrl: './login.html',
  styleUrls: ['./login.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class Login implements OnInit {
  readonly branding = toSignal(inject(SysConfigService).getPublicWebsiteSettings().pipe(
    catchError(() => of(null))
  ));
  private authService = inject(AuthService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  private translate = inject(TranslateService);
  private changeDetector = inject(ChangeDetectorRef);

  i18nKeys = I18N_KEYS;
  isLoading = false;
  errorMessage = '';
  private returnUrl = '/user/list';

  ngOnInit(): void {
    this.returnUrl = this.route.snapshot.queryParamMap.get('returnUrl')
      ?? this.authService.peekReturnUrl()
      ?? '/user/list';

    this.authService.updateUserLoginState();
    if (this.authService.isAuthenticated()) {
      this.router.navigateByUrl(this.authService.consumeReturnUrl(this.returnUrl));
    }
  }

  startLogin(): void {
    this.isLoading = true;
    this.errorMessage = '';

    void this.authService.startLogin(this.returnUrl).catch((error: unknown) => {
      this.errorMessage = this.translate.instant(this.i18nKeys.login.unifiedError);
      this.isLoading = false;
      this.changeDetector.markForCheck();
      console.error('Login error:', error);
    });
  }
}
