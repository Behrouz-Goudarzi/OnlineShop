import type { Product } from '../api/types';

/** A public product route. The id fallback keeps old cached product payloads addressable. */
export function productDetailPath(product: Pick<Product, 'id' | 'slug'>): string {
  return `/products/${encodeURIComponent(product.slug?.trim() || product.id)}`;
}
