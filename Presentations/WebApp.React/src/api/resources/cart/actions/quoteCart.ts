import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CartQuote, CartQuoteRequest } from '../../../types';

/**
 * POST /api/cart/quote — the single server-side price calculation.
 * The client sends product ids and quantities only; prices, discounts, tax and shipping are
 * resolved on the server (D-11), so the summary can never disagree with the order total.
 */
export function quoteCart(request: CartQuoteRequest, signal?: AbortSignal): Promise<CartQuote> {
  return post<CartQuote>(`${endpoints.cart}/quote`, request, { signal });
}
