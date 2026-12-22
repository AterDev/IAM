import { UserAffiliationDto } from './user-affiliation-dto.model';

/**
 * Claims released to an authenticated UserInfo client.
 */
export interface UserInfoDto {
  /** sub */
  sub: string;
  roles?: UserAffiliationDto[];
  organizations?: UserAffiliationDto[];
  /** name */
  name?: string | null;
  /** preferred_username */
  preferred_username?: string | null;
  /** userName */
  userName?: string | null;
  /** adUserName */
  adUserName?: string | null;
  /** displayName */
  displayName?: string | null;
  /** position */
  position?: string | null;
  /** description */
  description?: string | null;
  /** email */
  email?: string | null;
}
