import { describe, expect, it } from 'vitest';
import { getMobilePrimaryTabs } from './mobileNavigation';

describe('admin mobile navigation', () => {
  it('shows the four primary destinations for back-office roles alongside the More action', () => {
    const tabs = getMobilePrimaryTabs(new Set(['/', '/orders', '/pos', '/inventory']));
    expect(tabs.map((tab) => tab.to)).toEqual(['/', '/orders', '/pos', '/inventory']);
  });

  it('only shows destinations already available to the current role', () => {
    expect(getMobilePrimaryTabs(new Set(['/pos'])).map((tab) => tab.to)).toEqual(['/pos']);
    expect(getMobilePrimaryTabs(new Set(['/inventory'])).map((tab) => tab.to)).toEqual(['/inventory']);
  });
});
