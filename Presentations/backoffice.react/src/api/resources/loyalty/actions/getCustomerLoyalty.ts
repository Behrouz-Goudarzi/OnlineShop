import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { LoyaltyView } from '../types';

export function getCustomerLoyalty(userId: string, signal?: AbortSignal): Promise<LoyaltyView> {
  return get<LoyaltyView>(`${endpoints.loyalty}/${userId}`, { auth: true, signal });
}
