import { FormBuilder } from '@angular/forms';
import { of, throwError } from 'rxjs';
import { AuthorizationPolicyComponent } from './policy';

const globalPolicy = {
  values: {
    consentDays: 30,
    accessTokenMinutes: 60,
    refreshTokenDays: 30,
    authorizationCodeMinutes: 10,
    sessionMinutes: 120,
    rememberMeDays: 30,
    requireConsent: true,
    allowPermanentConsent: true
  },
  defaults: {
    consentDays: 30,
    accessTokenMinutes: 60,
    refreshTokenDays: 30,
    authorizationCodeMinutes: 10,
    sessionMinutes: 120,
    rememberMeDays: 30,
    requireConsent: true,
    allowPermanentConsent: true
  },
  effective: {
    consentDays: 30,
    accessTokenMinutes: 60,
    refreshTokenDays: 30,
    authorizationCodeMinutes: 10,
    sessionMinutes: 120,
    rememberMeDays: 30,
    requireConsent: true,
    allowPermanentConsent: true
  }
};

describe('AuthorizationPolicyComponent', () => {
  function createComponent(
    data: { clientId?: string } | null,
    policyApi: Partial<{
      getDefaults: jest.Mock;
      updateDefaults: jest.Mock;
      getPolicy: jest.Mock;
      updatePolicy: jest.Mock;
    }>
  ) {
    const api = { authorizationPolicies: policyApi };
    const snackBar = { open: jest.fn() };
    const dialogRef = { close: jest.fn() };
    const translate = { instant: jest.fn((key: string) => key) };
    const component = new AuthorizationPolicyComponent(
      new FormBuilder(),
      api as never,
      dialogRef as never,
      snackBar as never,
      translate as never,
      data
    );
    return { component, api, snackBar, dialogRef };
  }

  it('loads global values and exposes effective values', () => {
    const { component } = createComponent(null, {
      getDefaults: jest.fn(() => of(globalPolicy))
    });

    component.ngOnInit();

    expect(component.policyForm.getRawValue()).toEqual(globalPolicy.values);
    expect(component.effectivePolicy()).toEqual(globalPolicy.effective);
    expect(component.isLoading()).toBe(false);
    expect(component.loadFailed()).toBe(false);
  });

  it('loads nullable client overrides while retaining effective values', () => {
    const clientPolicy = {
      ...globalPolicy,
      values: { ...globalPolicy.values, consentDays: null, allowPermanentConsent: false },
      effective: { ...globalPolicy.effective, consentDays: 30, allowPermanentConsent: false }
    };
    const { component } = createComponent({ clientId: 'client-1' }, {
      getPolicy: jest.fn(() => of(clientPolicy))
    });

    component.ngOnInit();

    expect(component.policyForm.get('consentDays')?.value).toBeNull();
    expect(component.policyForm.get('allowPermanentConsent')?.value).toBe(false);
    expect(component.effectivePolicy()).toEqual(clientPolicy.effective);
  });

  it('saves global values through updateDefaults', () => {
    const updateDefaults = jest.fn(() => of(globalPolicy));
    const { component, dialogRef } = createComponent(null, {
      getDefaults: jest.fn(() => of(globalPolicy)),
      updateDefaults
    });
    component.ngOnInit();

    component.onSubmit();

    expect(updateDefaults).toHaveBeenCalledWith(globalPolicy.values);
    expect(dialogRef.close).toHaveBeenCalledWith(true);
  });

  it('saves client overrides, including null inheritance values', () => {
    const updatePolicy = jest.fn(() => of(globalPolicy));
    const clientPolicy = { ...globalPolicy, values: { ...globalPolicy.values, consentDays: null } };
    const { component } = createComponent({ clientId: 'client-1' }, {
      getPolicy: jest.fn(() => of(clientPolicy)),
      updatePolicy
    });
    component.ngOnInit();

    component.onSubmit();

    expect(updatePolicy).toHaveBeenCalledWith('client-1', expect.objectContaining({ consentDays: null }));
  });

  it('rejects non-integer values', () => {
    const { component } = createComponent(null, {
      getDefaults: jest.fn(() => of(globalPolicy))
    });
    component.ngOnInit();
    component.policyForm.get('consentDays')?.setValue(1.5);

    expect(component.policyForm.get('consentDays')?.hasError('integer')).toBe(true);
  });

  it('blocks saving after a load error', () => {
    const updateDefaults = jest.fn(() => of(globalPolicy));
    const { component, snackBar } = createComponent(null, {
      getDefaults: jest.fn(() => throwError(() => new Error('network'))),
      updateDefaults
    });
    component.ngOnInit();

    component.onSubmit();

    expect(component.loadFailed()).toBe(true);
    expect(updateDefaults).not.toHaveBeenCalled();
    expect(snackBar.open).toHaveBeenCalled();
  });
});
