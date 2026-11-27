import { put } from '../../../client';
import { endpoints } from '../../../config';

/** PUT /api/catalog/products/{id}/tags. */
export function replaceProductTags(id: string, tags: string[]): Promise<void> {
  return put(`${endpoints.catalogCommands}/products/${id}/tags`, { tags }, { auth: true });
}
