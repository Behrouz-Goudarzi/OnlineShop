import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';

const headers = readFileSync('public/_headers', 'utf8');
const iisConfig = readFileSync('public/web.config', 'utf8');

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
});
