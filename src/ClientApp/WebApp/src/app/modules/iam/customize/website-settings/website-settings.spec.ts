import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';
import { ApiClient } from 'src/app/services/api/api-client';
import { WebsiteSettingsComponent } from './website-settings';

describe('WebsiteSettingsComponent', () => {
  function create(api: { sysConfig: { getWebsiteSettings: jest.Mock; updateWebsiteSettings: jest.Mock } }) {
    TestBed.configureTestingModule({
      providers: [
        { provide: ApiClient, useValue: api },
        { provide: MatSnackBar, useValue: { open: jest.fn() } },
        { provide: TranslateService, useValue: { instant: jest.fn((key: string) => key) } },
      ],
    });
    return TestBed.runInInjectionContext(() => new WebsiteSettingsComponent());
  }

  it('loads saved values and previews the saved brand', () => {
    const api = {
      sysConfig: {
        getWebsiteSettings: jest.fn(() => of({ enterpriseName: 'Acme', logoUrl: '/assets/acme.svg' })),
        updateWebsiteSettings: jest.fn(),
      },
    };

    const component = create(api);

    expect(component.isLoading()).toBe(false);
    expect(component.loadFailed()).toBe(false);
    expect(component.previewEnterpriseName()).toBe('Acme');
    expect(component.previewLogoUrl()).toBe('/assets/acme.svg');
  });

  it('blocks the form after a load failure and retries explicitly', () => {
    const getWebsiteSettings = jest.fn()
      .mockReturnValueOnce(throwError(() => new Error('network')))
      .mockReturnValueOnce(of({ enterpriseName: 'Retry Co', logoUrl: '' }));
    const api = { sysConfig: { getWebsiteSettings, updateWebsiteSettings: jest.fn() } };
    const component = create(api);

    expect(component.loadFailed()).toBe(true);
    component.save();
    expect(api.sysConfig.updateWebsiteSettings).not.toHaveBeenCalled();

    component.load();
    expect(component.loadFailed()).toBe(false);
    expect(component.previewEnterpriseName()).toBe('Retry Co');
  });

  it('accepts site-relative and HTTPS logos but rejects insecure URLs', () => {
    const api = { sysConfig: { getWebsiteSettings: jest.fn(() => of({ enterpriseName: '', logoUrl: '' })), updateWebsiteSettings: jest.fn() } };
    const component = create(api);

    for (const url of ['http://example.com/logo.svg', '//example.com', '/\\example.com', 'https://user@example.com', 'javascript:alert(1)']) {
      component.logoUrl.setValue(url);
      component.updatePreview();
      expect(component.logoUrl.invalid).toBe(true);
      expect(component.previewLogoUrl()).toBe('');
    }

    component.logoUrl.setValue('https://example.com/logo.svg');
    component.updatePreview();
    expect(component.logoUrl.valid).toBe(true);
    expect(component.previewLogoUrl()).toBe('https://example.com/logo.svg');
  });

  it('saves the current settings', () => {
    const updateWebsiteSettings = jest.fn(() => of({ enterpriseName: 'New Co', logoUrl: '/logo.svg' }));
    const api = { sysConfig: { getWebsiteSettings: jest.fn(() => of({ enterpriseName: '', logoUrl: '' })), updateWebsiteSettings } };
    const component = create(api);

    component.form.setValue({ enterpriseName: 'New Co', logoUrl: '/logo.svg' });
    component.save();

    expect(updateWebsiteSettings).toHaveBeenCalledWith({ enterpriseName: 'New Co', logoUrl: '/logo.svg' });
    expect(component.previewLogoUrl()).toBe('/logo.svg');
  });
});
