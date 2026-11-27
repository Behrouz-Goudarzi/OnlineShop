import { patch } from '../../../client';
import { endpoints } from '../../../config';

/** PATCH /api/catalog/products/{id}/price — records a price change with a reason. */
export function changeProductPrice(id: string, price: number, reason?: string): Promise<{ productId: string; price: number }> {
  return patch(`${endpoints.catalogCommands}/products/${id}/price`, { price, reason: reason || null }, { auth: true });
}
