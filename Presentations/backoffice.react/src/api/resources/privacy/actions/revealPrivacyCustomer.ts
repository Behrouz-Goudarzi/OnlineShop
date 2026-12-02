import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { RevealedCustomerDetail } from '../types';

export function revealPrivacyCustomer(userId: string): Promise<RevealedCustomerDetail> {
  return post<RevealedCustomerDetail>(`${endpoints.privacy}/${userId}/reveal`, {}, { auth: true });
}
