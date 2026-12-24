import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TranslateService } from '@ngx-translate/core';
import { throwError } from 'rxjs';
import { ApiClient } from 'src/app/services/api/api-client';
import { PermissionEditComponent } from './edit';

it('keeps the duplicate permission detail visible and allows another save', () => {
  const open = jest.fn();
  const close = jest.fn();
  const create = jest.fn(() => throwError(() => ({
    status: 400, detail: '权限编码已被使用，请更换编码。', handledByInterceptor: true,
  })));
  TestBed.configureTestingModule({ providers: [
    PermissionEditComponent,
    { provide: ApiClient, useValue: { permissions: { create } } },
    { provide: MAT_DIALOG_DATA, useValue: { parentOptions: [] } },
    { provide: MatDialogRef, useValue: { close } },
    { provide: MatSnackBar, useValue: { open } },
    { provide: TranslateService, useValue: { instant: jest.fn() } },
  ] });
  const dialog = TestBed.inject(PermissionEditComponent);
  dialog.form.patchValue({ code: 'existing', name: 'Duplicate' });
  dialog.save();
  expect(create).toHaveBeenCalledTimes(1);
  expect(open).not.toHaveBeenCalled();
  expect(close).not.toHaveBeenCalled();
  expect(dialog.isSaving()).toBe(false);
});
