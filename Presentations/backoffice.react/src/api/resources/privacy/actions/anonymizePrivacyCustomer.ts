import { post } from '../../../client';
import { endpoints } from '../../../config';

export interface AnonymizeResult { userId: string; anonymizedAt: string; removedAddresses: number }

export function anonymizePrivacyCustomer(userId: string, idempotencyKey: string): Promise<AnonymizeResult> {
  return post<AnonymizeResult>(`${endpoints.privacy}/${userId}/anonymize`, {}, { auth: true, idempotencyKey });
}
