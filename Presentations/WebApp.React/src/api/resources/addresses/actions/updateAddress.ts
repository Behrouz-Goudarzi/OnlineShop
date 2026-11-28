import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { CustomerAddress, CustomerAddressRequest } from '../../../types';

/** PUT /api/addresses/{id} — editing an address that belongs to the caller. */
export function updateAddress(id: string, request: CustomerAddressRequest): Promise<CustomerAddress> {
  return put<CustomerAddress>(`${endpoints.addresses}/${id}`, request, { auth: true });
}
