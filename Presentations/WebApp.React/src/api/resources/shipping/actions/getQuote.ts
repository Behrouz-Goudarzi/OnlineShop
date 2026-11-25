import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { ShippingQuote, ShippingQuoteRequest } from '../../../types';

/** POST /api/shipping/quote — server-side fee for the chosen zone, method and slot. */
export function getQuote(request: ShippingQuoteRequest, signal?: AbortSignal): Promise<ShippingQuote> {
  return post<ShippingQuote>(`${endpoints.shipping}/quote`, request, { signal });
}
