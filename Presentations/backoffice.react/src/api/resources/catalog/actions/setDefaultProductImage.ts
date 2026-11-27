import { put } from '../../../client';
import { endpoints } from '../../../config';

/** PUT /api/catalog/products/{id}/images/{imageId}/default. */
export function setDefaultProductImage(id: string, imageId: string): Promise<void> {
  return put(`${endpoints.catalogCommands}/products/${id}/images/${imageId}/default`, undefined, { auth: true });
}
