import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CampaignItem } from '../types';

export type CampaignCommand = 'activate' | 'pause' | 'archive';

/** POST /api/admin/advertising/campaigns/{id}/{activate|pause|archive}. */
export function changeCampaignStatus(id: string, command: CampaignCommand): Promise<CampaignItem> {
  return post<CampaignItem>(`${endpoints.advertising}/campaigns/${id}/${command}`, undefined, { auth: true });
}
