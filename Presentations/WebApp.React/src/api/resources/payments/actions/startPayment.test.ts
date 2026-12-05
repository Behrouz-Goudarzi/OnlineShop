import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError } from '../../../errors';

const api = vi.hoisted(() => ({ post: vi.fn() }));
vi.mock('../../../client', () => ({ post: api.post }));

import { startPayment } from './startPayment';

describe('startPayment idempotency', () => {
  beforeEach(() => {
    window.sessionStorage.clear();
    api.post.mockReset();
  });

  afterEach(() => window.sessionStorage.clear());

  it('persists and reuses the same key after an ambiguous network failure', async () => {
    api.post.mockRejectedValueOnce(new TypeError('network timeout'))
      .mockResolvedValueOnce({ paymentId: 'payment-a', redirectUrl: 'https://gateway.invalid/a', status: 'started' });

    await expect(startPayment('order-a', 'channel-a')).rejects.toThrow('network timeout');
    const saved = JSON.parse(window.sessionStorage.getItem('payment-intent:order-a:channel-a') ?? '{}');
    expect(saved.key).toBeTruthy();
    await startPayment('order-a', 'channel-a');

    expect(api.post).toHaveBeenNthCalledWith(1, expect.any(String), { orderId: 'order-a', channelId: 'channel-a' },
      expect.objectContaining({ idempotencyKey: saved.key }));
    expect(api.post).toHaveBeenNthCalledWith(2, expect.any(String), { orderId: 'order-a', channelId: 'channel-a' },
      expect.objectContaining({ idempotencyKey: saved.key }));
    expect(JSON.parse(window.sessionStorage.getItem('payment-intent:order-a:channel-a') ?? '{}').paymentId)
      .toBe('payment-a');
  });

  it('rotates a definitively failed key only on the next explicit start action', async () => {
    api.post.mockRejectedValueOnce(new ApiError('rejected', 409, { code: 'payment.gateway_start_rejected' }))
      .mockResolvedValueOnce({ paymentId: 'payment-b', redirectUrl: 'https://gateway.invalid/b', status: 'started' });

    await expect(startPayment('order-b', 'channel-a')).rejects.toThrow('rejected');
    const failed = JSON.parse(window.sessionStorage.getItem('payment-intent:order-b:channel-a') ?? '{}');
    expect(failed.definitiveFailure).toBe(true);
    await startPayment('order-b', 'channel-a');
    const next = JSON.parse(window.sessionStorage.getItem('payment-intent:order-b:channel-a') ?? '{}');
    expect(next.key).not.toBe(failed.key);
    expect(api.post.mock.calls[1]?.[2]?.idempotencyKey).toBe(next.key);
  });

  it('does not send the payment request when the key cannot be persisted first', () => {
    const persist = vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new DOMException('Storage is unavailable.', 'QuotaExceededError');
    });

    expect(() => startPayment('order-c', 'channel-a')).toThrow('Storage is unavailable.');
    expect(api.post).not.toHaveBeenCalled();
    persist.mockRestore();
  });
});
