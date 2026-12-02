import { post } from '../../../client';
import { endpoints } from '../../../config';

export interface WalletMoveResult { balance: number }

export function moveWallet(userId: string, kind: 'credit' | 'debit', amount: number, reason: string, idempotencyKey: string): Promise<WalletMoveResult> {
  return post<WalletMoveResult>(`${endpoints.wallets}/${userId}/${kind}`, { amount, reason, reference: '' }, { auth: true, idempotencyKey });
}
