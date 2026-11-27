import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { CatalogCategory } from '../types';

/** GET /api/admin/catalog/categories — active and inactive categories. */
export function listCategories(signal?: AbortSignal): Promise<CatalogCategory[]> {
  return get<CatalogCategory[]>(`${endpoints.catalog}/categories`, { auth: true, signal });
}
