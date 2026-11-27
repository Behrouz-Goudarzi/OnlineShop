import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { AdvertisingPolicyItem } from '../types';

/** PUT /api/admin/advertising/policy — replaces the whole policy document. */
export function updateAdvertisingPolicy(input: AdvertisingPolicyItem): Promise<AdvertisingPolicyItem> {
  return put<AdvertisingPolicyItem>(`${endpoints.advertising}/policy`, input, { auth: true });
}
