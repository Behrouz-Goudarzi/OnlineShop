import { post } from '../../../client';
import { endpoints } from '../../../config';
import { getCartId } from '../../../cartId';
import type { CartSnapshot } from '../../../types';

/** POST /api/cart/items — adds a product quantity to the basket. */
export function addItem(productId: string, quantity: number, idempotencyKey: string = crypto.randomUUID(), cartId = getCartId()): Promise<CartSnapshot> {
  return post<CartSnapshot>(`${endpoints.cart}/items`, { productId, quantity }, { cartId, idempotencyKey });
}
