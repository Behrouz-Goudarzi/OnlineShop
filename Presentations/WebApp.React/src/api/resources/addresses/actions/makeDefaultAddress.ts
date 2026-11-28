import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CustomerAddress } from '../../../types';

/** POST /api/addresses/{id}/default — exactly one address stays default. */
export function makeDefaultAddress(id: string): Promise<CustomerAddress> {
  return post<CustomerAddress>(`${endpoints.addresses}/${id}/default`, undefined, { auth: true });
}
