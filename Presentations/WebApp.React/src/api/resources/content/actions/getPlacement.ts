import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ContentPlacement } from '../../../types';

/** GET /api/content/placements/{placement} — content rows for one placement. */
export function getPlacement(placement: string, productId?: string, signal?: AbortSignal): Promise<ContentPlacement> {
  return get<ContentPlacement>(`${endpoints.content}/placements/${encodeURIComponent(placement)}`, {
    signal,
    query: { productId }
  });
}
