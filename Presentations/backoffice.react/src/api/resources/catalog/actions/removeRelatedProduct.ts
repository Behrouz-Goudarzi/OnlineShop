import { del } from '../../../client';
import { endpoints } from '../../../config';

/** DELETE /api/catalog/products/{id}/related-products/{relatedId}. */
export function removeRelatedProduct(id: string, relatedId: string): Promise<void> {
  return del(`${endpoints.catalogCommands}/products/${id}/related-products/${relatedId}`, { auth: true });
}
