import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CheckoutQuote, CheckoutQuoteRequest } from '../../../types';

/** POST /api/checkout/quote — the same pricing engine the order uses, including shipping and tax. */
export function quoteCheckout(request: CheckoutQuoteRequest, signal?: AbortSignal): Promise<CheckoutQuote> {
  return post<CheckoutQuote>(`${endpoints.checkout}/quote`, request, { auth: true, signal });
}
