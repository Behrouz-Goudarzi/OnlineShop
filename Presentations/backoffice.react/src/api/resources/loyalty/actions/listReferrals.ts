import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ReferralItem } from '../types';

export function listReferrals(query: { skip?: number; take?: number } = {}, signal?: AbortSignal): Promise<ReferralItem[]> {
  return get<ReferralItem[]>(endpoints.referrals, { auth: true, query, signal });
}
