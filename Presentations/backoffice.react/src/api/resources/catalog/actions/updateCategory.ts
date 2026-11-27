import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { CategoryInput } from '../types';

/** PUT /api/catalog/categories/{id}. */
export function updateCategory(id: string, input: CategoryInput): Promise<unknown> {
  return put(`${endpoints.catalogCommands}/categories/${id}`, input, { auth: true });
}
