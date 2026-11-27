import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { CampaignItem } from '../types';

/** GET /api/admin/advertising/campaigns — newest updated first. */
export function listCampaigns(signal?: AbortSignal): Promise<CampaignItem[]> {
  return get<CampaignItem[]>(`${endpoints.advertising}/campaigns`, { auth: true, signal });
}
