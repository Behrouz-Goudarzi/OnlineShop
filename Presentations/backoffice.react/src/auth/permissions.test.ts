import { describe, expect, it } from 'vitest';
import { canAccessOperationalPanel, canUseBackOffice, canUseCashier, canUseWarehouse, hasAnyRole, hasRole, landingPathFor } from './permissions';
import type { CurrentUser } from '../api/types';

function user(...roles: string[]): CurrentUser {
  return { id: '1', email: 'a@example.com', name: 'A', displayName: 'A', roles };
}

describe('role rules', () => {
  it('mirrors the BackOffice policy', () => {
    expect(canUseBackOffice(user('Admin'))).toBe(true);
    expect(canUseBackOffice(user('BackOffice'))).toBe(true);
    expect(canUseBackOffice(user('Warehouse'))).toBe(false);
  });

  it('mirrors the Warehouse policy', () => {
    expect(canUseWarehouse(user('Warehouse'))).toBe(true);
    expect(canUseWarehouse(user('BackOffice'))).toBe(true);
    expect(canUseWarehouse(user('Customer'))).toBe(false);
  });

  it('compares roles case-insensitively', () => {
    expect(hasRole(user('backoffice'), 'BackOffice')).toBe(true);
    expect(hasAnyRole(user('Customer'), ['Admin', 'BackOffice'])).toBe(false);
  });

  it('sends warehouse-only users to inventory', () => {
    expect(landingPathFor(user('Warehouse'))).toBe('/inventory');
    expect(landingPathFor(user('BackOffice'))).toBe('/');
  });

  it('gives cashiers the POS landing page without BackOffice access', () => {
    expect(canUseCashier(user('Cashier'))).toBe(true);
    expect(canUseBackOffice(user('Cashier'))).toBe(false);
    expect(canAccessOperationalPanel(user('Cashier'))).toBe(true);
    expect(canAccessOperationalPanel(user('Customer'))).toBe(false);
    expect(landingPathFor(user('Cashier'))).toBe('/pos');
    expect(canUseCashier(user('Supervisor'))).toBe(true);
    expect(landingPathFor(user('Supervisor'))).toBe('/pos');
  });
});
