import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { act, cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { createReturn } from '../api/resources/returns/actions/createReturn';
import { listMyReturns } from '../api/resources/returns/actions/listReturns';
import { getOrder, type OrderDetail } from '../api/resources/orders/actions/getOrder';
import type { CustomerReturn } from '../api/resources/returns/types';
import { ReturnsPage } from './ReturnsPage';

vi.mock('../api/resources/returns/actions/listReturns', () => ({ listMyReturns: vi.fn() }));
vi.mock('../api/resources/orders/actions/getOrder', () => ({ getOrder: vi.fn() }));
vi.mock('../api/resources/returns/actions/createReturn', () => ({ createReturn: vi.fn() }));

const listMyReturnsMock = vi.mocked(listMyReturns);
const getOrderMock = vi.mocked(getOrder);
const createReturnMock = vi.mocked(createReturn);

const returnItem = (status: CustomerReturn['status'], statusTitle: string): CustomerReturn => ({
  id: 'return-1',
  orderId: 'order-1',
  status,
  statusTitle,
  reason: 'Other',
  reasonTitle: 'سایر',
  destination: 'Wallet',
  currency: 'IRR',
  requestedAt: '2026-11-20T10:00:00Z',
  refundAmount: 42_000,
  shippingRefund: 0,
  totalRefund: 42_000,
  photoUrls: [],
  lines: [],
  ageDays: 13
});

function renderReturns(initialEntries = ['/returns']) {
  return render(
    <MemoryRouter initialEntries={initialEntries}>
      <ReturnsPage />
    </MemoryRouter>
  );
}

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>((complete) => { resolve = complete; });
  return { promise, resolve };
}

function orderDetail(id: string, productId: string, productName: string): OrderDetail {
  return {
    id,
    orderNumber: 'ORD-100001',
    status: 'Delivered',
    statusTitle: 'تحویل‌شده',
    createdAt: '2026-12-04T10:00:00Z',
    deliveredAt: '2026-12-05T10:00:00Z',
    total: 5000,
    shippingFee: 0,
    currency: 'IRR',
    lineCount: 1,
    lines: [{ productId, productName, unitPrice: 5000, quantity: 1, discountPercent: 0, total: 5000, nonReturnable: false }]
  };
}

describe('Storefront ReturnsPage', () => {
  beforeEach(() => {
    getOrderMock.mockReset();
    createReturnMock.mockReset().mockResolvedValue(returnItem('Requested', 'درخواست ثبت شد'));
    listMyReturnsMock.mockResolvedValue({
      items: [returnItem('Refunded', 'بازپرداخت‌شده')],
      page: 1,
      pageSize: 10,
      totalCount: 1
    });
  });

  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it('shows historical Refunded status and amount without claiming that money was paid or not paid', async () => {
    renderReturns();

    expect(await screen.findByText(/در سابقهٔ مرجوعی ثبت شده است؛ این وضعیت به‌تنهایی واریز وجه را تأیید نمی‌کند/))
      .toBeTruthy();
    expect(screen.getByText(/مبلغ ثبت‌شدهٔ مرجوعی/)).toBeTruthy();
    expect(screen.queryByText(/مبلغ واریزشده|وجه واریز شد|وجه برنگشته/)).toBeNull();
  });

  it('loads the linked order and displays its readable number instead of the internal id', async () => {
    getOrderMock.mockResolvedValue(orderDetail('order-1', 'product-1', 'Tea'));
    renderReturns(['/returns?orderId=order-1']);

    expect(await screen.findByText(/وضعیت سفارش/)).toBeTruthy();
    expect(screen.getByText('ORD-100001')).toBeTruthy();
    expect(screen.queryByDisplayValue('order-1')).toBeNull();
    expect(getOrderMock).toHaveBeenCalledWith('order-1', expect.any(AbortSignal));
  });

  it('keeps an ordinary return status and amount label unchanged', async () => {
    listMyReturnsMock.mockResolvedValue({
      items: [returnItem('Inspected', 'بازرسی‌شده')],
      page: 1,
      pageSize: 10,
      totalCount: 1
    });
    renderReturns();

    const returnsList = await screen.findByRole('list');
    expect(returnsList.textContent).toContain('بازرسی‌شده');
    expect(returnsList.textContent).toContain('بازپرداخت');
    expect(screen.queryByText(/واریز وجه را تأیید نمی‌کند/)).toBeNull();
  });

  it('submits only the selected B order line after the late A details response', async () => {
    const pendingA = deferred<OrderDetail>();
    const pendingB = deferred<OrderDetail>();
    getOrderMock.mockImplementation((id) => id === 'order-A' ? pendingA.promise : pendingB.promise);
    renderReturns();

    const orderField = screen.getByLabelText('شناسهٔ سفارش');
    fireEvent.change(orderField, { target: { value: 'order-A' } });
    await waitFor(() => expect(getOrderMock).toHaveBeenCalledTimes(1));
    expect(getOrderMock.mock.calls[0]?.[0]).toBe('order-A');

    fireEvent.change(orderField, { target: { value: 'order-B' } });
    await waitFor(() => expect(getOrderMock).toHaveBeenCalledTimes(2));
    expect(getOrderMock.mock.calls[1]?.[0]).toBe('order-B');

    await act(async () => {
      pendingB.resolve(orderDetail('order-B', 'sku-B', 'محصول B'));
      await pendingB.promise;
    });
    expect(await screen.findByText('محصول B')).toBeTruthy();

    await act(async () => {
      pendingA.resolve(orderDetail('order-A', 'sku-A', 'محصول A'));
      await pendingA.promise;
    });
    expect(screen.getByText('محصول B')).toBeTruthy();
    expect(screen.queryByText('محصول A')).toBeNull();

    fireEvent.change(screen.getByLabelText('مقدار مرجوعی'), { target: { value: '1' } });
    fireEvent.click(screen.getByRole('button', { name: 'ثبت درخواست مرجوعی' }));
    await waitFor(() => expect(createReturnMock).toHaveBeenCalledTimes(1));
    expect(createReturnMock).toHaveBeenCalledWith({
      orderId: 'order-B',
      reason: 'CustomerChangedMind',
      reasonNote: null,
      destination: 'Wallet',
      lines: [{ productId: 'sku-B', quantity: 1 }],
      photoUrls: []
    });
    expect(screen.queryByText('محصول A')).toBeNull();
  });

  it('sends one return request when the submit button is clicked twice while pending', async () => {
    const pendingReturn = deferred<CustomerReturn>();
    getOrderMock.mockResolvedValue(orderDetail('order-B', 'sku-B', 'محصول B'));
    createReturnMock.mockReturnValueOnce(pendingReturn.promise);
    renderReturns();

    fireEvent.change(screen.getByLabelText('شناسهٔ سفارش'), { target: { value: 'order-B' } });
    expect(await screen.findByText('محصول B')).toBeTruthy();
    fireEvent.change(screen.getByLabelText('مقدار مرجوعی'), { target: { value: '1' } });

    const submitButton = screen.getByRole('button', { name: 'ثبت درخواست مرجوعی' });
    fireEvent.click(submitButton);
    await waitFor(() => expect(createReturnMock).toHaveBeenCalledTimes(1));
    fireEvent.click(submitButton);
    expect(createReturnMock).toHaveBeenCalledTimes(1);

    pendingReturn.resolve(returnItem('Requested', 'درخواست ثبت شد'));
    expect(await screen.findByText(/درخواست مرجوعی ثبت شد/)).toBeTruthy();
    expect(createReturnMock).toHaveBeenCalledTimes(1);
    expect(createReturnMock).toHaveBeenCalledWith({
      orderId: 'order-B',
      reason: 'CustomerChangedMind',
      reasonNote: null,
      destination: 'Wallet',
      lines: [{ productId: 'sku-B', quantity: 1 }],
      photoUrls: []
    });
  });

  it('keeps the return reason note after a failed submission so it can be retried unchanged', async () => {
    getOrderMock.mockResolvedValue(orderDetail('order-B', 'sku-B', 'محصول B'));
    createReturnMock
      .mockRejectedValueOnce(new Error('ثبت درخواست ناموفق بود'))
      .mockResolvedValueOnce(returnItem('Requested', 'درخواست ثبت شد'));
    renderReturns();

    fireEvent.change(screen.getByLabelText('شناسهٔ سفارش'), { target: { value: 'order-B' } });
    expect(await screen.findByText('محصول B')).toBeTruthy();
    fireEvent.change(screen.getByLabelText('مقدار مرجوعی'), { target: { value: '1' } });
    fireEvent.change(screen.getByLabelText('توضیح (اختیاری)'), { target: { value: 'بسته هنگام تحویل آسیب دیده بود' } });

    const submitButton = screen.getByRole('button', { name: 'ثبت درخواست مرجوعی' });
    fireEvent.click(submitButton);
    expect(await screen.findByRole('alert')).toBeTruthy();
    expect((screen.getByLabelText('توضیح (اختیاری)') as HTMLInputElement).value).toBe('بسته هنگام تحویل آسیب دیده بود');

    fireEvent.click(submitButton);
    await waitFor(() => expect(createReturnMock).toHaveBeenCalledTimes(2));
    expect(createReturnMock.mock.calls[1]?.[0]).toMatchObject({
      orderId: 'order-B',
      reasonNote: 'بسته هنگام تحویل آسیب دیده بود',
      lines: [{ productId: 'sku-B', quantity: 1 }]
    });
  });
});
