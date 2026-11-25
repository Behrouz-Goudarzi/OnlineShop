import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { Product } from '../../../types';

/** GET /api/wishlist — saved product ids, resolved to products for display. */
export async function listWishlist(signal?: AbortSignal): Promise<Product[]> {
  const ids = await get<string[]>(endpoints.wishlist, { auth: true, signal });
  if (ids.length === 0) return [];
  return Promise.all(ids.map((id) => get<Product>(`api/catalog/products/${encodeURIComponent(id)}`, { signal })));
}
