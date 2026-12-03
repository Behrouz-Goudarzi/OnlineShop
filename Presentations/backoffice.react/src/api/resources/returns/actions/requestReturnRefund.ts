import { post } from '../../../client';
import { endpoints } from '../../../config';

export interface ReturnRefundRequestResult {
  refundId: string;
  returnRequestId: string;
  status: string;
}

/** Explicitly starts or replays the approved refund for an inspected return. */
export function requestReturnRefund(id: string, idempotencyKey: string): Promise<ReturnRefundRequestResult> {
  return post<ReturnRefundRequestResult>(`${endpoints.returns}/${id}/request-refund`, {}, {
    auth: true,
    idempotencyKey
  });
}
