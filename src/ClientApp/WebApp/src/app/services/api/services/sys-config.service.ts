import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { BaseService } from '../base.service';
import { WebsiteSettingsDto } from '../models/iammod/website-settings-dto.model';

@Injectable({ providedIn: 'root' })
export class SysConfigService extends BaseService {
  getWebsiteSettings(): Observable<WebsiteSettingsDto> {
    return this.request<WebsiteSettingsDto>('get', '/api/SysConfig/website');
  }

  getPublicWebsiteSettings(): Observable<WebsiteSettingsDto> {
    return this.request<WebsiteSettingsDto>('get', '/api/SysConfig/public/website');
  }

  updateWebsiteSettings(settings: WebsiteSettingsDto): Observable<WebsiteSettingsDto> {
    return this.request<WebsiteSettingsDto>('put', '/api/SysConfig/website', settings);
  }
}
