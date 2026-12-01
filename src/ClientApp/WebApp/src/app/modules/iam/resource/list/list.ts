import { Component, OnInit, signal } from '@angular/core';
import { CommonModules, BaseMatModules, CommonFormModules } from 'src/app/modules/share/shared-modules';
import { MatTableModule } from '@angular/material/table';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatDialog } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TranslateService } from '@ngx-translate/core';
import { ApiClient } from 'src/app/services/api/api-client';
import { ResourceItemDto } from 'src/app/services/api/models/iammod/resource-item-dto.model';
import { PageList } from 'src/app/services/api/models/perigon/page-list.model';
import { ResourceAddComponent } from '../add/add';
import { ResourceEditComponent } from '../edit/edit';
import { ConfirmDialogComponent } from 'src/app/modules/share/components/confirm-dialog/confirm-dialog.component';
import { I18N_KEYS } from 'src/app/modules/share/i18n-keys';

@Component({
  selector: 'app-list',
  imports: [
    ...CommonModules,
    ...BaseMatModules,
    ...CommonFormModules,
    MatTableModule,
    MatPaginatorModule,
    FormsModule
  ],
  templateUrl: './list.html',
  styleUrls: ['./list.scss']
})
export class ResourceListComponent implements OnInit {
  readonly i18n = I18N_KEYS;
  displayedColumns: string[] = ['name', 'displayName', 'description', 'actions'];

  dataSource = signal<ResourceItemDto[]>([]);
  total = signal(0);

  pageSize = 10;
  pageIndex = 0;
  isLoading = signal(false);
  searchText = '';

  constructor(
    private api: ApiClient,
    private router: Router,
    private dialog: MatDialog,
    private snackBar: MatSnackBar,
    private translate: TranslateService
  ) {}

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.isLoading.set(true);

    this.api.resources.getResources(
      this.searchText || null,
      this.searchText || null,
      this.pageIndex + 1,
      this.pageSize,
      null
    ).subscribe({
      next: (res: PageList<ResourceItemDto>) => {
        this.dataSource.set(res.data);
        this.total.set(res.count);
        this.isLoading.set(false);
      },
      error: (error) => {
        console.error('Failed to load resources:', error);
        this.snackBar.open(
          this.translate.instant(this.i18n.iam.error.loadResourcesFailed),
          this.translate.instant(this.i18n.iam.common.close),
          { duration: 3000 }
        );
        this.isLoading.set(false);
      }
    });
  }

  onSearch(): void {
    this.pageIndex = 0;
    this.loadData();
  }

  onPageChange(event: PageEvent): void {
    this.pageSize = event.pageSize;
    this.pageIndex = event.pageIndex;
    this.loadData();
  }

  clearFilters(): void {
    this.searchText = '';
    this.pageIndex = 0;
    this.loadData();
  }

  viewDetail(id: string): void {
    this.router.navigate(['/resource/detail', id]);
  }

  openAddDialog(): void {
    const dialogRef = this.dialog.open(ResourceAddComponent, {
      width: '600px'
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result) {
        this.loadData();
      }
    });
  }

  openEditDialog(resourceId: string): void {
    const dialogRef = this.dialog.open(ResourceEditComponent, {
      width: '600px',
      data: { resourceId }
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result) {
        this.loadData();
      }
    });
  }

  deleteResource(id: string): void {
    const dialogRef = this.dialog.open(ConfirmDialogComponent, {
      width: '400px',
      data: {
        title: this.translate.instant(this.i18n.iam.resource.deleteConfirmTitle),
        message: this.translate.instant(this.i18n.iam.resource.deleteConfirmMessage)
      }
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result) {
        this.api.resources.deleteResource(id).subscribe({
          next: () => {
            this.snackBar.open(
              this.translate.instant(this.i18n.iam.resource.deleteSuccess),
              this.translate.instant(this.i18n.iam.common.close),
              { duration: 3000 }
            );
            this.loadData();
          },
          error: (error) => {
            console.error('Failed to delete resource:', error);
            this.snackBar.open(
              this.translate.instant(this.i18n.iam.error.deleteResourceFailed),
              this.translate.instant(this.i18n.iam.common.close),
              { duration: 3000 }
            );
          }
        });
      }
    });
  }
}
