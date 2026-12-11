import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

const actions = vi.hoisted(() => ({ listOrders: vi.fn(), getOrder: vi.fn(), listInvoices: vi.fn(), downloadInvoicePdf: vi.fn(), listPaymentChannels: vi.fn(), startPayment: vi.fn() }));
vi.mock('../hooks/useAsync', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../hooks/useAsync')>();
  return actual;
});
vi.mock('../api/resources/orders/actions/listOrders', () => ({ listOrders: actions.listOrders }));
vi.mock('../api/resources/orders/actions/getOrder', () => ({ getOrder: actions.getOrder }));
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
    actions.listOrders.mockReset().mockResolvedValue({ items: [{ id: 'order-1', orderNumber: 'ORD-100001', status: 'PendingPayment', createdAt: '2026-12-03T10:00:00Z', lineCount: 1, total: 1000, currency: 'IRR' }], page: 1, pageSize: 10, totalCount: 1 });
    actions.listInvoices.mockReset().mockResolvedValue([]);
    actions.getOrder.mockReset();
    actions.downloadInvoicePdf.mockReset();
    actions.listPaymentChannels.mockReset().mockResolvedValue([{ id: 'channel-1', kind: 'OnlineGateway' }]);
    actions.startPayment.mockReset();
  });
  afterEach(() => {
    cleanup();
    vi.restoreAllMocks();
  });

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
        { id: 'order-A', orderNumber: 'ORD-100001', status: 'Paid', createdAt: '2026-12-04T10:00:00Z', lineCount: 1, total: 2500, currency: 'IRR' },
        { id: 'order-B', orderNumber: 'ORD-100002', status: 'PendingPayment', createdAt: '2026-12-03T10:00:00Z', lineCount: 2, total: 5000, currency: 'IRR' }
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
    const rowA = (await screen.findByText('ORD-100001')).closest('tr');
    const rowB = (await screen.findByText('ORD-100002')).closest('tr');
    expect(rowA).not.toBeNull();
    expect(rowB).not.toBeNull();

    fireEvent.click(within(rowA as HTMLElement).getByRole('button', { name: 'دریافت PDF' }));
    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toContain('\u062f\u0631\u06cc\u0627\u0641\u062a \u0641\u0627\u06a9\u062a\u0648\u0631 \u0646\u0627\u0645\u0648\u0641\u0642 \u0628\u0648\u062f');
    expect(screen.getByText('ORD-100001')).toBeTruthy();
    expect(screen.getByText('ORD-100002')).toBeTruthy();

    fireEvent.click(within(rowB as HTMLElement).getByRole('button', { name: 'پرداخت' }));
    await waitFor(() => expect(actions.listOrders).toHaveBeenCalledTimes(2));
    await waitFor(() => expect(within(rowB as HTMLElement).queryByRole('button', { name: 'پرداخت' })).toBeNull());
    expect(actions.startPayment).toHaveBeenCalledWith('order-B', 'channel-1');
    expect(within(rowB as HTMLElement).getByText('پرداخت‌شده')).toBeTruthy();
  });

  it('downloads and revokes each invoice Blob URL independently', async () => {
    const orders = {
      items: [
        { id: 'order-A', orderNumber: 'ORD-100001', status: 'Paid', createdAt: '2026-12-04T10:00:00Z', lineCount: 1, total: 2500, currency: 'IRR' },
        { id: 'order-B', orderNumber: 'ORD-100002', status: 'Paid', createdAt: '2026-12-03T10:00:00Z', lineCount: 2, total: 5000, currency: 'IRR' }
      ], page: 1, pageSize: 10, totalCount: 2
    };
    const invoiceRows = [
      { id: 'invoice-A', number: 'INV-A', fiscalYear: 2026, orderId: 'order-A', customerName: 'Customer', total: 2500, currency: 'IRR', issuedAt: '2026-12-04T10:00:00Z' },
      { id: 'invoice-B', number: 'INV-B', fiscalYear: 2026, orderId: 'order-B', customerName: 'Customer', total: 5000, currency: 'IRR', issuedAt: '2026-12-03T10:00:00Z' }
    ];
    const invoiceBlobs = [new Blob(['invoice A']), new Blob(['invoice B'])];
    const blobUrls = ['blob:invoice-A', 'blob:invoice-B'];
    const originalCreateObjectURL = Object.getOwnPropertyDescriptor(URL, 'createObjectURL');
    const originalRevokeObjectURL = Object.getOwnPropertyDescriptor(URL, 'revokeObjectURL');
    const lifecycle: Array<{ action: 'download' | 'revoke'; url: string }> = [];
    const createObjectURL = vi.fn().mockReturnValueOnce(blobUrls[0]).mockReturnValueOnce(blobUrls[1]);
    const revokeObjectURL = vi.fn((url: string) => lifecycle.push({ action: 'revoke', url }));
    Object.defineProperty(URL, 'createObjectURL', { configurable: true, value: createObjectURL });
    Object.defineProperty(URL, 'revokeObjectURL', { configurable: true, value: revokeObjectURL });
    const downloadedAnchors: Array<{ href: string; filename: string }> = [];
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (this: HTMLAnchorElement) {
      downloadedAnchors.push({ href: this.href, filename: this.download });
      lifecycle.push({ action: 'download', url: this.href });
    });

    try {
      actions.listOrders.mockReset().mockResolvedValueOnce(orders);
      actions.listInvoices.mockResolvedValueOnce(invoiceRows);
      actions.downloadInvoicePdf.mockResolvedValueOnce(invoiceBlobs[0]).mockResolvedValueOnce(invoiceBlobs[1]);
      render(<MemoryRouter><OrdersPage /></MemoryRouter>);

      const rowA = (await screen.findByText('ORD-100001')).closest('tr') as HTMLElement;
      const rowB = (await screen.findByText('ORD-100002')).closest('tr') as HTMLElement;
      fireEvent.click(await within(rowA).findByRole('button', { name: 'دریافت PDF' }));
      await waitFor(() => expect(actions.downloadInvoicePdf).toHaveBeenCalledTimes(1));
      fireEvent.click(await within(rowB).findByRole('button', { name: 'دریافت PDF' }));
      await waitFor(() => expect(actions.downloadInvoicePdf).toHaveBeenCalledTimes(2));
      await waitFor(() => expect(revokeObjectURL).toHaveBeenCalledTimes(2));

      expect(createObjectURL).toHaveBeenNthCalledWith(1, invoiceBlobs[0]);
      expect(createObjectURL).toHaveBeenNthCalledWith(2, invoiceBlobs[1]);
      expect(downloadedAnchors).toEqual([
        { href: blobUrls[0], filename: 'invoice-INV-A.pdf' },
        { href: blobUrls[1], filename: 'invoice-INV-B.pdf' }
      ]);
      for (const blobUrl of blobUrls) {
        expect(downloadedAnchors.filter((anchor) => anchor.href === blobUrl)).toHaveLength(1);
        expect(revokeObjectURL.mock.calls.filter(([revokedUrl]) => revokedUrl === blobUrl)).toHaveLength(1);
        expect(lifecycle.findIndex((event) => event.action === 'download' && event.url === blobUrl))
          .toBeLessThan(lifecycle.findIndex((event) => event.action === 'revoke' && event.url === blobUrl));
      }
    } finally {
      if (originalCreateObjectURL) Object.defineProperty(URL, 'createObjectURL', originalCreateObjectURL);
      else Reflect.deleteProperty(URL, 'createObjectURL');
      if (originalRevokeObjectURL) Object.defineProperty(URL, 'revokeObjectURL', originalRevokeObjectURL);
      else Reflect.deleteProperty(URL, 'revokeObjectURL');
    }
  });

  it('shows each order status in its own row without relying on color', async () => {
    actions.listOrders.mockReset().mockResolvedValueOnce({
      items: [
        { id: 'order-paid', orderNumber: 'ORD-100003', status: 'Paid', createdAt: '2026-12-04T10:00:00Z', lineCount: 1, total: 2500, currency: 'IRR' },
        { id: 'order-pending', orderNumber: 'ORD-100004', status: 'PendingPayment', createdAt: '2026-12-03T10:00:00Z', lineCount: 2, total: 5000, currency: 'IRR' }
      ], page: 1, pageSize: 10, totalCount: 2
    });
    actions.listInvoices.mockResolvedValueOnce([]);
    render(<MemoryRouter><OrdersPage /></MemoryRouter>);

    const paidRow = (await screen.findByText('ORD-100003')).closest('tr') as HTMLElement;
    const pendingRow = (await screen.findByText('ORD-100004')).closest('tr') as HTMLElement;
    expect(within(paidRow).getByText(/\u0631\u06cc\u0627\u0644/)).toBeTruthy();
    expect(within(paidRow).getByText('پرداخت‌شده')).toBeTruthy();
    expect(within(pendingRow).getByText('در انتظار پرداخت')).toBeTruthy();
    expect(within(paidRow).queryByText('در انتظار پرداخت')).toBeNull();
    expect(within(pendingRow).queryByText('پرداخت‌شده')).toBeNull();
  });

  it('opens the selected order details and offers return using the order id behind its readable number', async () => {
    actions.listOrders.mockResolvedValueOnce({
      items: [{ id: 'order-1', orderNumber: 'ORD-100001', status: 'Delivered', createdAt: '2026-12-04T10:00:00Z', lineCount: 1, total: 2500, currency: 'IRR' }],
      page: 1, pageSize: 10, totalCount: 1
    });
    actions.getOrder.mockResolvedValueOnce({
      id: 'order-1', orderNumber: 'ORD-100001', status: 'Delivered', statusTitle: 'تحویل‌شده',
      createdAt: '2026-12-04T10:00:00Z', deliveredAt: '2026-12-05T10:00:00Z', total: 2500,
      shippingFee: 0, currency: 'IRR', lineCount: 1,
      lines: [{ id: 'line-1', productId: 'product-1', productName: 'Tea', unitPrice: 2500, quantity: 1,
        discountPercent: 0, total: 2500, nonReturnable: false, shippedQuantity: 1, canceledQuantity: 0 }]
    });
    render(<MemoryRouter><OrdersPage /></MemoryRouter>);

    fireEvent.click(await screen.findByRole('button', { name: /جزئیات.*ORD-100001/ }));

    const details = await screen.findByRole('region', { name: 'جزئیات سفارش ORD-100001' });
    expect(within(details).getByRole('list').textContent).toContain('Tea');
    expect(actions.getOrder).toHaveBeenCalledWith('order-1', expect.any(AbortSignal));
    expect(within(details).getByRole('link', { name: /درخواست مرجوعی/ }).getAttribute('href')).toBe('/returns?orderId=order-1');
  });
});
