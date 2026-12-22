import { OrganizationItemDto } from './organization-item-dto.model';
import { RoleItemDto } from './role-item-dto.model';
/**
 * User item DTO for list display
 */
export interface UserItemDto {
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
  /** phoneNumber */
  phoneNumber?: string | null;
  /** lockoutEnabled */
  lockoutEnabled: boolean;
  /** Account is currently locked when this timestamp is in the future. */
  lockoutEnd?: Date | null;
  /** createdTime */
  createdTime: Date;
  /** Assigned roles */
  roles?: RoleItemDto[];
  /** Assigned organizations */
  organizations?: OrganizationItemDto[];
}
