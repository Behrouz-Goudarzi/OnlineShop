import { post } from '../../../client';
import { endpoints } from '../../../config';

/** POST /api/catalog/products/{id}/images. */
export function addProductImage(id: string, url: string, alternativeText: string, isDefault = false): Promise<{ productId: string; imageId: string; isDefault: boolean }> {
  return post(`${endpoints.catalogCommands}/products/${id}/images`, { url, alternativeText, isDefault }, { auth: true });
}
