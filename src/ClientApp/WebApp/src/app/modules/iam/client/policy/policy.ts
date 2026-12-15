import { Component, Inject, OnInit, signal } from '@angular/core';
import { CommonModules, CommonFormModules } from 'src/app/modules/share/shared-modules';
import { AbstractControl, FormBuilder, FormGroup, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TranslateService } from '@ngx-translate/core';
import { ApiClient } from 'src/app/services/api/api-client';
import { I18N_KEYS } from 'src/app/modules/share/i18n-keys';
import { AuthorizationPolicyDetailDto } from 'src/app/services/api/models/iammod/authorization-policy-detail-dto.model';
import { AuthorizationPolicyUpdateDto } from 'src/app/services/api/models/iammod/authorization-policy-update-dto.model';

@Component({
  selector: 'app-authorization-policy',
  imports: [
    ...CommonModules,
    ...CommonFormModules,
    MatDialogModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './policy.html',
  styleUrls: ['./policy.scss']
})
export class AuthorizationPolicyComponent implements OnInit {
  readonly i18n = I18N_KEYS;
  policyForm!: FormGroup;
  isLoading = signal(true);
  isSubmitting = signal(false);
  loadFailed = signal(false);
  readonly defaults = signal<AuthorizationPolicyDetailDto | null>(null);
  effectivePolicy = signal<AuthorizationPolicyDetailDto | null>(null);

  constructor(
    private fb: FormBuilder,
    private api: ApiClient,
    private dialogRef: MatDialogRef<AuthorizationPolicyComponent>,
    private snackBar: MatSnackBar,
    private translate: TranslateService,
    @Inject(MAT_DIALOG_DATA) public data: { clientId?: string } | null
  ) { }

  get isClientPolicy(): boolean {
    return !!this.data?.clientId;
  }

  ngOnInit(): void {
    this.policyForm = this.fb.group({
      consentDays: [null, this.numberValidators(1, 3650)],
      accessTokenMinutes: [null, this.numberValidators(1, 1440)],
      refreshTokenDays: [null, this.numberValidators(1, 365)],
      authorizationCodeMinutes: [null, this.numberValidators(1, 10)],
      sessionMinutes: [null, this.numberValidators(1, 1440)],
      rememberMeDays: [null, this.numberValidators(1, 365)],
      requireConsent: [null, this.isClientPolicy ? [] : [Validators.required]],
      allowPermanentConsent: [null, this.isClientPolicy ? [] : [Validators.required]]
    });
    this.loadPolicy();
  }

  loadPolicy(): void {
    this.isLoading.set(true);
    this.loadFailed.set(false);
    const request = this.isClientPolicy
      ? this.api.authorizationPolicies.getPolicy(this.data!.clientId!)
      : this.api.authorizationPolicies.getDefaults();
    request.subscribe({
      next: (policy) => {
        this.policyForm.patchValue(policy.values ?? {});
        this.defaults.set(policy.defaults);
        this.effectivePolicy.set(policy.effective);
        this.isLoading.set(false);
      },
      error: (error) => {
        console.error('[AuthorizationPolicy] Failed to load policy:', error);
        this.snackBar.open(
          this.translate.instant(this.i18n.iam.client.policyLoadFailed),
          this.translate.instant(this.i18n.iam.common.close),
          { duration: 4000 }
        );
        this.loadFailed.set(true);
        this.isLoading.set(false);
      }
    });
  }

  onSubmit(): void {
    if (this.isSubmitting() || this.policyForm.invalid || this.isLoading() || this.loadFailed()) {
      this.policyForm.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    const values = this.policyForm.getRawValue() as AuthorizationPolicyUpdateDto;
    const request = this.isClientPolicy
      ? this.api.authorizationPolicies.updatePolicy(this.data!.clientId!, values)
      : this.api.authorizationPolicies.updateDefaults(values);
    request.subscribe({
      next: () => {
        this.snackBar.open(
          this.translate.instant(this.i18n.iam.client.policySaveSuccess),
          this.translate.instant(this.i18n.iam.common.close),
          { duration: 3000 }
        );
        this.dialogRef.close(true);
      },
      error: (error) => {
        console.error('[AuthorizationPolicy] Failed to save policy:', error);
        this.isSubmitting.set(false);
        this.snackBar.open(
          this.translate.instant(this.i18n.iam.client.policySaveFailed),
          this.translate.instant(this.i18n.iam.common.close),
          { duration: 4000 }
        );
      }
    });
  }

  private numberValidators(min: number, max: number) {
    return this.isClientPolicy
      ? [this.integerValidator, Validators.min(min), Validators.max(max)]
      : [this.integerValidator, Validators.required, Validators.min(min), Validators.max(max)];
  }

  private readonly integerValidator: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
    return control.value === null || control.value === undefined || control.value === '' || Number.isInteger(control.value)
      ? null
      : { integer: true };
  }

  onCancel(): void {
    this.dialogRef.close(false);
  }

  getErrorMessage(controlName: string): string {
    const control = this.policyForm.get(controlName);
    if (!control?.errors) {
      return '';
    }
    if (control.hasError('required')) {
      return this.translate.instant(this.i18n.iam.error.required);
    }
    if (control.hasError('integer')) {
      return this.translate.instant(this.i18n.iam.client.policyInteger);
    }
    if (control.hasError('min')) {
      return this.translate.instant(this.i18n.iam.client.policyMinimum, { value: control.errors['min'].min });
    }
    if (control.hasError('max')) {
      return this.translate.instant(this.i18n.iam.client.policyMaximum, { value: control.errors['max'].max });
    }
    return '';
  }
}
