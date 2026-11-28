import { post } from '../../../client';
import { endpoints } from '../../../config';

/** POST /api/inventory/back-in-stock/{productId}/notify — queues one batched notification run. */
export function notifyBackInStock(productId: string): Promise<void> {
  return post<void>(`${endpoints.inventory}/back-in-stock/${productId}/notify`, undefined, { auth: true });
}
