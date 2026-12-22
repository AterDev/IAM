import { FormBuilder } from '@angular/forms';
import { of } from 'rxjs';
import { UserListComponent } from './list/list';
import { UserEditComponent } from './edit/edit';
import { UserRoleAssignComponent } from './role-assign/role-assign';

describe('User management roles', () => {
  const snack = { open: jest.fn() } as never;
  const translate = { instant: (key: string) => key } as never;
  const dialogRef = { close: jest.fn() } as never;

  it('combines filters and drops the previous page selection', () => {
    const getUsers = jest.fn().mockReturnValue(of({ data: [], count: 0 }));
    const list = new UserListComponent({ users: { getUsers } } as never, {} as never, {} as never, snack, translate);
    list.toggleSelect('old-user');
    list.pageIndex = 2;
    list.searchText = 'smith';
    list.roleId = 'editor';
    list.organizationId = 'team';
    list.onSearch();

    expect(list.selectedIds().size).toBe(0);
    expect(list.pageIndex).toBe(0);
    expect(getUsers.mock.calls[0].slice(-3)).toEqual(['smith', ['editor'], 'team']);
  });

  it('appends multiple roles in one request for the whole selection', () => {
    const assignRolesToUsers = jest.fn(() => of(null));
    const userIds = ['a', 'b'];
    const dialog = new UserRoleAssignComponent({ users: { assignRolesToUsers } } as never,
      dialogRef, snack, translate, { userIds });
    dialog.selectedRoleIds.setValue(['reader', 'editor']);
    dialog.submit();

    expect(assignRolesToUsers).toHaveBeenCalledTimes(1);
    expect(assignRolesToUsers).toHaveBeenCalledWith({ userIds, roleIds: ['reader', 'editor'] });
  });

  it.each([false, true])('preselects roles and only submits deliberate changes (clear=%s)', clear => {
    const roles = [{ id: 'one' }, { id: 'two' }];
    const updateUser = jest.fn().mockReturnValue(of({}));
    const api = { users: { getDetail: () => of({ roles }), updateUser }, roles: { getAllRoles: () => of(roles) } };
    const dialog = new UserEditComponent(new FormBuilder(), api as never, dialogRef, snack, translate, { userId: 'a' });
    dialog.ngOnInit();
    expect(dialog.roleIds.value).toEqual(['one', 'two']);
    if (clear) {
      dialog.roleIds.setValue([]);
      dialog.roleIds.markAsDirty();
    }
    dialog.onSubmit();
    expect(updateUser.mock.calls[0][1].roleIds).toEqual(clear ? [] : undefined);
  });
});
