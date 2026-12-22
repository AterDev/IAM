import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { ApiClient } from 'src/app/services/api/api-client';
import { I18N_KEYS } from 'src/app/modules/share/i18n-keys';

@Component({
  selector: 'app-website-settings',
  standalone: true,
  imports: [ReactiveFormsModule, TranslateModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatProgressSpinnerModule],
  templateUrl: './website-settings.html',
  styleUrl: './website-settings.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WebsiteSettingsComponent {
  readonly i18n = I18N_KEYS;
  readonly isLoading = signal(true);
  readonly loadFailed = signal(false);
  readonly isSaving = signal(false);
  readonly errorMessage = signal('');
  readonly previewEnterpriseName = signal('');
  readonly previewLogoUrl = signal('');
  readonly logoFailed = signal(false);

  readonly form = new FormGroup({
    enterpriseName: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    logoUrl: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(2048), this.logoUrlValidator()] }),
  });

  private readonly destroyRef = inject(DestroyRef);
  private readonly api = inject(ApiClient);
  private readonly snackBar = inject(MatSnackBar);
  private readonly translate = inject(TranslateService);

  constructor() {
    this.load();
  }

  get enterpriseName(): FormControl<string> {
    return this.form.controls.enterpriseName;
  }

  get logoUrl(): FormControl<string> {
    return this.form.controls.logoUrl;
  }

  load(): void {
    this.isLoading.set(true);
    this.loadFailed.set(false);
    this.errorMessage.set('');
    this.api.sysConfig.getWebsiteSettings().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: settings => {
        this.form.setValue({ enterpriseName: settings.enterpriseName ?? '', logoUrl: settings.logoUrl ?? '' });
        this.updatePreview();
        this.isLoading.set(false);
      },
      error: () => {
        this.isLoading.set(false);
        this.loadFailed.set(true);
        this.errorMessage.set(this.translate.instant(this.i18n.iam.websiteSettings.loadFailed));
      },
    });
  }

  save(): void {
    if (this.loadFailed() || this.form.invalid || this.isSaving()) {
      this.form.markAllAsTouched();
      return;
    }
    this.isSaving.set(true);
    this.errorMessage.set('');
    this.api.sysConfig.updateWebsiteSettings(this.form.getRawValue()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: settings => {
        this.form.setValue({ enterpriseName: settings.enterpriseName ?? '', logoUrl: settings.logoUrl ?? '' });
        this.updatePreview();
        this.isSaving.set(false);
        this.snackBar.open(this.translate.instant(this.i18n.iam.websiteSettings.saved), undefined, { duration: 3000 });
      },
      error: () => {
        this.isSaving.set(false);
        this.errorMessage.set(this.translate.instant(this.i18n.iam.websiteSettings.saveFailed));
      },
    });
  }

  updatePreview(): void {
    this.previewEnterpriseName.set(this.enterpriseName.value.trim());
    const logo = this.logoUrl.valid ? this.logoUrl.value.trim() : '';
    if (logo !== this.previewLogoUrl()) {
      this.logoFailed.set(false);
      this.previewLogoUrl.set(logo);
    }
  }

  private logoUrlValidator(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null =>
      this.isLegalLogoUrl(String(control.value ?? '')) ? null : { pattern: true };
  }

  private isLegalLogoUrl(value: string): boolean {
    const trimmed = value.trim();
    if (!trimmed) return true;
    if (trimmed.includes('\\') || /[\r\n\t]/.test(value)) return false;
    if (trimmed.startsWith('/')) return !trimmed.startsWith('//');
    if (!/^https:\/\/[^/\s]/i.test(trimmed) || /\s/.test(trimmed)) return false;
    try {
      const url = new URL(trimmed);
      return !url.username && !url.password;
    } catch {
      return false;
    }
  }
}
