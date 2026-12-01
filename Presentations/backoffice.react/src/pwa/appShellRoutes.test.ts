import { describe, expect, it } from 'vitest';
import { isCachedAppRoute } from './appShellRoutes';

describe('isCachedAppRoute', () => {
  it.each(['/', '/login', '/pos', '/orders/', '/catalog/new', '/catalog/4f2e'])('includes %s in the app shell', (path) => {
    expect(isCachedAppRoute(path)).toBe(true);
  });

  it.each(['/not-cached', '/catalog/a/b', '/api/orders'])('excludes %s from the app shell', (path) => {
    expect(isCachedAppRoute(path)).toBe(false);
  });
});
