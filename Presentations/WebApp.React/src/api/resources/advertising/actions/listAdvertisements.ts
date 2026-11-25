import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { Advertisement } from '../../../types';

export interface AdvertisementQuery {
  placement: number;
  productId?: string;
  contentPageId?: string;
}

/** GET /api/advertising/placements/{placement} — banners for one slot. */
export function listAdvertisements(query: AdvertisementQuery, signal?: AbortSignal): Promise<Advertisement[]> {
  return get<Advertisement[]>(`${endpoints.advertising}/placements/${query.placement}`, {
    signal,
    query: { productId: query.productId, contentPageId: query.contentPageId }
  });
}
