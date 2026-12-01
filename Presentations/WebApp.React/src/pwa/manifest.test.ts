import { readFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { describe, expect, it } from 'vitest';

describe('storefront web app manifest', () => {
  it('keeps the app rotatable and includes valid monochrome and narrow screenshot assets', async () => {
    const manifest = JSON.parse(await readFile(resolve(process.cwd(), 'public/manifest.webmanifest'), 'utf8'));
    const icon = manifest.icons.find((item: { purpose: string }) => item.purpose === 'monochrome');
    const screenshot = manifest.screenshots.find((item: { form_factor: string }) => item.form_factor === 'narrow');

    expect(manifest.orientation).toBeUndefined();
    expect(manifest.prefer_related_applications).toBe(false);
    expect(icon).toMatchObject({ src: '/icons/icon-monochrome.svg', type: 'image/svg+xml' });
    expect(screenshot).toMatchObject({ src: '/screenshots/home-mobile.jpg', sizes: '668x656', type: 'image/jpeg' });
    await expect(readFile(resolve(process.cwd(), `public${icon.src}`), 'utf8')).resolves.toContain('<svg');
    await expect(readFile(resolve(process.cwd(), `public${screenshot.src}`))).resolves.toBeInstanceOf(Buffer);
  });
});
