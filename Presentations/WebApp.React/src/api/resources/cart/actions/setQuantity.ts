import { put } from '../../../client';
import { endpoints } from '../../../config';
import { getCartId } from '../../../cartId';
import type { CartSnapshot } from '../../../types';

/** PUT /api/cart/items/{lineId} — replaces the quantity of one basket line. */
export function setQuantity(lineId: string, quantity: number, cartId = getCartId()): Promise<CartSnapshot> {
  return put<CartSnapshot>(`${endpoints.cart}/items/${encodeURIComponent(lineId)}`, { quantity }, { cartId });
}
