import { of } from 'rxjs';
import { ClientItemDto } from 'src/app/services/api/models/iammod/client-item-dto.model';
import { PermissionListComponent } from './list';

describe('PermissionListComponent', () => {
  it('opens the add dialog with the selected client after switching clients', () => {
    const clients = [
      { id: '1', clientId: 'first', displayName: 'First' },
      { id: '2', clientId: 'second', displayName: 'Second' },
    ] as ClientItemDto[];
    const api = {
      clients: { getClients: () => of({ data: clients }) },
      permissions: { getPermissionTree: () => of([]) },
    };
    const open = jest.fn().mockReturnValue({ afterClosed: () => of(null) });
    const component = new PermissionListComponent(
      api as never, { open } as never, {} as never, {} as never,
    );

    component.loadClients();
    expect(component.selectedClient()).toBe(clients[0]);
    component.selectClient(clients[1]);
    component.addRoot();

    expect(open.mock.calls[0][1].data).toMatchObject({
      currentClientId: '2',
      currentClientLabel: 'Second · second',
    });
  });
});
