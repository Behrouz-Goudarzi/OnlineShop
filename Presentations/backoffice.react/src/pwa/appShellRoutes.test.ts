import { describe, expect, it } from 'vitest';
import { isCachedAppRoute, isNetworkOnlyAppRoute } from './appShellRoutes';

describe('isCachedAppRoute', () => {
  it.each(['/', '/login', '/pos', '/orders/', '/catalog/new', '/catalog/4f2e'])('includes %s in the app shell', (path) => {
    expect(isCachedAppRoute(path)).toBe(true);
  });

  it.each(['/not-cached', '/catalog/a/b', '/api/orders'])('excludes %s from the app shell', (path) => {
    expect(isCachedAppRoute(path)).toBe(false);
  });
});

describe('isNetworkOnlyAppRoute', () => {
  it.each(['/accounting', '/accounting/ledger', '/orders', '/orders/123', '/payments', '/inventory/stock'])('marks %s as network-only', (path) => {
    expect(isNetworkOnlyAppRoute(path)).toBe(true);
  });

  it.each(['/pos', '/catalog/4f2e', '/orders-history'])('does not mark %s as network-only', (path) => {
    expect(isNetworkOnlyAppRoute(path)).toBe(false);
  });
});
