import { readFileSync } from 'node:fs';
import { cleanup, render } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import type { PublicSiteSettings } from '../../api/types';
import { TrustBadgeSlot } from './TrustBadgeSlot';

function settings(url: string, enabled = true) {
  return { trustBadgeEnabled: enabled, trustBadgeScriptUrl: url } as PublicSiteSettings;
}

describe('TrustBadgeSlot', () => {
  afterEach(() => {
    cleanup();
    document.querySelectorAll('script[data-trust-badge="true"]').forEach((script) => script.remove());
  });

  it('does not render or load a non-allow-listed origin', () => {
    const { container } = render(<TrustBadgeSlot settings={settings('https://untrusted.example/script.js')} />);
    expect(container.firstChild).toBeNull();
    expect(document.querySelector('script[data-trust-badge="true"]')).toBeNull();
  });

  it('loads only the configured allow-listed script and removes it on unmount', () => {
    const { container, unmount } = render(<TrustBadgeSlot settings={settings('https://trust-badge-provider.example.invalid/script.js')} />);
    expect(container.querySelector('#trust-badge')).toBeTruthy();
    expect(document.querySelector('script[data-trust-badge="true"]')?.getAttribute('src')).toBe('https://trust-badge-provider.example.invalid/script.js');
    unmount();
    expect(document.querySelector('script[data-trust-badge="true"]')).toBeNull();
  });

  it('does nothing when the setting is disabled', () => {
    const { container } = render(<TrustBadgeSlot settings={settings('https://trust-badge-provider.example.invalid/script.js', false)} />);
    expect(container.firstChild).toBeNull();
    expect(document.querySelector('script[data-trust-badge="true"]')).toBeNull();
  });

  it('keeps the code allow-list aligned with the deployed CSP source', () => {
    const webConfig = readFileSync('public/web.config', 'utf8');
    expect(webConfig).toContain("script-src 'self' 'unsafe-inline' https://trust-badge-provider.example.invalid");
  });
});
