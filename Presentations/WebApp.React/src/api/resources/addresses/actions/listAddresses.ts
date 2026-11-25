import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { Address } from '../../../types';

/** GET /api/addresses — the signed-in customer's saved addresses. */
export function listAddresses(signal?: AbortSignal): Promise<Address[]> {
  return get<Address[]>(endpoints.addresses, { auth: true, signal });
}
