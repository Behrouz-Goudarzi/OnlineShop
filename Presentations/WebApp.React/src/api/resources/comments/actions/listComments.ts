import { get } from '../../../client';
import type { ProductComment } from '../../../types';

/** GET /api/products/{productId}/comments — approved comments for a product. */
export function listComments(productId: string, signal?: AbortSignal, skip = 0, take = 20): Promise<ProductComment[]> {
  const query = new URLSearchParams({ skip: String(Math.max(0, skip)), take: String(Math.max(1, Math.min(50, take))) });
  return get<ProductComment[]>(`api/products/${encodeURIComponent(productId)}/comments?${query}`, { signal });
}
