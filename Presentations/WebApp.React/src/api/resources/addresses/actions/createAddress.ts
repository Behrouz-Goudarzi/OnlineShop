import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CustomerAddress, CustomerAddressRequest } from '../../../types';

/** POST /api/addresses — the owner comes from the token, never from the body. */
export function createAddress(request: CustomerAddressRequest): Promise<CustomerAddress> {
  return post<CustomerAddress>(endpoints.addresses, request, { auth: true });
}
