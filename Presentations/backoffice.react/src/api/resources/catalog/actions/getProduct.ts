import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { CatalogProduct } from '../types';

/** GET /api/admin/catalog/products/{id}. */
export function getProduct(id: string, signal?: AbortSignal): Promise<CatalogProduct> {
  return get<CatalogProduct>(`${endpoints.catalog}/products/${id}`, { auth: true, signal });
}
