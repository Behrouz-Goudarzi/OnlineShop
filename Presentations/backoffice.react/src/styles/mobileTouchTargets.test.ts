import { describe, expect, it } from 'vitest';
import styles from './global.css?raw';
import { readFileSync } from 'node:fs';

const designTokens = readFileSync('../design-system/tokens.css', 'utf8');

describe('admin touch target styles', () => {
  it('keeps compact interactive design-system controls at least 44px on touch devices', () => {
    expect(designTokens).toMatch(/--ds-tap:\s*(?:44|48|[5-9]\d)px;/);
    expect(styles).toMatch(/@media\s*\(pointer:\s*coarse\)[\s\S]*?\.ds-btn--sm,[\s\S]*?\.ds-toast__close\s*\{\s*min-block-size:\s*var\(--ds-tap\);/);
    expect(styles).toMatch(/\.ds-toast__close\s*\{\s*min-inline-size:\s*var\(--ds-tap\);/);
  });
});
