import { Component, OnInit } from '@angular/core';
import { CommonModules, CommonFormModules } from 'src/app/modules/share/shared-modules';
import { FormBuilder, FormGroup, FormControl, Validators, FormArray } from '@angular/forms';
import { MatDialogRef, MatDialogModule } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatChipsModule } from '@angular/material/chips';
import { MatIconModule } from '@angular/material/icon';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { ApiClient } from 'src/app/services/api/api-client';
import { ScopeAddDto } from 'src/app/services/api/models/iammod/scope-add-dto.model';
import { TranslateService } from '@ngx-translate/core';
import { I18N_KEYS } from 'src/app/modules/share/i18n-keys';

@Component({
  selector: 'app-add',
  imports: [
    ...CommonModules,
    ...CommonFormModules,
    MatDialogModule,
    MatChipsModule,
    MatIconModule,
    MatCheckboxModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './add.html',
  styleUrls: ['./add.scss']
})
export class ScopeAddComponent implements OnInit {
  readonly i18n = I18N_KEYS;
  scopeForm!: FormGroup;
  isSubmitting = false;

  constructor(
    private fb: FormBuilder,
    private api: ApiClient,
    private dialogRef: MatDialogRef<ScopeAddComponent>,
    private snackBar: MatSnackBar,
    private translate: TranslateService
  ) {}

  ngOnInit(): void {
    this.scopeForm = this.fb.group({
      name: ['', [Validators.required, Validators.minLength(2)]],
      displayName: ['', [Validators.required]],
      description: [''],
      required: [false],
      emphasize: [false],
      claims: this.fb.array([]),
      newClaim: ['']
    });
  }

  get name() {
    return this.scopeForm.get('name') as FormControl;
  }

  get displayName() {
    return this.scopeForm.get('displayName') as FormControl;
  }

  get description() {
    return this.scopeForm.get('description') as FormControl;
  }

  get required() {
    return this.scopeForm.get('required') as FormControl;
  }

  get emphasize() {
    return this.scopeForm.get('emphasize') as FormControl;
  }

  get newClaim() {
    return this.scopeForm.get('newClaim') as FormControl;
  }

  get claims(): FormArray {
    return this.scopeForm.get('claims') as FormArray;
  }

  addClaim(): void {
    const claim = this.newClaim.value?.trim();
    if (claim) {
      this.claims.push(this.fb.control(claim));
      this.newClaim.setValue('');
    }
  }

  removeClaim(index: number): void {
    this.claims.removeAt(index);
  }

  onSubmit(): void {
    if (this.scopeForm.invalid) {
      Object.keys(this.scopeForm.controls).forEach(key => {
        this.scopeForm.get(key)?.markAsTouched();
      });
      return;
    }

    this.isSubmitting = true;
    const formValue = this.scopeForm.value;
    const dto: ScopeAddDto = {
      name: formValue.name,
      displayName: formValue.displayName,
      description: formValue.description || null,
      required: formValue.required,
      emphasize: formValue.emphasize,
      claims: this.claims.value
    };

    this.api.scopes.createScope(dto).subscribe({
      next: () => {
        this.snackBar.open(
          this.translate.instant(this.i18n.iam.scope.createSuccess),
          this.translate.instant(this.i18n.iam.common.close),
          { duration: 3000 }
        );
        this.dialogRef.close(true);
      },
      error: (error) => {
        this.isSubmitting = false;
        if (error?.handledByInterceptor) {
          return;
        }
        const errorMsg = error?.error?.message || this.translate.instant(this.i18n.iam.error.createScopeFailed);
        this.snackBar.open(errorMsg, this.translate.instant(this.i18n.iam.common.close), { duration: 3000 });
      }
    });
  }

  onCancel(): void {
    this.dialogRef.close(false);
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
    return '';
  }
}
