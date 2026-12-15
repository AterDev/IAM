import { BaseService } from '../base.service';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { SiteConfigurationDto } from '../models/iammod/site-configuration-dto.model';
/**
 *
 */
@Injectable({ providedIn: 'root' })
export class SiteService extends BaseService {
  /**
   * getConfiguration
   */
  getConfiguration(): Observable<SiteConfigurationDto> {
    const _url = `/api/Site/configuration`;
    return this.request<SiteConfigurationDto>('get', _url);
  }
}