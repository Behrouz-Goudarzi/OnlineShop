import { get } from '../../../client';
import { endpoints } from '../../../config';

export interface LoyaltyPointEntry {
  id: string;
  points: number;
  kind: string;
  reference: string;
  createdAt: string;
}

export interface LoyaltySummary {
  points: number;
  tier: string;
  windowSpend: number;
  nextTierThreshold: number;
  nextTier: string | null;
  recent: LoyaltyPointEntry[];
}

/** GET /api/loyalty — current customer's real points, tier and latest ledger entries. */
export function getMyLoyalty(signal?: AbortSignal): Promise<LoyaltySummary> {
  return get<LoyaltySummary>(endpoints.loyalty, { auth: true, signal });
}
