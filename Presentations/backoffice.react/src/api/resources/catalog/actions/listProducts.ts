import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { CatalogProductPage } from '../types';

export interface ListProductsQuery {
  search?: string;
  status?: string;
  categoryId?: string;
  page?: number;
  pageSize?: number;
}

/** GET /api/admin/catalog/products — paged admin product list. */
export function listProducts(query: ListProductsQuery = {}, signal?: AbortSignal): Promise<CatalogProductPage> {
  return get<CatalogProductPage>(`${endpoints.catalog}/products`, { auth: true, query: { ...query }, signal });
}
