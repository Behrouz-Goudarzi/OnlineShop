import { post } from '../../../client';

/** POST /api/products/{id}/back-in-stock — asks to be told when the product is back. */
export function subscribeBackInStock(productId: string, email: string): Promise<{ subscribed: boolean; alreadyWaiting: boolean }> {
  return post<{ subscribed: boolean; alreadyWaiting: boolean }>(`api/products/${productId}/back-in-stock`, { email });
}
