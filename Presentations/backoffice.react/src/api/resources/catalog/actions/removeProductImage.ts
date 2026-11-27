import { del } from '../../../client';
import { endpoints } from '../../../config';

/** DELETE /api/catalog/products/{id}/images/{imageId}. */
export function removeProductImage(id: string, imageId: string): Promise<void> {
  return del(`${endpoints.catalogCommands}/products/${id}/images/${imageId}`, { auth: true });
}
