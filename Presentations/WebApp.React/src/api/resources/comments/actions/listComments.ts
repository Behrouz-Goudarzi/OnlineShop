import { get } from '../../../client';
import type { ProductComment } from '../../../types';

/** GET /api/products/{productId}/comments — approved comments for a product. */
export function listComments(productId: string, signal?: AbortSignal): Promise<ProductComment[]> {
  return get<ProductComment[]>(`api/products/${encodeURIComponent(productId)}/comments`, { signal });
}
