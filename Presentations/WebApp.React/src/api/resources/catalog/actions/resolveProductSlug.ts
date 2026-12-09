import { get } from '../../../client';
import { endpoints } from '../../../config';

export interface ProductSlugResolution {
  status: 'ok' | 'moved';
  product: { productId: string; name: string; slug: string };
}

/** GET /api/catalog/products/by-slug/{slug} — resolve a current or retired public address. */
export function resolveProductSlug(slug: string, signal?: AbortSignal): Promise<ProductSlugResolution> {
  return get<ProductSlugResolution>(`${endpoints.products}/by-slug/${encodeURIComponent(slug)}`, { signal });
}
