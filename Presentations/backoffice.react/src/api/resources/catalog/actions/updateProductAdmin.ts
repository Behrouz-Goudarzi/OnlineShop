import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { UpdateProductAdminInput } from '../types';

/** PUT /api/catalog/products/{id}/admin — one atomic details, category, price and policy save. */
export function updateProductAdmin(id: string, input: UpdateProductAdminInput): Promise<{ productId: string; status: string }> {
  return put(`${endpoints.catalogCommands}/products/${id}/admin`, input, { auth: true });
}
