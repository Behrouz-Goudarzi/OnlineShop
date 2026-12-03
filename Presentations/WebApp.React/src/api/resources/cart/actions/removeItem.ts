import { del } from '../../../client';
import { endpoints } from '../../../config';
import { getCartId } from '../../../cartId';
import type { CartSnapshot } from '../../../types';

/** DELETE /api/cart/items/{lineId} — removes one basket line. */
export function removeItem(lineId: string, cartId = getCartId()): Promise<CartSnapshot> {
  return del<CartSnapshot>(`${endpoints.cart}/items/${encodeURIComponent(lineId)}`, { cartId });
}
