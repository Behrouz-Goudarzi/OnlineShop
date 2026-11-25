import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { Product } from '../../../types';

/** GET /api/catalog/products/{id} — a single product. */
export function getProduct(id: string, signal?: AbortSignal): Promise<Product> {
  return get<Product>(`${endpoints.products}/${encodeURIComponent(id)}`, { signal });
}
