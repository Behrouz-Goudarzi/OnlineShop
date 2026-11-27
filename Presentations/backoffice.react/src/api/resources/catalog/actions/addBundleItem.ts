import { post } from '../../../client';
import { endpoints } from '../../../config';

/** POST /api/catalog/products/{id}/bundle-items. */
export function addBundleItem(id: string, componentProductId: string, quantity: number): Promise<void> {
  return post(`${endpoints.catalogCommands}/products/${id}/bundle-items`, { componentProductId, quantity }, { auth: true });
}
