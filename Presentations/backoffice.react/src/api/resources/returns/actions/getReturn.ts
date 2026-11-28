import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ReturnItem } from '../types';

/** GET /api/admin/returns/{id} — one return with its lines and photos. */
export function getReturn(id: string, signal?: AbortSignal): Promise<ReturnItem> {
  return get<ReturnItem>(`${endpoints.returns}/${id}`, { auth: true, signal });
}
