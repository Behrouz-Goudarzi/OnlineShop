import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { SupplierItem } from '../types';

/** GET /api/inventory/suppliers — Warehouse policy. */
export function listSuppliers(signal?: AbortSignal): Promise<SupplierItem[]> {
  return get<SupplierItem[]>(`${endpoints.inventory}/suppliers`, { auth: true, signal });
}
