import { HttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { forkJoin } from 'rxjs';
import { BaseMatModules, CommonModules } from 'src/app/modules/share/shared-modules';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatListModule } from '@angular/material/list';
import { AuthService } from '../../services/auth.service';
import { ApiClient } from 'src/app/services/api/api-client';
import { PermissionType } from 'src/app/services/api/models/entity/permission-type.model';
import { I18N_KEYS } from 'src/app/modules/share/i18n-keys';

@Component({
  selector: 'app-navigation',
  imports: [...BaseMatModules, ...CommonModules, MatSidenavModule, MatExpansionModule, MatListModule],
  templateUrl: './navigation.html',
  styleUrl: './navigation.scss'
})
export class NavigationComponent {
  private readonly http = inject(HttpClient);
  opened = true;
  expanded = true;
  readonly i18nKeys = I18N_KEYS;
  menus = signal<Menu[]>([]);
  menuState = signal<'loading' | 'ready' | 'error'>('loading');
  constructor(
    private readonly authService: AuthService,
    private readonly api: ApiClient,
  ) {
  }
  ngOnInit(): void {
    this.updateMenus();
  }

  toggle(): void {
    this.opened = !this.opened;
  }

  updateMenus(): void {
    this.menuState.set('loading');
    forkJoin({
      menuConfig: this.http.get<Menu[]>('assets/menus.json'),
      permissions: this.api.permissions.getUserPermissions(),
    })
      .subscribe({
        next: ({ menuConfig, permissions }) => {
          const allowedCodes = new Set(
            permissions
              .filter((item) => item.type === PermissionType.Menu && item.ownedClientCode === this.authService.getOidcClientId())
              .map((item) => item.code),
          );
          this.menus.set(this.filterMenusByPermissions(menuConfig, allowedCodes));
          this.menuState.set('ready');
        },
        error: () => {
          this.menus.set([]);
          this.menuState.set('error');
        }
      });
  }

  private filterMenusByPermissions(nodes: Menu[], allowedCodes: Set<string>): Menu[] {
    return nodes
      .map((node) => ({
        ...node,
        children: this.filterMenusByPermissions(node.children ?? [], allowedCodes),
      }))
      .filter((node) => allowedCodes.has(node.accessCode) || (node.children?.length ?? 0) > 0)
      .sort((left, right) => left.sort - right.sort);
  }
}
export interface Menu {
  name: string,
  path: string | null,
  accessCode: string,
  icon: string,
  sort: number,
  menuType: 0 | 1,
  children?: Menu[] | null,
}
