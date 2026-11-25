import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { Promotion } from '../../../types';

/** GET /api/promotions — active campaigns for the home page. */
export function listPromotions(signal?: AbortSignal): Promise<Promotion[]> {
  return get<Promotion[]>(endpoints.promotions, { signal });
}
