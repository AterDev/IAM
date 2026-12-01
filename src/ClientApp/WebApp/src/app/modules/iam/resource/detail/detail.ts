import { Component, OnInit, signal } from '@angular/core';
import { CommonModules, BaseMatModules } from 'src/app/modules/share/shared-modules';
import { ActivatedRoute, Router } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { ApiClient } from 'src/app/services/api/api-client';
import { ResourceDetailDto } from 'src/app/services/api/models/iammod/resource-detail-dto.model';
import { ConfirmDialogComponent } from 'src/app/modules/share/components/confirm-dialog/confirm-dialog.component';
import { TranslateService } from '@ngx-translate/core';
import { AppLoadingComponent } from 'src/app/modules/share/components/loading/loading';
import { I18N_KEYS } from 'src/app/modules/share/i18n-keys';

@Component({
  selector: 'app-detail',
  imports: [
    ...CommonModules,
    ...BaseMatModules,
    MatCardModule,
  MatProgressSpinnerModule,
  AppLoadingComponent
  ],
  templateUrl: './detail.html',
  styleUrls: ['./detail.scss']
})
export class ResourceDetailComponent implements OnInit {
  readonly i18n = I18N_KEYS;
  resource = signal<ResourceDetailDto | null>(null);
  isLoading = signal(true);
  resourceId?: string;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private api: ApiClient,
    private dialog: MatDialog,
    private snackBar: MatSnackBar,
    private translate: TranslateService
  ) {}

  ngOnInit(): void {
    this.resourceId = this.route.snapshot.paramMap.get('id') || '';
    if (this.resourceId) {
      this.loadResource();
    }
  }

  loadResource(): void {
    this.isLoading.set(true);
    this.api.resources.getDetail(this.resourceId!).subscribe({
      next: (resource) => {
        this.resource.set(resource);
        this.isLoading.set(false);
      },
      error: () => {
        this.isLoading.set(false);
        this.snackBar.open(
          this.translate.instant(this.i18n.iam.error.loadResourceFailed),
          this.translate.instant(this.i18n.iam.common.close),
          { duration: 3000 }
        );
        this.router.navigate(['/resource/list']);
      }
    });
  }

  deleteResource(): void {
    const resource = this.resource();
    if (!resource) {
      return;
    }

    const dialogRef = this.dialog.open(ConfirmDialogComponent, {
      width: '400px',
      data: {
        title: this.translate.instant(this.i18n.iam.resource.deleteConfirmTitle),
        message: this.translate.instant(this.i18n.iam.resource.deleteConfirmDetailMessage, { name: resource.displayName })
      }
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result) {
        this.api.resources.deleteResource(this.resourceId!).subscribe({
          next: () => {
            this.snackBar.open(
              this.translate.instant(this.i18n.iam.resource.deleteSuccess),
              this.translate.instant(this.i18n.iam.common.close),
              { duration: 3000 }
            );
            this.router.navigate(['/resource/list']);
          },
          error: () => {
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

  goBack(): void {
    this.router.navigate(['/resource/list']);
  }
}
