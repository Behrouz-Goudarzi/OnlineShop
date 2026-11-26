import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { PaymentChannel } from '../../../types';

/** GET /api/payments/channels/active — the channels a customer may pick at checkout. */
export function listPaymentChannels(signal?: AbortSignal): Promise<PaymentChannel[]> {
  return get<PaymentChannel[]>(`${endpoints.payments}/channels/active`, { signal });
}
