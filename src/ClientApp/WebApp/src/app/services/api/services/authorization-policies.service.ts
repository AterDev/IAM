import { BaseService } from '../base.service';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { AuthorizationPolicyItemDto } from '../models/iammod/authorization-policy-item-dto.model';
import { AuthorizationPolicyUpdateDto } from '../models/iammod/authorization-policy-update-dto.model';
/**
 *
 */
@Injectable({ providedIn: 'root' })
export class AuthorizationPoliciesService extends BaseService {
  /**
   * getDefaults
   */
  getDefaults(): Observable<AuthorizationPolicyItemDto> {
    const _url = `/api/AuthorizationPolicies/defaults`;
    return this.request<AuthorizationPolicyItemDto>('get', _url);
  }
  /**
   * updateDefaults
   * @param data AuthorizationPolicyUpdateDto
   */
  updateDefaults(data: AuthorizationPolicyUpdateDto): Observable<AuthorizationPolicyItemDto> {
    const _url = `/api/AuthorizationPolicies/defaults`;
    return this.request<AuthorizationPolicyItemDto>('put', _url, data);
  }
  /**
   * getPolicy
   * @param clientId string
   */
  getPolicy(clientId: string): Observable<AuthorizationPolicyItemDto> {
    const _url = `/api/AuthorizationPolicies/${clientId}`;
    return this.request<AuthorizationPolicyItemDto>('get', _url);
  }
  /**
   * updatePolicy
   * @param clientId string
   * @param data AuthorizationPolicyUpdateDto
   */
  updatePolicy(clientId: string, data: AuthorizationPolicyUpdateDto): Observable<AuthorizationPolicyItemDto> {
    const _url = `/api/AuthorizationPolicies/${clientId}`;
    return this.request<AuthorizationPolicyItemDto>('put', _url, data);
  }
}