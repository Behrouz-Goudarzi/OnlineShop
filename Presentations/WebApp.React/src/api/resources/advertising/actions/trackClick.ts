import { post } from '../../../client';
import { endpoints } from '../../../config';

/** POST /api/advertising/campaigns/{id}/click — counts one click. */
export function trackClick(campaignId: string): Promise<void> {
  return post<void>(`${endpoints.advertising}/campaigns/${encodeURIComponent(campaignId)}/click`);
}
