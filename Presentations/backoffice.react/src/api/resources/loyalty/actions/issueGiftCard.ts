import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { GiftCardItem } from '../types';

export function issueGiftCard(input: { code?: string; amount: number; expiresAt?: string | null }): Promise<GiftCardItem> {
  return post<GiftCardItem>(endpoints.giftCards, input, { auth: true });
}
