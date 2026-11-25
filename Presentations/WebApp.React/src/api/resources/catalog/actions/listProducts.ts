import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ProductPage, ProductQuery } from '../../../types';

/** GET /api/catalog/products — paged, filtered product listing. */
export function listProducts(query: ProductQuery = {}, signal?: AbortSignal): Promise<ProductPage> {
  return get<ProductPage>(endpoints.products, {
    signal,
    query: {
      search: query.search,
      categoryId: query.categoryId,
      collection: query.collection ?? 'all',
      sort: query.sort ?? 'name',
      salesUnit: query.salesUnit,
      page: query.page ?? 1,
      pageSize: query.pageSize ?? 12
    }
  });
}
