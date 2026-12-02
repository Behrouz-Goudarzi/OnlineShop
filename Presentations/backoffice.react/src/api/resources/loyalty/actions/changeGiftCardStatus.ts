import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { GiftCardItem } from '../types';

export function changeGiftCardStatus(id: string, status: 'enable' | 'disable'): Promise<GiftCardItem> {
  return post<GiftCardItem>(`${endpoints.giftCards}/${id}/${status}`, {}, { auth: true });
}
