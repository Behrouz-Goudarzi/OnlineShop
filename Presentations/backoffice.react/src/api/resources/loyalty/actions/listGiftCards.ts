import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { GiftCardItem } from '../types';

export function listGiftCards(query: { status?: string; skip?: number; take?: number } = {}, signal?: AbortSignal): Promise<GiftCardItem[]> {
  return get<GiftCardItem[]>(endpoints.giftCards, { auth: true, query, signal });
}
