import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CreateSupplierInput } from '../types';

/** POST /api/inventory/suppliers — returns the new id. */
export function createSupplier(input: CreateSupplierInput): Promise<{ id: string }> {
  return post<{ id: string }>(`${endpoints.inventory}/suppliers`, input, { auth: true });
}
