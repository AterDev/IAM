import { Component, OnInit, signal, computed } from '@angular/core';
import { CommonModules, BaseMatModules, CommonFormModules } from 'src/app/modules/share/shared-modules';
import { MatTableModule } from '@angular/material/table';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatChipsModule } from '@angular/material/chips';
import { MatDialogModule, MatDialog } from '@angular/material/dialog';
import { ApiClient } from 'src/app/services/api/api-client';
import { UserItemDto } from 'src/app/services/api/models/iammod/user-item-dto.model';
import { PageList } from 'src/app/services/api/models/perigon/page-list.model';
import { Router } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ConfirmDialogComponent } from 'src/app/modules/share/components/confirm-dialog/confirm-dialog.component';
import { UserEditComponent } from '../edit/edit';
import { UserAddComponent } from '../add/add';
import { I18N_KEYS } from 'src/app/modules/share/i18n-keys';
import { TranslateService } from '@ngx-translate/core';
import { isLockoutActive } from '../lockout';

@Component({
  selector: 'app-list',
  imports: [
    ...CommonModules,
    ...BaseMatModules,
    ...CommonFormModules,
    MatTableModule,
    MatPaginatorModule,
    MatCheckboxModule,
    MatChipsModule,
    MatDialogModule,
    FormsModule
  ],
  templateUrl: './list.html',
  styleUrls: ['./list.scss']
})
export class UserListComponent implements OnInit {
  readonly i18n = I18N_KEYS;
  readonly isUserLocked = isLockoutActive;
  displayedColumns: string[] = ['select', 'userName', 'email', 'phoneNumber', 'lockoutEnabled', 'createdTime', 'actions'];

  // Use signals only for reactive template values
  dataSource = signal<UserItemDto[]>([]);
  total = signal(0);
  selectedIds = signal<Set<string>>(new Set());

  // Regular properties for non-reactive values
  pageSize = 10;
  pageIndex = 0;
  isLoading = signal(false);
  searchText = '';
  lockoutEnabled: boolean | null = null;

  // Computed
  allSelected = computed(() => {
    const data = this.dataSource();
    const selected = this.selectedIds();
    return data.length > 0 && data.every(item => selected.has(item.id));
  });

  someSelected = computed(() => {
    const data = this.dataSource();
    const selected = this.selectedIds();
    return selected.size > 0 && !this.allSelected();
  });

  constructor(
    private api: ApiClient,
    private router: Router,
    private dialog: MatDialog,
    private snackBar: MatSnackBar,
    private translate: TranslateService
  ) { }

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.isLoading.set(true);

    this.api.users.getUsers(
      this.searchText || null,
      this.searchText || null,
      this.searchText || null,
      this.lockoutEnabled,
      null,
      null,
      this.pageIndex + 1,
      this.pageSize,
      null
    ).subscribe({
      next: (result: PageList<UserItemDto>) => {
        this.dataSource.set(result.data);
        this.total.set(result.count);
        this.isLoading.set(false);
      },
      error: () => {
        this.isLoading.set(false);
      }
    });
  }

  onPageChange(event: PageEvent): void {
    this.pageIndex = event.pageIndex;
    this.pageSize = event.pageSize;
    this.loadData();
  }

  onSearch(): void {
    this.pageIndex = 0;
    this.loadData();
  }

  toggleSelectAll(): void {
    if (this.allSelected()) {
      this.selectedIds.set(new Set());
    } else {
      this.selectedIds.set(new Set(this.dataSource().map(item => item.id)));
    }
  }

  toggleSelect(id: string): void {
    const selected = new Set(this.selectedIds());
    if (selected.has(id)) {
      selected.delete(id);
    } else {
      selected.add(id);
    }
    this.selectedIds.set(selected);
  }

  openAddDialog(): void {
    const dialogRef = this.dialog.open(UserAddComponent, {
      width: '600px'
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result) {
        this.loadData();
      }
    });
  }

  openEditDialog(user: UserItemDto): void {
    const dialogRef = this.dialog.open(UserEditComponent, {
      width: '600px',
      data: { userId: user.id }
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result) {
        this.loadData();
      }
    });
  }

  viewDetail(user: UserItemDto): void {
    this.router.navigate(['/user/detail', user.id]);
  }

  toggleUserStatus(user: UserItemDto): void {
    const isLocked = isLockoutActive(user.lockoutEnd);
    const lockoutEnd = isLocked ? null : new Date(Date.now() + 365 * 24 * 60 * 60 * 1000);

    this.api.users.updateStatus(user.id, lockoutEnd as any).subscribe({
      next: () => {
        this.snackBar.open(
          isLocked ? this.translate.instant(this.i18n.iam.user.statusUnlocked) : this.translate.instant(this.i18n.iam.user.statusLocked),
          this.translate.instant(this.i18n.iam.common.close),
          { duration: 3000 }
        );
        this.loadData();
      },
      error: () => {
        this.snackBar.open(this.translate.instant(this.i18n.iam.user.statusUpdateFailed), this.translate.instant(this.i18n.iam.common.close), { duration: 3000 });
      }
    });
  }

  deleteUser(user: UserItemDto): void {
    const dialogRef = this.dialog.open(ConfirmDialogComponent, {
      width: '400px',
      data: {
        title: this.translate.instant(this.i18n.iam.user.deleteConfirmTitle),
        message: this.translate.instant(this.i18n.iam.user.deleteConfirmMessage, { userName: user.userName })
      }
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result) {
        this.api.users.deleteUser(user.id, false).subscribe({
          next: () => {
            this.snackBar.open(this.translate.instant(this.i18n.iam.user.deletedSuccess), this.translate.instant(this.i18n.iam.common.close), { duration: 3000 });
            this.loadData();
          },
          error: () => {
            this.snackBar.open(this.translate.instant(this.i18n.iam.user.deleteFailed), this.translate.instant(this.i18n.iam.common.close), { duration: 3000 });
          }
        });
      }
    });
  }

  batchLock(): void {
    const selectedIds = Array.from(this.selectedIds());
    if (selectedIds.length === 0) {
      this.snackBar.open(this.translate.instant(this.i18n.iam.user.selectLock), this.translate.instant(this.i18n.iam.common.close), { duration: 3000 });
      return;
    }

    const lockoutEnd = new Date(Date.now() + 365 * 24 * 60 * 60 * 1000);
    let completed = 0;

    selectedIds.forEach(id => {
      this.api.users.updateStatus(id, lockoutEnd as any).subscribe({
        next: () => {
          completed++;
          if (completed === selectedIds.length) {
            this.snackBar.open(this.translate.instant(this.i18n.iam.user.batchLocked, { count: selectedIds.length }), this.translate.instant(this.i18n.iam.common.close), { duration: 3000 });
            this.selectedIds.set(new Set());
            this.loadData();
          }
        },
        error: () => {
          completed++;
          if (completed === selectedIds.length) {
            this.loadData();
          }
        }
      });
    });
  }

  batchUnlock(): void {
    const selectedIds = Array.from(this.selectedIds());
    if (selectedIds.length === 0) {
      this.snackBar.open(this.translate.instant(this.i18n.iam.user.selectUnlock), this.translate.instant(this.i18n.iam.common.close), { duration: 3000 });
      return;
    }

    let completed = 0;

    selectedIds.forEach(id => {
      this.api.users.updateStatus(id, null as any).subscribe({
        next: () => {
          completed++;
          if (completed === selectedIds.length) {
            this.snackBar.open(this.translate.instant(this.i18n.iam.user.batchUnlocked, { count: selectedIds.length }), this.translate.instant(this.i18n.iam.common.close), { duration: 3000 });
            this.selectedIds.set(new Set());
            this.loadData();
          }
        },
        error: () => {
          completed++;
          if (completed === selectedIds.length) {
            this.loadData();
          }
        }
      });
    });
  }
}
