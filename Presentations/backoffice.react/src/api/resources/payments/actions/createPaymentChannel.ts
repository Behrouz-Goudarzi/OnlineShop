import { post } from '../../../client';
import { endpoints } from '../../../config';

export interface CreatePaymentChannelInput {
  name: string;
  kind: number;
  provider?: string | null;
  terminalName?: string | null;
  accountingAccountId: string;
}

/** POST /api/payments/channels — kind is the numeric PaymentChannelKind enum. */
export function createPaymentChannel(input: CreatePaymentChannelInput): Promise<{ id: string }> {
  return post<{ id: string }>(`${endpoints.payments}/channels`, input, { auth: true });
}
