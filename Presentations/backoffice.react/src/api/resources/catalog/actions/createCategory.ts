import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CategoryInput } from '../types';

/** POST /api/catalog/categories. */
export function createCategory(input: CategoryInput): Promise<unknown> {
  return post(`${endpoints.catalogCommands}/categories`, input, { auth: true });
}
