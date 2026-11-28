import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CreateReturnInput, CustomerReturn } from '../types';

/**
 * POST /api/returns — the API takes the quantity and the product id only; the price and the
 * bought quantity always come from the stored order, so a client cannot inflate a refund.
 */
export function createReturn(input: CreateReturnInput): Promise<CustomerReturn> {
  return post<CustomerReturn>(endpoints.returns, input, { auth: true });
}
