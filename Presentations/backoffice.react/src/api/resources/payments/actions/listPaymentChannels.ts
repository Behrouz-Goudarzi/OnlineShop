import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { PaymentChannelItem } from '../types';

/** GET /api/payments/channels — active channels only, BackOffice policy. */
export function listPaymentChannels(signal?: AbortSignal): Promise<PaymentChannelItem[]> {
  return get<PaymentChannelItem[]>(`${endpoints.payments}/channels`, { auth: true, signal });
}
