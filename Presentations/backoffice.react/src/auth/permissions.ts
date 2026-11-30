import type { CurrentUser } from '../api/types';

export const Roles = {
  admin: 'Admin',
  backOffice: 'BackOffice',
  warehouse: 'Warehouse',
  cashier: 'Cashier',
  supervisor: 'Supervisor'
} as const;

export type Role = (typeof Roles)[keyof typeof Roles];

/** Roles come from the access token claims returned by /api/auth/me. */
export function hasRole(user: CurrentUser | null, role: Role | string): boolean {
  return user?.roles?.some((value) => value.toLowerCase() === role.toLowerCase()) ?? false;
}

export function hasAnyRole(user: CurrentUser | null, roles: readonly (Role | string)[]): boolean {
  return roles.some((role) => hasRole(user, role));
}

/** Mirrors the API's BackOffice policy: Admin or BackOffice. */
export function canUseBackOffice(user: CurrentUser | null): boolean {
  return hasAnyRole(user, [Roles.admin, Roles.backOffice]);
}

/** Mirrors the API's Warehouse policy: Admin, BackOffice or Warehouse. */
export function canUseWarehouse(user: CurrentUser | null): boolean {
  return hasAnyRole(user, [Roles.admin, Roles.backOffice, Roles.warehouse]);
}

export function canUseCashier(user: CurrentUser | null): boolean {
  return hasAnyRole(user, [Roles.admin, Roles.backOffice, Roles.cashier, Roles.supervisor]);
}

export function canAccessOperationalPanel(user: CurrentUser | null): boolean {
  return canUseWarehouse(user) || canUseCashier(user);
}

export function landingPathFor(user: CurrentUser | null): string {
  return canUseBackOffice(user) ? '/' : canUseCashier(user) ? '/pos' : '/inventory';
}
