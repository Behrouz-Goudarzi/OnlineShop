import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CreateAccountInput } from '../types';

/** POST /api/accounting/accounts — returns the new account id. */
export function createAccount(input: CreateAccountInput): Promise<{ id: string }> {
  return post<{ id: string }>(`${endpoints.accounting}/accounts`, input, { auth: true });
}
