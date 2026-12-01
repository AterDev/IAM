import { Component, OnInit } from '@angular/core';
import { CommonModules, CommonFormModules } from 'src/app/modules/share/shared-modules';
import { FormBuilder, FormGroup, FormControl, Validators } from '@angular/forms';
import { MatDialogRef, MatDialogModule } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatChipsModule } from '@angular/material/chips';
import { MatIconModule } from '@angular/material/icon';
import { ApiClient } from 'src/app/services/api/api-client';
import { TranslateService } from '@ngx-translate/core';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Clipboard } from '@angular/cdk/clipboard';
import { COMMA, ENTER } from '@angular/cdk/keycodes';
import { MatChipInputEvent } from '@angular/material/chips';
import { ClientAddDto } from 'src/app/services/api/models/iammod/client-add-dto.model';
import { ResourceItemDto } from 'src/app/services/api/models/iammod/resource-item-dto.model';
import { ScopeItemDto } from 'src/app/services/api/models/iammod/scope-item-dto.model';
import { I18N_KEYS } from 'src/app/modules/share/i18n-keys';
import { ClientType } from 'src/app/services/api/models/entity/client-type.model';
import { ApplicationType } from 'src/app/services/api/models/entity/application-type.model';
import { ConsentType } from 'src/app/services/api/models/entity/consent-type.model';

@Component({
  selector: 'app-add',
  imports: [
    ...CommonModules,
    ...CommonFormModules,
    MatDialogModule,
    MatChipsModule,
    MatIconModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './add.html',
  styleUrls: ['./add.scss']
})
export class ClientAddComponent implements OnInit {
  readonly i18n = I18N_KEYS;
  readonly clientType = ClientType;
  readonly applicationTypeEnum = ApplicationType;
  readonly consentTypeEnum = ConsentType;
  clientForm!: FormGroup;
  isSubmitting = false;
  clientSecret: string | null = null;
  secretCopied = false;
  separatorKeysCodes = [ENTER, COMMA];
  showRedirectUriSettings = false;
  
  redirectUris: string[] = [];
  postLogoutRedirectUris: string[] = [];
  scopeIds: string[] = [];
  resourceIds: string[] = [];
  availableResources: ResourceItemDto[] = [];
  availableScopes: ScopeItemDto[] = [];

  constructor(
    private fb: FormBuilder,
    private api: ApiClient,
    private dialogRef: MatDialogRef<ClientAddComponent>,
    private snackBar: MatSnackBar,
    private translate: TranslateService,
    private clipboard: Clipboard
  ) {}

  ngOnInit(): void {
    this.clientForm = this.fb.group({
      clientId: ['', [Validators.required, Validators.minLength(3)]],
      displayName: ['', [Validators.required]],
      description: [''],
      type: [ClientType.Confidential, [Validators.required]],
      requirePkce: [true],
      consentType: [ConsentType.Explicit],
      applicationType: [ApplicationType.Web],
      newRedirectUri: [''],
      newPostLogoutRedirectUri: ['']
    });

    this.applicationType.valueChanges.subscribe((value: ApplicationType | null) => {
      this.syncRedirectUriVisibility(value);
    });
    this.syncRedirectUriVisibility(this.applicationType.value as ApplicationType | null);

    this.loadAvailableScopes();
    this.loadAvailableResources();
  }

  loadAvailableResources(): void {
    this.api.resources.getAll().subscribe({
      next: (resources) => {
        this.availableResources = resources || [];
      },
      error: (error) => {
        console.error('[ClientAdd] Failed to load resources:', error);
      }
    });
  }

  loadAvailableScopes(): void {
    this.api.scopes.getScopes(null, null, null, 1, 100, null).subscribe({
      next: (response) => {
        console.log('[ClientAdd] Available scopes loaded:', response);
        this.availableScopes = response.data || [];
      },
      error: (error) => {
        console.error('[ClientAdd] Failed to load scopes:', error);
      }
    });
  }

  get clientId() {
    return this.clientForm.get('clientId') as FormControl;
  }

  get displayName() {
    return this.clientForm.get('displayName') as FormControl;
  }

  get description() {
    return this.clientForm.get('description') as FormControl;
  }

  get type() {
    return this.clientForm.get('type') as FormControl;
  }

  get applicationType() {
    return this.clientForm.get('applicationType') as FormControl;
  }

  get consentType() {
    return this.clientForm.get('consentType') as FormControl;
  }

  get requirePkce() {
    return this.clientForm.get('requirePkce') as FormControl;
  }

  get newRedirectUri() {
    return this.clientForm.get('newRedirectUri') as FormControl;
  }

  get newPostLogoutRedirectUri() {
    return this.clientForm.get('newPostLogoutRedirectUri') as FormControl;
  }

  addRedirectUri(event: MatChipInputEvent): void {
    const value = (event.value || '').trim();
    if (value && !this.redirectUris.includes(value)) {
      this.redirectUris.push(value);
    }
    event.chipInput?.clear();
    this.clientForm.get('newRedirectUri')?.setValue('');
  }

  removeRedirectUri(index: number): void {
    this.redirectUris.splice(index, 1);
  }

  addPostLogoutRedirectUri(event: MatChipInputEvent): void {
    const value = (event.value || '').trim();
    if (value && !this.postLogoutRedirectUris.includes(value)) {
      this.postLogoutRedirectUris.push(value);
    }
    event.chipInput?.clear();
    this.clientForm.get('newPostLogoutRedirectUri')?.setValue('');
  }

  removePostLogoutRedirectUri(index: number): void {
    this.postLogoutRedirectUris.splice(index, 1);
  }

  addScope(scope: ScopeItemDto): void {
    if (!this.scopeIds.includes(scope.id)) {
      this.scopeIds.push(scope.id);
    }
  }

  removeScope(index: number): void {
    this.scopeIds.splice(index, 1);
  }

  getScopeName(scopeId: string): string {
    return this.availableScopes.find(s => s.id === scopeId)?.displayName || scopeId;
  }

  addResource(resource: ResourceItemDto): void {
    if (!this.resourceIds.includes(resource.id)) {
      this.resourceIds.push(resource.id);
    }
  }

  removeResource(index: number): void {
    this.resourceIds.splice(index, 1);
  }

  getResourceName(resourceId: string): string {
    return this.availableResources.find(r => r.id === resourceId)?.displayName || resourceId;
  }

  copySecret(): void {
    if (this.clientSecret) {
      this.clipboard.copy(this.clientSecret);
      this.secretCopied = true;
      this.snackBar.open(
        this.translate.instant(this.i18n.iam.client.secretCopied),
        this.translate.instant(this.i18n.iam.common.close),
        { duration: 2000 }
      );
      // 复制成功后3秒自动关闭
      setTimeout(() => {
        this.dialogRef.close(true);
      }, 3000);
    }
  }

  onSubmit(): void {
    if (this.clientForm.invalid) {
      Object.keys(this.clientForm.controls).forEach(key => {
        this.clientForm.get(key)?.markAsTouched();
      });
      return;
    }

    this.isSubmitting = true;
    const formValue = this.clientForm.value;
    const dto: ClientAddDto = {
      clientId: formValue.clientId,
      displayName: formValue.displayName,
      description: formValue.description || null,
      type: formValue.type ?? null,
      requirePkce: formValue.requirePkce,
      consentType: formValue.consentType ?? null,
      applicationType: formValue.applicationType ?? null,
      redirectUris: this.redirectUris,
      postLogoutRedirectUris: this.postLogoutRedirectUris,
      scopeIds: this.scopeIds,
      resourceIds: this.resourceIds
    };

    this.api.clients.createClient(dto).subscribe({
      next: (response) => {
        this.clientSecret = response;
        this.snackBar.open(
          this.translate.instant(this.i18n.iam.client.createSuccess),
          this.translate.instant(this.i18n.iam.common.close),
          { duration: 3000 }
        );
        // 在显示secret后，2秒后自动关闭dialog
        setTimeout(() => {
          this.dialogRef.close(true);
        }, 2000);
      },
      error: (error) => {
        this.isSubmitting = false;
        const errorMsg = error?.error?.message || this.translate.instant(this.i18n.iam.error.createClientFailed);
        this.snackBar.open(errorMsg, this.translate.instant(this.i18n.iam.common.close), { duration: 3000 });
      }
    });
  }

  onClose(): void {
    this.dialogRef.close(true);
  }

  onCancel(): void {
    this.dialogRef.close(false);
  }

  private syncRedirectUriVisibility(applicationType: ApplicationType | null): void {
    this.showRedirectUriSettings = applicationType === ApplicationType.Spa;
    if (!this.showRedirectUriSettings) {
      this.redirectUris = [];
      this.postLogoutRedirectUris = [];
    }
  }

  getErrorMessage(control: FormControl | null, fieldName: string): string {
    if (!control) {
      return '';
    }
    if (control.hasError('required')) {
      return this.translate.instant(this.i18n.iam.error.required);
    }
    if (control.hasError('minlength')) {
      const minLength = control.errors?.['minlength'].requiredLength;
      return this.translate.instant(this.i18n.iam.error.minLength, { length: minLength });
    }
    if (control.hasError('maxlength')) {
      const maxLength = control.errors?.['maxlength'].requiredLength;
      return this.translate.instant(this.i18n.iam.error.maxLength, { length: maxLength });
    }
    return '';
  }
}
