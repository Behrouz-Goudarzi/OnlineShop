import { describe, expect, it } from 'vitest';
import { productDetailPath } from './productUrl';

describe('productDetailPath', () => {
  it('uses the public slug and encodes it as one route segment', () => {
    expect(productDetailPath({ id: 'internal-id', slug: 'چای سبز' })).toBe('/products/%DA%86%D8%A7%DB%8C%20%D8%B3%D8%A8%D8%B2');
  });

  it('keeps a product with an older payload addressable by its id', () => {
    expect(productDetailPath({ id: 'legacy-id' })).toBe('/products/legacy-id');
  });
});
