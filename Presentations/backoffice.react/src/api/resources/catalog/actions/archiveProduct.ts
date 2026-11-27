import { post } from '../../../client';
import { endpoints } from '../../../config';

/** POST /api/catalog/products/{id}/archive. */
export function archiveProduct(id: string): Promise<void> {
  return post(`${endpoints.catalogCommands}/products/${id}/archive`, undefined, { auth: true });
}
