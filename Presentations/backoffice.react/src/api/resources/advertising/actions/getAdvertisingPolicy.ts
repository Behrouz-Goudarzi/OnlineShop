import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { AdvertisingPolicyItem } from '../types';

/** GET /api/admin/advertising/policy — the API returns defaults when no row exists. */
export function getAdvertisingPolicy(signal?: AbortSignal): Promise<AdvertisingPolicyItem> {
  return get<AdvertisingPolicyItem>(`${endpoints.advertising}/policy`, { auth: true, signal });
}
