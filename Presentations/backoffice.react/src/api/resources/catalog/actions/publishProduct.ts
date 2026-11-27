import { post } from '../../../client';
import { endpoints } from '../../../config';

/** POST /api/catalog/products/{id}/publish. */
export function publishProduct(id: string): Promise<void> {
  return post(`${endpoints.catalogCommands}/products/${id}/publish`, undefined, { auth: true });
}
