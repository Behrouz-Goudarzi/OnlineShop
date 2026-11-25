import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { Category } from '../../../types';

/** GET /api/catalog/categories — active categories for navigation and filters. */
export function listCategories(signal?: AbortSignal): Promise<Category[]> {
  return get<Category[]>(endpoints.categories, { signal });
}
