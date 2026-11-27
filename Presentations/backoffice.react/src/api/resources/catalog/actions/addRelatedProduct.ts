import { post } from '../../../client';
import { endpoints } from '../../../config';

/** POST /api/catalog/products/{id}/related-products. */
export function addRelatedProduct(id: string, relatedProductId: string, kind: string, displayOrder?: number): Promise<void> {
  return post(`${endpoints.catalogCommands}/products/${id}/related-products`, { relatedProductId, kind, displayOrder: displayOrder ?? null }, { auth: true });
}
