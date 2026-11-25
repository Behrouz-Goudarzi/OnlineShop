import type { CurrentUser } from '../api/types';

export const Roles = {
  customer: 'Customer',
  backOffice: 'BackOffice'
} as const;

export type Role = (typeof Roles)[keyof typeof Roles];

/** True when the signed-in user holds the role. Roles come from the access token claims. */
export function hasRole(user: CurrentUser | null, role: Role | string): boolean {
  return user?.roles?.some((value) => value.toLowerCase() === role.toLowerCase()) ?? false;
}
