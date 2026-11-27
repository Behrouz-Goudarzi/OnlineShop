import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { CampaignInput, CampaignItem } from '../types';

/** PUT /api/admin/advertising/campaigns/{id} — full replacement of campaign fields. */
export function updateCampaign(id: string, input: CampaignInput): Promise<CampaignItem> {
  return put<CampaignItem>(`${endpoints.advertising}/campaigns/${id}`, input, { auth: true });
}
