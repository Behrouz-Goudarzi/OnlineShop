import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { StartedPayment } from '../../../types';
import {
  preparePaymentIntent,
  recordDefinitivePaymentFailure,
  recordStartedPayment,
  clearCompletedPaymentIntent
} from '../paymentIntent';

/** POST /api/payments/checkout — opens a gateway transaction and returns where to send the buyer. */
export function startPayment(orderId: string, channelId: string): Promise<StartedPayment> {
  const intent = preparePaymentIntent(orderId, channelId);
  return post<StartedPayment>(`${endpoints.payments}/checkout`, { orderId, channelId }, {
    auth: true,
    idempotencyKey: intent.key
  }).then((payment) => {
    if (payment.status === 'started' || (!payment.status && payment.redirectUrl))
      recordStartedPayment(orderId, channelId, intent.key, payment.paymentId);
    else if (payment.paymentId && (payment.status === 'paid' || payment.status === 'failed'))
      clearCompletedPaymentIntent(payment.paymentId);
    return payment;
  }).catch((failure: unknown) => {
    recordDefinitivePaymentFailure(orderId, channelId, intent.key, failure);
    throw failure;
  });
}
