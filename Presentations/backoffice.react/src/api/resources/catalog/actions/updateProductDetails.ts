import { put } from '../../../client';
import { endpoints } from '../../../config';

/** PUT /api/catalog/products/{id} — title and description only. */
export function updateProductDetails(id: string, name: string, description: string): Promise<void> {
  return put(`${endpoints.catalogCommands}/products/${id}`, { name, description }, { auth: true });
}
