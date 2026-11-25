import { get } from '../../../client';
import { endpoints } from '../../../config';
import { getCartId } from '../../../cartId';
import type { CartSnapshot } from '../../../types';

/** GET /api/cart — the current basket for this browser. */
export function getCart(signal?: AbortSignal): Promise<CartSnapshot> {
  return get<CartSnapshot>(endpoints.cart, { cartId: getCartId(), signal });
}
