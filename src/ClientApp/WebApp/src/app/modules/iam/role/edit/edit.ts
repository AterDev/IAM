import { Component, OnInit, Inject } from '@angular/core';
import { CommonModules, CommonFormModules } from 'src/app/modules/share/shared-modules';
import { FormBuilder, FormGroup, FormControl, Validators } from '@angular/forms';
import { MatDialogRef, MatDialogModule, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TranslateService } from '@ngx-translate/core';
import { ApiClient } from 'src/app/services/api/api-client';
import { RoleItemDto } from 'src/app/services/api/models/iammod/role-item-dto.model';
import { RoleUpdateDto } from 'src/app/services/api/models/iammod/role-update-dto.model';
import { I18N_KEYS } from 'src/app/modules/share/i18n-keys';

@Component({
  selector: 'app-edit',
  imports: [
    ...CommonModules,
    ...CommonFormModules,
    MatDialogModule
  ],
  templateUrl: './edit.html',
  styleUrls: ['./edit.scss']
})
export class RoleEditComponent implements OnInit {
  readonly i18n = I18N_KEYS;
  roleForm!: FormGroup;
  isSubmitting = false;

  constructor(
    private fb: FormBuilder,
    private api: ApiClient,
    private dialogRef: MatDialogRef<RoleEditComponent>,
    private snackBar: MatSnackBar,
    private translate: TranslateService,
    @Inject(MAT_DIALOG_DATA) public data: RoleItemDto
  ) {}

  ngOnInit(): void {
    this.roleForm = this.fb.group({
      name: [this.data.name, [Validators.required, Validators.minLength(2)]],
      description: [this.data.description || '']
    });
  }

  get name() {
    return this.roleForm.get('name') as FormControl;
  }

  get description() {
    return this.roleForm.get('description') as FormControl;
  }

  onSubmit(): void {
    if (this.roleForm.valid && !this.isSubmitting) {
      this.isSubmitting = true;
      
      const updateData: RoleUpdateDto = {
        name: this.roleForm.value.name,
        description: this.roleForm.value.description || null
      };

      this.api.roles.updateRole(this.data.id, updateData).subscribe({
        next: () => {
          this.snackBar.open(
            this.translate.instant(this.i18n.iam.success.roleUpdated),
            this.translate.instant(this.i18n.iam.common.close),
            { duration: 3000 }
          );
          this.dialogRef.close(true);
        },
        error: (error) => {
          console.error('Failed to update role:', error);
          this.isSubmitting = false;
          if (error?.handledByInterceptor) {
            return;
          }
          this.snackBar.open(
            this.translate.instant(this.i18n.iam.error.updateRoleFailed),
            this.translate.instant(this.i18n.iam.common.close),
            { duration: 3000 }
          );
        }
      });
    }
  }

  onCancel(): void {
    this.dialogRef.close();
  }
}
