import { OrganizationItemDto } from './organization-item-dto.model';
import { RoleItemDto } from './role-item-dto.model';
/**
 * User detail DTO
 */
export interface UserDetailDto {
  /** id */
  id: string;
  /** userName */
  userName: string;
  /** displayName */
  displayName?: string | null;
  /** description */
  description?: string | null;
  /** position */
  position?: string | null;
  /** email */
  email?: string | null;
  /** emailConfirmed */
  emailConfirmed: boolean;
  /** phoneNumber */
  phoneNumber?: string | null;
  /** phoneNumberConfirmed */
  phoneNumberConfirmed: boolean;
  /** isTwoFactorEnabled */
  isTwoFactorEnabled: boolean;
  /** lockoutEnd */
  lockoutEnd?: Date | null;
  /** lockoutEnabled */
  lockoutEnabled: boolean;
  /** accessFailedCount */
  accessFailedCount: any;
  /** createdTime */
  createdTime: Date;
  /** updatedTime */
  updatedTime: Date;
  /** Assigned roles */
  roles?: RoleItemDto[];
  /** Assigned organizations */
  organizations?: OrganizationItemDto[];
}
