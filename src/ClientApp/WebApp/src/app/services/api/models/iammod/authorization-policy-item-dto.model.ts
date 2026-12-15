import { AuthorizationPolicyUpdateDto } from '../iammod/authorization-policy-update-dto.model';
import { AuthorizationPolicyDetailDto } from '../iammod/authorization-policy-detail-dto.model';

export interface AuthorizationPolicyItemDto {
  /** values */
  values: AuthorizationPolicyUpdateDto;
  /** defaults */
  defaults: AuthorizationPolicyDetailDto;
  /** effective */
  effective: AuthorizationPolicyDetailDto;
}
