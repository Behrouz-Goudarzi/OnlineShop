import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { StorySummary } from '../../../types';

/** GET /api/stories/by-product/{id} — stories that feature this product. */
export function listStoriesByProduct(productId: string, signal?: AbortSignal): Promise<StorySummary[]> {
  return get<StorySummary[]>(`${endpoints.stories}/by-product/${encodeURIComponent(productId)}`, { signal });
}
