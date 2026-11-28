import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { CheckoutOptions } from '../../../types';

/**
 * GET /api/checkout/options — the address book plus the delivery options for the chosen address.
 * The zone, the allowed methods and the slots with free places all come from the server, so the
 * storefront never guesses which method a city accepts.
 */
export function getCheckoutOptions(
  params: { addressId?: string | null; subtotal?: number } = {},
  signal?: AbortSignal
): Promise<CheckoutOptions> {
  return get<CheckoutOptions>(`${endpoints.checkout}/options`, {
    auth: true,
    signal,
    query: { addressId: params.addressId ?? undefined, subtotal: params.subtotal }
  });
}
