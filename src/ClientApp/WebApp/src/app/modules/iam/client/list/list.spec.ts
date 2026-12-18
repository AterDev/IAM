import { TestBed } from '@angular/core/testing';
import { TemplateRef } from '@angular/core';
import { Clipboard } from '@angular/cdk/clipboard';
import { HttpClient } from '@angular/common/http';
import { of, Subject, throwError } from 'rxjs';
import { ClientListComponent } from './list';

describe('ClientListComponent copyConfiguration', () => {
  const detail = {
    clientId: 'portal', displayName: 'Portal', type: 0, applicationType: 0,
    requirePkce: true, consentType: 0, registrationStatus: 1,
    redirectUris: ['https://portal.example/callback'], postLogoutRedirectUris: [],
    scopes: [{ name: 'openid', required: true }], resources: [{ name: 'api', displayName: 'API' }],
    secrets: [{ lastFour: 'sensitive' }], clientSecret: 'sensitive', reviewedBy: 'sensitive'
  };
  const manual = {} as TemplateRef<unknown>;
  function setup() {
    const copy = jest.fn().mockReturnValue(true);
    const getDetail = jest.fn().mockReturnValue(of(detail));
    const getPolicy = jest.fn().mockReturnValue(of({ effective: { accessTokenMinutes: 15 } }));
    const get = jest.fn().mockReturnValue(of({ issuer: 'https://iam.example' }));
    const dialog = { open: jest.fn() };
    const snack = { open: jest.fn() };
    TestBed.configureTestingModule({ providers: [
      { provide: Clipboard, useValue: { copy } },
      { provide: HttpClient, useValue: { get } }
    ] });
    const list = TestBed.runInInjectionContext(() => new ClientListComponent(
      { clients: { getDetail }, authorizationPolicies: { getPolicy } } as any,
      {} as any, dialog as any, snack as any, { instant: (key: string) => key } as any
    ));
    return { list, getDetail, getPolicy, get, copy, dialog, snack };
  }

  it('loads the selected detail once and exports only integration fields', () => {
    const { list, getDetail, getPolicy, copy } = setup();
    const pending = new Subject<typeof detail>();
    getDetail.mockReturnValue(pending);
    list.copyConfiguration('row2', manual);
    list.copyConfiguration('row1', manual);
    expect(getDetail).toHaveBeenCalledTimes(1);
    expect(getDetail).toHaveBeenCalledWith('row2');
    expect(getPolicy).toHaveBeenCalledWith('row2');
    expect(copy).not.toHaveBeenCalled();
    pending.next(detail);
    pending.complete();
    const text = copy.mock.calls[0][0];
    expect(text).not.toContain('sensitive');
    expect(JSON.parse(text)).toMatchObject({
      clientId: 'portal', clientType: 'Confidential', applicationType: 'Web', consentType: 'Explicit',
      requirePkce: true, redirectUris: detail.redirectUris, scopes: detail.scopes, resources: detail.resources,
      effectiveAuthorizationPolicy: { accessTokenMinutes: 15 }, oidc: { issuer: 'https://iam.example' }
    });
    expect(list.copyingId()).toBeNull();
  });

  it('leaves the clipboard unchanged when detail fails', () => {
    const { list, getDetail, copy, snack } = setup();
    getDetail.mockReturnValue(throwError(() => new Error()));
    list.copyConfiguration('row', manual);
    expect(copy).not.toHaveBeenCalled();
    expect(snack.open.mock.calls[0][0]).toBe(list.i18n.iam.error.loadClientFailed);
    expect(list.copyingId()).toBeNull();
  });

  it('reports missing optional sections without inventing configuration', () => {
    const { list, get, getPolicy, copy, snack } = setup();
    get.mockReturnValue(throwError(() => new Error()));
    getPolicy.mockReturnValue(throwError(() => new Error()));
    list.copyConfiguration('row', manual);
    expect(JSON.parse(copy.mock.calls[0][0])).toMatchObject({ oidc: null, effectiveAuthorizationPolicy: null });
    expect(snack.open.mock.calls[0][0]).toBe(list.i18n.iam.client.configurationPartial);
  });

  it('offers the same safe text for manual copy when automatic copying is blocked', () => {
    const { list, copy, dialog, snack } = setup();
    copy.mockReturnValue(false);
    list.copyConfiguration('row', manual);
    expect(dialog.open).toHaveBeenCalledWith(manual, expect.objectContaining({ data: copy.mock.calls[0][0] }));
    expect(snack.open).not.toHaveBeenCalled();
  });
});
