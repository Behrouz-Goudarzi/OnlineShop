import { post } from '../../../client';
import { endpoints } from '../../../config';

/** POST /api/advertising/campaigns/{id}/impression — counts one impression. */
export function trackImpression(campaignId: string): Promise<void> {
  return post<void>(`${endpoints.advertising}/campaigns/${encodeURIComponent(campaignId)}/impression`);
}
