import { describe, expect, it } from 'vitest';
import { categoryPath, contentPath } from './publicPaths';

describe('publicPaths', () => {
  it('uses a category slug instead of its internal identifier', () => {
    expect(categoryPath({ slug: 'whole-grains' })).toBe('/categories/whole-grains');
    expect(categoryPath({ slug: 'حبوبات تازه' })).toBe('/categories/%D8%AD%D8%A8%D9%88%D8%A8%D8%A7%D8%AA%20%D8%AA%D8%A7%D8%B2%D9%87');
  });

  it.each([
    [1, '/pages/about-us'],
    [2, '/blog/pantry-guide'],
    [3, '/news/store-update'],
    [4, '/magazine/spring-issue']
  ])('routes content kind %s under its public type', (kind, expected) => {
    const slug = kind === 1 ? 'about-us' : kind === 2 ? 'pantry-guide' : kind === 3 ? 'store-update' : 'spring-issue';
    expect(contentPath(kind, slug)).toBe(expected);
  });
});
