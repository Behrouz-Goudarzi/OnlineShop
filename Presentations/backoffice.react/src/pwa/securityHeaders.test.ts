import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';

const headers = readFileSync('public/_headers', 'utf8');
const iisConfig = readFileSync('public/web.config', 'utf8');
const serviceWorker = readFileSync('src/sw.ts', 'utf8');

describe('admin hosting security headers', () => {
  it('restricts API connections to the configured production domain family', () => {
    expect(headers).toContain("connect-src 'self' https://*.hobootein.ir");
    expect(headers).not.toContain('api.example.com');
  });

  it('limits POS device permissions to the admin origin', () => {
    for (const policy of [headers, iisConfig]) {
      expect(policy).toContain('camera=(self)');
      expect(policy).toContain('usb=(self)');
      expect(policy).toContain('serial=(self)');
      expect(policy).toContain('microphone=()');
    }
  });

  it('prevents browser and shared-cache storage for sensitive admin routes', () => {
    for (const path of ['/accounting', '/orders', '/payments', '/inventory']) {
      const route = path.replaceAll('/', '\\/');
      expect(headers).toMatch(new RegExp(`${route}\\r?\\n\\s+Cache-Control: no-store\\r?\\n${route}/\\*\\r?\\n\\s+Cache-Control: no-store`));
    }
  });

  it('keeps sensitive navigations network-only and API navigations outside the app shell', () => {
    expect(serviceWorker).toContain('isNetworkOnlyAppRoute(pathname)');
    expect(serviceWorker).toContain("fetch(context.request, { cache: 'no-store' })");
    expect(serviceWorker).toContain('denylist: [/^\\/api\\//]');
  });
});
