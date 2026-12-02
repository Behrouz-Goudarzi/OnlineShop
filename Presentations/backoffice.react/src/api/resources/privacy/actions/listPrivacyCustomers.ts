import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { PrivacyCustomer } from '../types';

export function listPrivacyCustomers(query: { search?: string; skip?: number; take?: number } = {}, signal?: AbortSignal): Promise<PrivacyCustomer[]> {
  return get<PrivacyCustomer[]>(endpoints.privacy, { auth: true, query, signal });
}
