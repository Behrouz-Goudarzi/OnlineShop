import { describe, expect, it } from 'vitest';
import styles from './global.css?raw';

describe('admin touch target styles', () => {
  it('keeps compact interactive design-system controls at least 44px on touch devices', () => {
    expect(styles).toMatch(/@media\s*\(pointer:\s*coarse\)[\s\S]*?\.ds-btn--sm,[\s\S]*?\.ds-toast__close\s*\{\s*min-block-size:\s*44px;/);
    expect(styles).toMatch(/\.ds-toast__close\s*\{\s*min-inline-size:\s*44px;/);
  });
});
