import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { StartedPayment } from '../../../types';

/** POST /api/payments/checkout — opens a gateway transaction and returns where to send the buyer. */
export function startPayment(orderId: string, channelId: string): Promise<StartedPayment> {
  return post<StartedPayment>(`${endpoints.payments}/checkout`, { orderId, channelId }, { auth: true });
}
