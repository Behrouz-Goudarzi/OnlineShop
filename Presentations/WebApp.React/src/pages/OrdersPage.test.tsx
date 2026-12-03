import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

const actions = vi.hoisted(() => ({ listInvoices: vi.fn(), listPaymentChannels: vi.fn(), startPayment: vi.fn() }));
vi.mock('../hooks/useAsync', () => ({
  useAsync: () => ({
    data: { items: [{ id: 'order-1', status: 'PendingPayment', createdAt: '2026-12-03T10:00:00Z', lineCount: 1, total: 1000, currency: 'IRR' }], totalCount: 1 },
    loading: false,
    error: null,
    reload: vi.fn()
  })
}));
vi.mock('../api/resources/orders/actions/listInvoices', () => ({ listInvoices: actions.listInvoices }));
vi.mock('../api/resources/payments/actions/listPaymentChannels', () => ({ listPaymentChannels: actions.listPaymentChannels }));
vi.mock('../api/resources/payments/actions/startPayment', () => ({ startPayment: actions.startPayment }));

import { OrdersPage } from './OrdersPage';

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((complete, fail) => { resolve = complete; reject = fail; });
  return { promise, resolve, reject };
}

describe('OrdersPage payment action', () => {
  beforeEach(() => {
    actions.listInvoices.mockReset().mockResolvedValue([]);
    actions.listPaymentChannels.mockReset().mockResolvedValue([{ id: 'channel-1', kind: 'OnlineGateway' }]);
    actions.startPayment.mockReset();
  });
  afterEach(cleanup);

  it('permits one manual retry after an error and suppresses overlapping starts for the same order', async () => {
    const pendingRetry = deferred<never>();
    actions.startPayment.mockRejectedValueOnce(new Error('Gateway response unavailable.'))
      .mockReturnValueOnce(pendingRetry.promise);
    render(<MemoryRouter><OrdersPage /></MemoryRouter>);

    fireEvent.click(await screen.findByRole('button', { name: 'پرداخت' }));
    await screen.findByRole('alert');
    const retry = screen.getByRole('button', { name: 'پرداخت' });
    fireEvent.click(retry);
    fireEvent.click(retry);

    await waitFor(() => expect(actions.startPayment).toHaveBeenCalledTimes(2));
    expect(actions.startPayment).toHaveBeenNthCalledWith(1, 'order-1', 'channel-1');
    expect(actions.startPayment).toHaveBeenNthCalledWith(2, 'order-1', 'channel-1');
  });
});
