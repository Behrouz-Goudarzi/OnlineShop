import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CampaignInput, CampaignItem } from '../types';

/** POST /api/admin/advertising/campaigns — a new campaign starts in Draft. */
export function createCampaign(input: CampaignInput): Promise<CampaignItem> {
  return post<CampaignItem>(`${endpoints.advertising}/campaigns`, input, { auth: true });
}
