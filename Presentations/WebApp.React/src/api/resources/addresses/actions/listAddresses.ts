import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { CustomerAddress } from '../../../types';

/** GET /api/addresses — the signed-in customer's address book, default first. */
export function listAddresses(signal?: AbortSignal): Promise<CustomerAddress[]> {
  return get<CustomerAddress[]>(endpoints.addresses, { auth: true, signal });
}
