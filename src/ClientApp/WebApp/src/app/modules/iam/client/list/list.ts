import { Component, DestroyRef, inject, OnInit, signal, computed, TemplateRef } from '@angular/core';
import { CommonModules, BaseMatModules, CommonFormModules } from 'src/app/modules/share/shared-modules';
import { MatTableModule } from '@angular/material/table';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatChipsModule } from '@angular/material/chips';
import { MatDialogModule, MatDialog } from '@angular/material/dialog';
import { ApiClient } from 'src/app/services/api/api-client';
import { Router } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TranslateService } from '@ngx-translate/core';
import { ConfirmDialogComponent } from 'src/app/modules/share/components/confirm-dialog/confirm-dialog.component';
import { ClientAddComponent } from '../add/add';
import { ClientItemDto } from 'src/app/services/api/models/iammod/client-item-dto.model';
import { PageList } from 'src/app/services/api/models/perigon/page-list.model';
import { EnumTextPipe } from 'src/app/pipe/api/enum-text.pipe';
import { I18N_KEYS } from 'src/app/modules/share/i18n-keys';
import { Clipboard } from '@angular/cdk/clipboard';
import { HttpClient } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, finalize, forkJoin, of } from 'rxjs';
import { OidcConfigurationDto } from 'src/app/services/api/models/iammod/oidc-configuration-dto.model';
import { formatClientConfiguration } from './client-configuration';
import { AuthorizationPolicyComponent } from '../policy/policy';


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
    FormsModule,
    EnumTextPipe,
  ],
  templateUrl: './list.html',
  styleUrls: ['./list.scss']
})
export class ClientListComponent implements OnInit {
  readonly i18n = I18N_KEYS;
  readonly copyingId = signal<string | null>(null);
  private readonly clipboard = inject(Clipboard);
  private readonly http = inject(HttpClient);
  private readonly destroyRef = inject(DestroyRef);

  displayedColumns: string[] = ['select', 'clientId', 'displayName', 'type', 'applicationType', 'createdTime', 'actions'];
  dataSource = signal<ClientItemDto[]>([]);
  total = signal(0);
  selectedIds = signal<Set<string>>(new Set());

  pageSize = 10;
  pageIndex = 0;
  isLoading = signal(false);
  searchText = '';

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

    this.api.clients.getClients(
      null,
      null,
      null,
      null,
      this.pageIndex + 1,
      this.pageSize,
      null,
      this.searchText.trim() || undefined
    ).subscribe({
      next: (res: PageList<ClientItemDto>) => {
        this.dataSource.set(res.data);
        this.total.set(res.count);
        this.isLoading.set(false);
      },
      error: (error) => {
        console.error('Failed to load clients:', error);
        this.snackBar.open(
          this.translate.instant(this.i18n.iam.error.loadClientsFailed),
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

  toggleSelectAll(): void {
    const data = this.dataSource();
    if (this.allSelected()) {
      this.selectedIds.set(new Set());
    } else {
      this.selectedIds.set(new Set(data.map(item => item.id)));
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

  copyConfiguration(id: string, manualCopy: TemplateRef<unknown>): void {
    if (this.copyingId() !== null) return;

    this.copyingId.set(id);
    const discoveryUrl = new URL('/.well-known/openid-configuration', window.location.origin).href;
    forkJoin({
      client: this.api.clients.getDetail(id),
      policy: this.api.authorizationPolicies.getPolicy(id).pipe(catchError(() => of(null))),
      discovery: this.http.get<OidcConfigurationDto>(discoveryUrl).pipe(catchError(() => of(null))),
    }).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.copyingId.set(null))
    ).subscribe({
      next: ({ client, policy, discovery }) => {
        const text = formatClientConfiguration(client, policy?.effective, discovery, discoveryUrl);
        if (!this.clipboard.copy(text)) {
          this.dialog.open(manualCopy, { data: text, width: '640px', maxWidth: '95vw' });
          return;
        }
        const keys = this.i18n.iam.client;
        const message = policy?.effective && discovery?.issuer ? keys.configurationCopied : keys.configurationPartial;
        this.snackBar.open(
          this.translate.instant(message, { clientId: client.clientId }),
          this.translate.instant(this.i18n.iam.common.close),
          { duration: 4000 }
        );
      },
      error: () => this.snackBar.open(
        this.translate.instant(this.i18n.iam.error.loadClientFailed),
        this.translate.instant(this.i18n.iam.common.close),
        { duration: 4000 }
      )
    });
  }

  viewDetail(id: string): void {
    this.router.navigate(['/client/detail', id]);
  }

  openAddDialog(): void {
    const dialogRef = this.dialog.open(ClientAddComponent, {
      width: '600px'
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result) {
        this.loadData();
      }
    });
  }

  openAuthorizationPolicyDialog(): void {
    this.dialog.open(AuthorizationPolicyComponent, {
      width: '720px',
      maxWidth: '95vw'
    });
  }

  openClientAuthorizationPolicyDialog(clientId: string): void {
    this.dialog.open(AuthorizationPolicyComponent, {
      width: '720px',
      maxWidth: '95vw',
      data: { clientId }
    });
  }

  deleteClient(id: string): void {
    const dialogRef = this.dialog.open(ConfirmDialogComponent, {
      width: '400px',
      data: {
        title: this.translate.instant(this.i18n.iam.client.deleteConfirmTitle),
        message: this.translate.instant(this.i18n.iam.client.deleteConfirmMessage)
      }
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result) {
        this.api.clients.deleteClient(id).subscribe({
          next: () => {
            this.snackBar.open(
              this.translate.instant(this.i18n.iam.client.deleteSuccess),
              this.translate.instant(this.i18n.iam.common.close),
              { duration: 3000 }
            );
            this.loadData();
          },
          error: (error) => {
            console.error('Failed to delete client:', error);
            this.snackBar.open(
              this.translate.instant(this.i18n.iam.error.deleteClientFailed),
              this.translate.instant(this.i18n.iam.common.close),
              { duration: 3000 }
            );
          }
        });
      }
    });
  }

  deleteSelected(): void {
    const selectedCount = this.selectedIds().size;
    if (selectedCount === 0) {
      return;
    }

    const dialogRef = this.dialog.open(ConfirmDialogComponent, {
      width: '400px',
      data: {
        title: this.translate.instant(this.i18n.iam.client.deleteConfirmTitle),
        message: this.translate.instant(this.i18n.iam.client.deleteMultipleConfirmMessage, { count: selectedCount })
      }
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result) {
        const ids = Array.from(this.selectedIds());
        let deleteCount = 0;
        let errorCount = 0;

        ids.forEach(id => {
          this.api.clients.deleteClient(id).subscribe({
            next: () => {
              deleteCount++;
              if (deleteCount + errorCount === ids.length) {
                this.handleBatchDeleteComplete(deleteCount, errorCount);
              }
            },
            error: (error) => {
              console.error('Failed to delete client:', error);
              errorCount++;
              if (deleteCount + errorCount === ids.length) {
                this.handleBatchDeleteComplete(deleteCount, errorCount);
              }
            }
          });
        });
      }
    });
  }

  private handleBatchDeleteComplete(successCount: number, errorCount: number): void {
    this.selectedIds.set(new Set());
    this.loadData();

    if (errorCount === 0) {
      this.snackBar.open(
        this.translate.instant(this.i18n.iam.client.deleteMultipleSuccess, { count: successCount }),
        this.translate.instant(this.i18n.iam.common.close),
        { duration: 3000 }
      );
    } else {
      this.snackBar.open(
        this.translate.instant(this.i18n.iam.client.deleteMultiplePartial, { success: successCount, error: errorCount }),
        this.translate.instant(this.i18n.iam.common.close),
        { duration: 5000 }
      );
    }
  }
}
