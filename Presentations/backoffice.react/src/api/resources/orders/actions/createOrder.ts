import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CreateOrderInput, CreateOrderResult } from '../types';

/**
 * POST /api/orders — the API requires an Idempotency-Key header and replays the
 * first result for a repeated key, so the caller must send one stable key per attempt.
 */
export function createOrder(
  input: CreateOrderInput,
  idempotencyKey: string,
  signal?: AbortSignal
): Promise<CreateOrderResult> {
  return post<CreateOrderResult>(endpoints.orders, input, { auth: true, idempotencyKey, signal });
}
