import { TestBed } from '@angular/core/testing';
import { HttpClient } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { NavigationComponent, Menu } from './navigation';
import { PermissionType } from 'src/app/services/api/models/entity/permission-type.model';

describe('NavigationComponent', () => {
  const menuConfig: Menu[] = [
    {
      name: 'identity',
      path: null,
      accessCode: 'identity',
      icon: 'group',
      sort: 1,
      menuType: 0,
      children: [
        {
          name: 'users',
          path: '/user/list',
          accessCode: 'user',
          icon: 'person',
          sort: 1,
          menuType: 0,
        },
      ],
    },
    {
      name: 'oauth',
      path: null,
      accessCode: 'oauth',
      icon: 'key',
      sort: 2,
      menuType: 0,
      children: [
        {
          name: 'clients',
          path: '/client/list',
          accessCode: 'client',
          icon: 'apps',
          sort: 1,
          menuType: 0,
        },
      ],
    },
  ];

  let http: { get: jest.Mock };
  let api: { permissions: { getUserPermissions: jest.Mock } };
  let auth: { getOidcClientId: jest.Mock };

  beforeEach(() => {
    http = { get: jest.fn() };
    api = { permissions: { getUserPermissions: jest.fn() } };
    auth = { getOidcClientId: jest.fn(() => 'AdminWebClient') };
    TestBed.configureTestingModule({
      providers: [
        { provide: HttpClient, useFactory: () => http },
      ],
    });
  });

  function createComponent(): NavigationComponent {
    return TestBed.runInInjectionContext(
      () => new NavigationComponent(auth as never, api as never),
    );
  }

  it('keeps menu branches whose menu permission belongs to AdminWebClient', () => {
    http.get.mockReturnValue(of(menuConfig));
    api.permissions.getUserPermissions.mockReturnValue(
      of([
        { code: 'user', type: PermissionType.Menu, ownedClientCode: 'AdminWebClient' },
        { code: 'client', type: PermissionType.Menu, ownedClientCode: 'OtherClient' },
      ]),
    );

    const component = createComponent();
    component.updateMenus();

    expect(component.menus().map((item) => item.accessCode)).toEqual(['identity']);
    expect(component.menus()[0].children?.map((item) => item.accessCode)).toEqual(['user']);
    expect(component.menuState()).toBe('ready');
  });

  it('filters permissions from another client and non-menu permissions', () => {
    http.get.mockReturnValue(of(menuConfig));
    api.permissions.getUserPermissions.mockReturnValue(
      of([
        { code: 'user', type: PermissionType.Menu, ownedClientCode: 'OtherClient' },
        { code: 'client', type: PermissionType.Button, ownedClientCode: 'AdminWebClient' },
      ]),
    );

    const component = createComponent();
    component.updateMenus();

    expect(component.menus()).toEqual([]);
    expect(component.menuState()).toBe('ready');
  });

  it('marks a load error and can be retried successfully', () => {
    http.get
      .mockReturnValueOnce(throwError(() => new Error('asset unavailable')))
      .mockReturnValueOnce(of(menuConfig));
    api.permissions.getUserPermissions
      .mockReturnValueOnce(throwError(() => new Error('permissions unavailable')))
      .mockReturnValueOnce(
        of([{ code: 'user', type: PermissionType.Menu, ownedClientCode: 'AdminWebClient' }]),
      );

    const component = createComponent();
    component.updateMenus();
    expect(component.menus()).toEqual([]);
    expect(component.menuState()).toBe('error');

    component.updateMenus();
    expect(component.menus().map((item) => item.accessCode)).toEqual(['identity']);
    expect(component.menuState()).toBe('ready');
    expect(http.get).toHaveBeenCalledTimes(2);
    expect(api.permissions.getUserPermissions).toHaveBeenCalledTimes(2);
  });
});
