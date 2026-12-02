import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { PrivacyCustomerDetail } from '../types';

export function getPrivacyCustomer(userId: string, signal?: AbortSignal): Promise<PrivacyCustomerDetail> {
  return get<PrivacyCustomerDetail>(`${endpoints.privacy}/${userId}`, { auth: true, signal });
}
