import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

const actions = vi.hoisted(() => ({ listOrders: vi.fn(), listInvoices: vi.fn(), downloadInvoicePdf: vi.fn(), listPaymentChannels: vi.fn(), startPayment: vi.fn() }));
vi.mock('../hooks/useAsync', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../hooks/useAsync')>();
  return actual;
});
vi.mock('../api/resources/orders/actions/listOrders', () => ({ listOrders: actions.listOrders }));
vi.mock('../api/resources/orders/actions/listInvoices', () => ({ listInvoices: actions.listInvoices }));
vi.mock('../api/resources/orders/actions/downloadInvoicePdf', () => ({ downloadInvoicePdf: actions.downloadInvoicePdf }));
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
    actions.listOrders.mockReset().mockResolvedValue({ items: [{ id: 'order-1', status: 'PendingPayment', createdAt: '2026-12-03T10:00:00Z', lineCount: 1, total: 1000, currency: 'IRR' }], page: 1, pageSize: 10, totalCount: 1 });
    actions.listInvoices.mockReset().mockResolvedValue([]);
    actions.downloadInvoicePdf.mockReset();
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

  it('keeps the orders list usable and identifies an invoice download failure', async () => {
    const initialOrders = {
      items: [
        { id: 'order-A', status: 'Paid', createdAt: '2026-12-04T10:00:00Z', lineCount: 1, total: 2500, currency: 'IRR' },
        { id: 'order-B', status: 'PendingPayment', createdAt: '2026-12-03T10:00:00Z', lineCount: 2, total: 5000, currency: 'IRR' }
      ], page: 1, pageSize: 10, totalCount: 2
    };
    const updatedOrders = { ...initialOrders, items: [initialOrders.items[0], { ...initialOrders.items[1], status: 'Paid' }] };
    actions.listOrders.mockReset().mockResolvedValueOnce(initialOrders).mockResolvedValueOnce(updatedOrders);
    actions.listInvoices.mockResolvedValueOnce([{
      id: 'invoice-A', number: 'INV-A', fiscalYear: 2026, orderId: 'order-A', customerName: 'Customer', total: 2500, currency: 'IRR', issuedAt: '2026-12-04T10:00:00Z'
    }]);
    actions.downloadInvoicePdf.mockRejectedValueOnce(new Error('Invoice service unavailable.'));
    actions.startPayment.mockResolvedValueOnce({ paymentId: 'payment-B', redirectUrl: null, status: 'paid' });

    render(<MemoryRouter><OrdersPage /></MemoryRouter>);
    const rowA = (await screen.findByText('order-A')).closest('tr');
    const rowB = (await screen.findByText('order-B')).closest('tr');
    expect(rowA).not.toBeNull();
    expect(rowB).not.toBeNull();

    fireEvent.click(within(rowA as HTMLElement).getByRole('button', { name: 'دریافت PDF' }));
    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toContain('\u062f\u0631\u06cc\u0627\u0641\u062a \u0641\u0627\u06a9\u062a\u0648\u0631 \u0646\u0627\u0645\u0648\u0641\u0642 \u0628\u0648\u062f');
    expect(screen.getByText('order-A')).toBeTruthy();
    expect(screen.getByText('order-B')).toBeTruthy();

    fireEvent.click(within(rowB as HTMLElement).getByRole('button', { name: 'پرداخت' }));
    await waitFor(() => expect(actions.listOrders).toHaveBeenCalledTimes(2));
    await waitFor(() => expect(within(rowB as HTMLElement).queryByRole('button', { name: 'پرداخت' })).toBeNull());
    expect(actions.startPayment).toHaveBeenCalledWith('order-B', 'channel-1');
    expect(within(rowB as HTMLElement).getByText('پرداخت‌شده')).toBeTruthy();
  });
});
