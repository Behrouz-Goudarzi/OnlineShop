import { post } from '../../../client';
import { endpoints } from '../../../config';

export interface LoyaltyAdjustmentResult { points: number; tier: string }

export function adjustCustomerLoyalty(userId: string, points: number, reason: string): Promise<LoyaltyAdjustmentResult> {
  return post<LoyaltyAdjustmentResult>(`${endpoints.loyalty}/${userId}/adjust`, { points, reason }, { auth: true });
}
