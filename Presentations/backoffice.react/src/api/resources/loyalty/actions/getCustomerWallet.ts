import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { WalletView } from '../types';

export function getCustomerWallet(userId: string, signal?: AbortSignal): Promise<WalletView> {
  return get<WalletView>(`${endpoints.wallets}/${userId}`, { auth: true, signal, query: { take: 200 } });
}
