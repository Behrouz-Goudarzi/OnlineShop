import { put } from '../../../client';
import { endpoints } from '../../../config';

/** PUT /api/catalog/products/{id}/category. Null removes the product from a category. */
export function changeProductCategory(id: string, categoryId: string | null): Promise<void> {
  return put(`${endpoints.catalogCommands}/products/${id}/category`, { categoryId }, { auth: true });
}
