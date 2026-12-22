import { Component, Inject, OnInit, signal } from '@angular/core';
import { FormControl } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { CommonFormModules } from 'src/app/modules/share/shared-modules';
import { ApiClient } from 'src/app/services/api/api-client';
import { RoleItemDto } from 'src/app/services/api/models/iammod/role-item-dto.model';
import { I18N_KEYS } from 'src/app/modules/share/i18n-keys';
import { TranslateService } from '@ngx-translate/core';

@Component({
  selector: 'app-user-role-assign',
  imports: [...CommonFormModules, MatDialogModule],
  templateUrl: './role-assign.html',
})
export class UserRoleAssignComponent implements OnInit {
  readonly i18n = I18N_KEYS;
  readonly roles = signal<RoleItemDto[]>([]);
  readonly selectedRoleIds = new FormControl<string[]>([], { nonNullable: true });
  isLoading = signal(true);
  isSubmitting = false;

  constructor(
    private readonly api: ApiClient,
    private readonly dialogRef: MatDialogRef<UserRoleAssignComponent>,
    private readonly snackBar: MatSnackBar,
    private readonly translate: TranslateService,
    @Inject(MAT_DIALOG_DATA) readonly data: { userIds: string[] },
  ) {}

  ngOnInit(): void {
    this.api.roles.getAllRoles().subscribe({
      next: roles => { this.roles.set(roles); this.isLoading.set(false); },
      error: () => { this.isLoading.set(false); this.dialogRef.close(false); },
    });
  }

  submit(): void {
    if (this.isSubmitting || this.selectedRoleIds.value.length === 0) return;
    this.isSubmitting = true;
    this.api.users.assignRolesToUsers({ userIds: this.data.userIds, roleIds: this.selectedRoleIds.value }).subscribe({
      next: () => {
        this.snackBar.open(this.translate.instant(this.i18n.iam.user.rolesAssigned), this.translate.instant(this.i18n.iam.common.close), { duration: 3000 });
        this.dialogRef.close(true);
      },
      error: () => {
        this.isSubmitting = false;
        this.snackBar.open(this.translate.instant(this.i18n.iam.user.rolesAssignFailed), this.translate.instant(this.i18n.iam.common.close), { duration: 3000 });
      },
    });
  }
}
