import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { AbandonedCartItem } from '../types';

export function listAbandonedCarts(query: { status?: string; skip?: number; take?: number } = {}, signal?: AbortSignal): Promise<AbandonedCartItem[]> {
  return get<AbandonedCartItem[]>(endpoints.abandonedCarts, { auth: true, query, signal });
}
