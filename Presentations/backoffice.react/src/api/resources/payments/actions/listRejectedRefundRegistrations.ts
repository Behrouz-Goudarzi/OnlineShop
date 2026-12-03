import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { RejectedRefundRegistrationPage } from '../types';

/** Read-only, paged follow-up list. The response intentionally contains no gateway credentials or payload. */
export function listRejectedRefundRegistrations(
  page: number,
  pageSize = 20,
  signal?: AbortSignal
): Promise<RejectedRefundRegistrationPage> {
  return get<RejectedRefundRegistrationPage>(`${endpoints.payments}/refund-registration-rejections`, {
    auth: true,
    query: { page, pageSize },
    signal
  });
}
