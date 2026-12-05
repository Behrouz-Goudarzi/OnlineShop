import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { getOrderDetail } from '../../api/resources/orders/actions/getOrderDetail';
import { getOrderTimeline } from '../../api/resources/orders/actions/getOrderTimeline';
import { shipOrder } from '../../api/resources/orders/actions/shipOrder';
import { cancelOrderLines } from '../../api/resources/orders/actions/cancelOrderLines';
import { addOrderNote } from '../../api/resources/orders/actions/addOrderNote';
import { listRefunds } from '../../api/resources/payments/actions/listRefunds';
import { createRefund } from '../../api/resources/payments/actions/createRefund';
import { getCancellationReceipt } from '../../api/resources/orders/actions/getCancellationReceipt';
import type { OrderDetail, OrderTimelineEntryItem } from '../../api/resources/orders/types';
import type { RefundItem } from '../../api/resources/payments/types';
import { OrderFulfilmentPanel } from './OrderFulfilmentPanel';

vi.mock('../../api/resources/orders/actions/getOrderDetail', () => ({ getOrderDetail: vi.fn() }));
vi.mock('../../api/resources/orders/actions/getOrderTimeline', () => ({ getOrderTimeline: vi.fn() }));
vi.mock('../../api/resources/orders/actions/shipOrder', () => ({ shipOrder: vi.fn() }));
vi.mock('../../api/resources/orders/actions/cancelOrderLines', () => ({ cancelOrderLines: vi.fn() }));
vi.mock('../../api/resources/orders/actions/shipOrder', () => ({ shipOrder: vi.fn() }));
vi.mock('../../api/resources/orders/actions/cancelOrderLines', () => ({ cancelOrderLines: vi.fn() }));
vi.mock('../../api/resources/orders/actions/addOrderNote', () => ({ addOrderNote: vi.fn() }));
vi.mock('../../api/resources/payments/actions/listRefunds', () => ({ listRefunds: vi.fn() }));
vi.mock('../../api/resources/payments/actions/createRefund', () => ({ createRefund: vi.fn() }));
vi.mock('../../api/resources/orders/actions/getCancellationReceipt', () => ({ getCancellationReceipt: vi.fn() }));

const receiptLookupSession = vi.hoisted(() => ({
  current: {
    status: 'authenticated' as const,
    sessionIdentity: 'session-aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa',
    operatorId: 'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb',
    impersonating: false
  }
}));
vi.mock('../../auth/AuthProvider', () => ({
  useAuth: () => ({ getReceiptLookupSession: () => receiptLookupSession.current })
}));

const detail = (id: string): OrderDetail => ({
  id,
  status: 'Paid',
  statusTitle: 'پرداخت‌شده',
  createdAt: '2026-12-01T10:00:00Z',
  deliveredAt: null,
  total: 200_000,
  shippingFee: 0,
  currency: 'IRR',
  lineCount: 1,
  lines: [{
    id: `line-${id}`,
    productId: `product-${id}`,
    productName: `کالای ${id}`,
    unitPrice: 100_000,
    quantity: 2,
    discountPercent: 0,
    total: 200_000,
    nonReturnable: false,
    shippedQuantity: 0,
    canceledQuantity: 1
  }]
});

const twoLineDetail = (id: string): OrderDetail => ({
  ...detail(id),
  lineCount: 2,
  lines: [
    {
      id: 'line-a', productId: 'product-a', productName: 'کالای A', unitPrice: 100_000,
      quantity: 5, discountPercent: 0, total: 500_000, nonReturnable: false, shippedQuantity: 0, canceledQuantity: 0
    },
    {
      id: 'line-b', productId: 'product-b', productName: 'کالای B', unitPrice: 50_000,
      quantity: 5, discountPercent: 0, total: 250_000, nonReturnable: false, shippedQuantity: 0, canceledQuantity: 0
    }
  ]
});

const refund = (id: string, status: RefundItem['status'], amount: number, currency: string): RefundItem => ({
  id,
  orderId: 'order-a',
  amount,
  currency,
  destination: 'Wallet',
  status,
  reason: 'hidden from this read-only summary',
  createdAt: '2026-12-01T10:00:00Z'
});

function renderPanel(orderId = 'order-a', onChanged = vi.fn()) {
  return render(
    <ToastProvider>
      <OrderFulfilmentPanel orderId={orderId} onChanged={onChanged} />
    </ToastProvider>
  );
}

describe('OrderFulfilmentPanel refund history', () => {
  beforeEach(() => {
    vi.mocked(getOrderDetail).mockImplementation(async (id) => detail(id));
    vi.mocked(getOrderTimeline).mockImplementation(async (id) => ({ orderId: id, entries: [] }));
    vi.mocked(listRefunds).mockResolvedValue([]);
    vi.mocked(shipOrder).mockResolvedValue({
      id: 'order-a', status: 'PartiallyShipped', statusTitle: 'ارسال جزئی',
      partiallyShipped: true, shippedLines: 2, outstandingLines: 1
    });
    vi.mocked(cancelOrderLines).mockResolvedValue({
      id: 'order-a', status: 'PartiallyCanceled', statusTitle: 'لغو جزئی',
      canceledAmount: 0, totalCanceledAmount: 0, restockedLines: 0
    });
    vi.mocked(addOrderNote).mockResolvedValue({
      id: 'note-b', text: 'یادداشت B', author: 'admin', createdAt: '2026-12-01T10:00:00Z'
    });
    vi.mocked(getCancellationReceipt).mockResolvedValue({ kind: 'not_found' });
  });

  afterEach(() => vi.clearAllMocks());

  it('keeps the read-only receipt inquiry separate from cancellation, side effects and order refresh', async () => {
    const user = userEvent.setup();
    const orderId = '11111111-1111-4111-8111-111111111111';
    const onChanged = vi.fn();
    const reference = {
      version: 1,
      apiBaseUrl: 'https://localhost:7126',
      operatorId: 'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb',
      orderId,
      idempotencyKey: '22222222-2222-4222-8222-222222222222',
      expectedOperationId: '33333333-3333-4333-8333-333333333333'
    };
    renderPanel(orderId, onChanged);

    await screen.findByText(`کالای ${orderId}`);
    const referenceField = screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' });
    expect(getCancellationReceipt).not.toHaveBeenCalled();
    fireEvent.change(referenceField, { target: { value: JSON.stringify(reference) } });
    expect(getCancellationReceipt).not.toHaveBeenCalled();

    await user.click(screen.getByRole('button', { name: 'استعلام رسید' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('این پاسخ ثابت نمی‌کند لغو انجام نشده است');
    expect(getCancellationReceipt).toHaveBeenCalledTimes(1);
    expect(getCancellationReceipt).toHaveBeenCalledWith(
      orderId,
      reference.idempotencyKey,
      reference.expectedOperationId,
      expect.any(AbortSignal)
    );
    expect(cancelOrderLines).not.toHaveBeenCalled();
    expect(shipOrder).not.toHaveBeenCalled();
    expect(createRefund).not.toHaveBeenCalled();
    expect(onChanged).not.toHaveBeenCalled();
    expect(getOrderDetail).toHaveBeenCalledTimes(1);
  });

  it('keeps receipt inquiry available when the order cannot be cancelled', async () => {
    const user = userEvent.setup();
    const orderId = '11111111-1111-4111-8111-111111111111';
    vi.mocked(getOrderDetail).mockResolvedValue({ ...detail(orderId), status: 'Cancelled' });
    renderPanel(orderId);

    await screen.findByText(`کالای ${orderId}`);
    expect(screen.getByRole('region', { name: 'استعلام رسید لغو' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'لغو اقلام انتخاب‌شده' })).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'استعلام رسید' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('بررسی دستی لازم است');
    expect(getCancellationReceipt).not.toHaveBeenCalled();
    expect(cancelOrderLines).not.toHaveBeenCalled();
  });

  it('shows only server amount, currency and status for Requested, Succeeded and Failed records', async () => {
    vi.mocked(listRefunds).mockResolvedValue([
      refund('refund-requested', 'Requested', 10_000, 'IRR'),
      refund('refund-succeeded', 'Succeeded', 20_000, 'TOM'),
      refund('refund-failed', 'Failed', 30_000, 'IRR')
    ]);

    renderPanel();

    expect(await screen.findByText('در انتظار')).toBeInTheDocument();
    expect(screen.getByText('انجام‌شده')).toBeInTheDocument();
    expect(screen.getByText('ناموفق')).toBeInTheDocument();
    expect(screen.getByText(/۱۰٬۰۰۰ ریال/)).toBeInTheDocument();
    expect(screen.getByText(/۲۰٬۰۰۰ تومان/)).toBeInTheDocument();
    expect(screen.getByText(/۳۰٬۰۰۰ ریال/)).toBeInTheDocument();
    expect(screen.queryByText(/hidden from this read-only summary/)).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'بازگشت وجه اقلام لغوشده' })).not.toBeInTheDocument();
    expect(createRefund).not.toHaveBeenCalled();
    expect(listRefunds).toHaveBeenCalledWith('order-a', expect.any(AbortSignal));
  });

  it('distinguishes a successful empty response from a failed history read without blocking order actions', async () => {
    vi.mocked(listRefunds).mockResolvedValue([]);
    const emptyView = renderPanel();

    expect(await screen.findByText(/خالی بودن فهرست مجوز ثبت بازپرداخت نیست/)).toBeInTheDocument();
    expect(screen.getByText('کالای order-a')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /ثبت ارسال/ })).toBeInTheDocument();

    emptyView.unmount();
    vi.clearAllMocks();
    vi.mocked(getOrderDetail).mockResolvedValue(detail('order-a'));
    vi.mocked(getOrderTimeline).mockResolvedValue({ orderId: 'order-a', entries: [] });
    vi.mocked(listRefunds).mockRejectedValue(new Error('خطای خواندن سوابق'));
    const view = renderPanel();

    expect(await screen.findByRole('alert')).toHaveTextContent('خطای خواندن سوابق');
    expect(screen.getByText('کالای order-a')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /ثبت ارسال/ })).toBeInTheDocument();
    view.unmount();
  });

  it('never flashes the previous order history while switching orders', async () => {
    let resolveSecond!: (items: RefundItem[]) => void;
    vi.mocked(listRefunds).mockImplementation((id) => id === 'order-a'
      ? Promise.resolve([refund('old-refund', 'Succeeded', 41_000, 'IRR')])
      : new Promise((resolve) => { resolveSecond = resolve; }));

    const view = renderPanel('order-a');
    expect(await screen.findByText(/۴۱٬۰۰۰ ریال/)).toBeInTheDocument();
    expect(await screen.findByText('کالای order-a')).toBeInTheDocument();

    view.rerender(
      <ToastProvider>
        <OrderFulfilmentPanel orderId="order-b" onChanged={vi.fn()} />
      </ToastProvider>
    );

    expect(screen.queryByText(/۴۱٬۰۰۰ ریال/)).not.toBeInTheDocument();
    expect(await screen.findByText('کالای order-b')).toBeInTheDocument();
    const history = screen.getByRole('region', { name: 'سوابق بازپرداخت سفارش' });
    expect(within(history).getByRole('status')).toHaveTextContent('در حال خواندن سوابق بازپرداخت');
    await act(async () => { resolveSecond([]); });
    await waitFor(() => expect(screen.getByText('برای این سفارش سابقهٔ بازپرداختی ثبت نشده است. خالی بودن فهرست مجوز ثبت بازپرداخت نیست.')).toBeInTheDocument());
  });

  it('isolates unsaved form values and errors when switching orders, then submits only the new order note', async () => {
    const user = userEvent.setup();
    const view = renderPanel('order-a');
    await screen.findByText('کالای order-a');
    await user.type(screen.getByRole('textbox', { name: 'یادداشت کارشناس' }), 'یادداشت A');
    await user.type(screen.getByRole('textbox', { name: 'شرکت حمل' }), 'حمل A');
    await user.type(screen.getByRole('textbox', { name: 'کد رهگیری' }), 'track-A');
    await user.type(screen.getByRole('textbox', { name: 'مقدار ارسال کالای order-a' }), '1');
    await user.type(screen.getByRole('textbox', { name: 'مقدار لغو کالای order-a' }), '۰');
    await user.click(screen.getByRole('button', { name: 'لغو اقلام انتخاب‌شده' }));
    expect(screen.getByRole('alert')).toHaveTextContent('بزرگ‌تر از صفر');

    view.rerender(
      <ToastProvider>
        <OrderFulfilmentPanel orderId="order-b" onChanged={vi.fn()} />
      </ToastProvider>
    );
    await screen.findByText('کالای order-b');

    expect(screen.getByRole('textbox', { name: 'یادداشت کارشناس' })).toHaveValue('');
    expect(screen.getByRole('textbox', { name: 'شرکت حمل' })).toHaveValue('');
    expect(screen.getByRole('textbox', { name: 'کد رهگیری' })).toHaveValue('');
    expect(screen.getByRole('textbox', { name: 'مقدار ارسال کالای order-b' })).toHaveValue('');
    expect(screen.getByRole('textbox', { name: 'مقدار لغو کالای order-b' })).toHaveValue('');
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'ثبت یادداشت' })).toBeDisabled();
    expect(shipOrder).not.toHaveBeenCalled();
    expect(cancelOrderLines).not.toHaveBeenCalled();
    expect(addOrderNote).not.toHaveBeenCalled();

    await user.type(screen.getByRole('textbox', { name: 'یادداشت کارشناس' }), 'یادداشت B');
    await user.click(screen.getByRole('button', { name: 'ثبت یادداشت' }));
    await waitFor(() => expect(addOrderNote).toHaveBeenCalledTimes(1));
    expect(addOrderNote).toHaveBeenCalledWith('order-b', 'یادداشت B');
    expect(shipOrder).not.toHaveBeenCalled();
    expect(cancelOrderLines).not.toHaveBeenCalled();
  });

  it('keeps a delayed successful note scoped to order A while order B has its own action in progress', async () => {
    const user = userEvent.setup();
    let resolveA!: (value: { id: string; text: string; author: string; createdAt: string }) => void;
    let resolveB!: (value: { id: string; text: string; author: string; createdAt: string }) => void;
    vi.mocked(addOrderNote).mockImplementation((id, text) => new Promise((resolve) => {
      if (id === 'order-a') resolveA = resolve;
      else resolveB = resolve;
    }));

    const onChangedA = vi.fn();
    const view = renderPanel('order-a', onChangedA);
    await screen.findByText('کالای order-a');
    await user.type(screen.getByRole('textbox', { name: 'یادداشت کارشناس' }), 'یادداشت A');
    await user.click(screen.getByRole('button', { name: 'ثبت یادداشت' }));
    expect(addOrderNote).toHaveBeenCalledTimes(1);
    expect(addOrderNote).toHaveBeenNthCalledWith(1, 'order-a', 'یادداشت A');

    view.rerender(
      <ToastProvider>
        <OrderFulfilmentPanel orderId="order-b" onChanged={vi.fn()} />
      </ToastProvider>
    );
    await screen.findByText('کالای order-b');
    const noteB = screen.getByRole('textbox', { name: 'یادداشت کارشناس' });
    const submitB = screen.getByRole('button', { name: 'ثبت یادداشت' });
    await user.type(noteB, 'یادداشت B');
    await user.click(submitB);
    expect(addOrderNote).toHaveBeenCalledTimes(2);
    expect(addOrderNote).toHaveBeenNthCalledWith(2, 'order-b', 'یادداشت B');

    await act(async () => {
      resolveA({ id: 'note-a', text: 'یادداشت A', author: 'admin', createdAt: '2026-12-01T10:00:00Z' });
    });

    expect(screen.queryByText('یادداشت ثبت شد.')).not.toBeInTheDocument();
    expect(noteB).toHaveValue('یادداشت B');
    expect(submitB).toBeDisabled();
    expect(addOrderNote.mock.calls.filter(([id]) => id === 'order-a')).toHaveLength(1);
    expect(onChangedA).toHaveBeenCalledTimes(1);

    await act(async () => {
      resolveB({ id: 'note-b', text: 'یادداشت B', author: 'admin', createdAt: '2026-12-01T10:00:00Z' });
    });
    expect(await screen.findByText('یادداشت ثبت شد.')).toBeInTheDocument();
  });

  it('keeps a delayed failed note for order A out of order B form errors and preserves B draft', async () => {
    const user = userEvent.setup();
    let rejectA!: (cause: Error) => void;
    vi.mocked(addOrderNote).mockImplementation((id) => id === 'order-a'
      ? new Promise((_resolve, reject) => { rejectA = reject; })
      : Promise.resolve({ id: 'note-b', text: 'یادداشت B', author: 'admin', createdAt: '2026-12-01T10:00:00Z' }));

    const view = renderPanel('order-a');
    await screen.findByText('کالای order-a');
    await user.type(screen.getByRole('textbox', { name: 'یادداشت کارشناس' }), 'یادداشت A');
    await user.click(screen.getByRole('button', { name: 'ثبت یادداشت' }));
    expect(addOrderNote).toHaveBeenCalledTimes(1);
    expect(addOrderNote).toHaveBeenCalledWith('order-a', 'یادداشت A');

    view.rerender(
      <ToastProvider>
        <OrderFulfilmentPanel orderId="order-b" onChanged={vi.fn()} />
      </ToastProvider>
    );
    await screen.findByText('کالای order-b');
    const noteB = screen.getByRole('textbox', { name: 'یادداشت کارشناس' });
    await user.type(noteB, 'پیش‌نویس B');

    await act(async () => { rejectA(new Error('خطای ثبت یادداشت A')); });

    expect(screen.queryByText('خطای ثبت یادداشت A')).not.toBeInTheDocument();
    expect(noteB).toHaveValue('پیش‌نویس B');
    expect(addOrderNote.mock.calls.filter(([id]) => id === 'order-a')).toHaveLength(1);
  });

  it('keeps order B detail and timeline when delayed successful reads for A finish after switching', async () => {
    let resolveA!: (value: OrderDetail) => void;
    let resolveTimelineA!: (value: { orderId: string; entries: OrderTimelineEntryItem[] }) => void;
    vi.mocked(getOrderDetail).mockImplementation((id) => id === 'order-a'
      ? new Promise<OrderDetail>((resolve) => { resolveA = resolve; })
      : Promise.resolve(detail(id)));
    vi.mocked(getOrderTimeline).mockImplementation((id) => id === 'order-a'
      ? new Promise((resolve) => { resolveTimelineA = resolve; })
      : Promise.resolve({ orderId: id, entries: [{
          id: 'timeline-b', kind: 'Note', actor: 'admin', note: 'رویداد تاریخچهٔ B', occurredAt: '2026-12-01T10:00:00Z'
        }] }));

    const view = renderPanel('order-a');
    view.rerender(
      <ToastProvider>
        <OrderFulfilmentPanel orderId="order-b" onChanged={vi.fn()} />
      </ToastProvider>
    );
    expect(await screen.findByText('کالای order-b')).toBeInTheDocument();
    expect(await screen.findByText(/رویداد تاریخچهٔ B/)).toBeInTheDocument();

    await act(async () => {
      resolveA(detail('order-a'));
      resolveTimelineA({ orderId: 'order-a', entries: [{
        id: 'timeline-a', kind: 'Note', actor: 'admin', note: 'رویداد تاریخچهٔ A', occurredAt: '2026-12-01T10:00:00Z'
      }] });
    });

    expect(screen.getByText('کالای order-b')).toBeInTheDocument();
    expect(screen.getByText(/رویداد تاریخچهٔ B/)).toBeInTheDocument();
    expect(screen.queryByText('کالای order-a')).not.toBeInTheDocument();
    expect(screen.queryByText(/رویداد تاریخچهٔ A/)).not.toBeInTheDocument();
  });

  it('ignores a delayed failed read for A after order B has loaded', async () => {
    let rejectA!: (cause: Error) => void;
    vi.mocked(getOrderDetail).mockImplementation((id) => id === 'order-a'
      ? new Promise<OrderDetail>((_resolve, reject) => { rejectA = reject; })
      : Promise.resolve(detail(id)));

    const view = renderPanel('order-a');
    view.rerender(
      <ToastProvider>
        <OrderFulfilmentPanel orderId="order-b" onChanged={vi.fn()} />
      </ToastProvider>
    );
    expect(await screen.findByText('کالای order-b')).toBeInTheDocument();

    await act(async () => { rejectA(new Error('خطای دیررس سفارش A')); });

    expect(screen.getByText('کالای order-b')).toBeInTheDocument();
    expect(screen.queryByText('خطای دیررس سفارش A')).not.toBeInTheDocument();
  });

  it('ships every selected row with Persian and Latin digits', async () => {
    const user = userEvent.setup();
    vi.mocked(getOrderDetail).mockResolvedValue(twoLineDetail('order-a'));
    renderPanel();

    await screen.findByText('کالای B');
    await user.type(screen.getByRole('textbox', { name: 'مقدار ارسال کالای A' }), '۲');
    await user.type(screen.getByRole('textbox', { name: 'مقدار ارسال کالای B' }), '1');
    await user.click(screen.getByRole('button', { name: 'ثبت ارسال' }));

    await waitFor(() => expect(shipOrder).toHaveBeenCalledTimes(1));
    expect(shipOrder).toHaveBeenCalledWith('order-a', [
      { orderLineId: 'line-a', quantity: 2 },
      { orderLineId: 'line-b', quantity: 1 }
    ], null, null);
    expect(cancelOrderLines).not.toHaveBeenCalled();
  });

  it('reports no remaining quantity from the server when the only open line is fully shipped', async () => {
    const user = userEvent.setup();
    const order = twoLineDetail('order-a');
    order.lines[0].canceledQuantity = order.lines[0].quantity;
    order.lines[1].quantity = 4;
    order.lines[1].shippedQuantity = 2;
    vi.mocked(getOrderDetail).mockResolvedValue(order);
    vi.mocked(shipOrder).mockResolvedValue({
      id: 'order-a', status: 'Shipped', statusTitle: 'ارسال‌شده',
      partiallyShipped: false, shippedLines: 1, outstandingLines: 0
    });
    renderPanel();

    await screen.findByText('کالای B');
    await user.type(screen.getByRole('textbox', { name: 'مقدار ارسال کالای B' }), '2');
    await user.click(screen.getByRole('button', { name: 'ثبت ارسال' }));

    await waitFor(() => expect(shipOrder).toHaveBeenCalledTimes(1));
    expect(shipOrder).toHaveBeenCalledWith('order-a', [{ orderLineId: 'line-b', quantity: 2 }], null, null);
    expect(cancelOrderLines).not.toHaveBeenCalled();
    expect(await screen.findByText('ارسال ثبت شد. از این سفارش مقداری برای ارسال باقی نمانده است.')).toBeInTheDocument();
  });

  it('reports the server outstanding quantity for a partial shipment', async () => {
    const user = userEvent.setup();
    vi.mocked(getOrderDetail).mockResolvedValue(twoLineDetail('order-a'));
    vi.mocked(shipOrder).mockResolvedValue({
      id: 'order-a', status: 'PartiallyShipped', statusTitle: 'ارسال جزئی',
      partiallyShipped: true, shippedLines: 1, outstandingLines: 1.5
    });
    renderPanel();

    await screen.findByText('کالای B');
    await user.type(screen.getByRole('textbox', { name: 'مقدار ارسال کالای B' }), '3.5');
    await user.click(screen.getByRole('button', { name: 'ثبت ارسال' }));

    await waitFor(() => expect(shipOrder).toHaveBeenCalledTimes(1));
    expect(shipOrder).toHaveBeenCalledWith('order-a', [{ orderLineId: 'line-b', quantity: 3.5 }], null, null);
    expect(await screen.findByText('ارسال جزئی ثبت شد؛ ۱٫۵ واحد از سفارش برای ارسال باقی مانده است.')).toBeInTheDocument();
  });

  it('does not announce shipment success when the action rejects', async () => {
    const user = userEvent.setup();
    vi.mocked(getOrderDetail).mockResolvedValue(twoLineDetail('order-a'));
    vi.mocked(shipOrder).mockRejectedValue(new Error('ارسال از سمت سرور رد شد.'));
    renderPanel();

    await screen.findByText('کالای B');
    await user.type(screen.getByRole('textbox', { name: 'مقدار ارسال کالای B' }), '1');
    await user.click(screen.getByRole('button', { name: 'ثبت ارسال' }));

    await waitFor(() => expect(shipOrder).toHaveBeenCalledTimes(1));
    expect(await screen.findByRole('alert')).toHaveTextContent('ارسال از سمت سرور رد شد.');
    expect(screen.queryByText(/ارسال ثبت شد|ارسال جزئی ثبت شد/)).not.toBeInTheDocument();
    expect(cancelOrderLines).not.toHaveBeenCalled();
  });

  it('cancels every selected row with Persian and Latin digits', async () => {
    const user = userEvent.setup();
    vi.mocked(getOrderDetail).mockResolvedValue(twoLineDetail('order-a'));
    renderPanel();

    await screen.findByText('کالای B');
    await user.type(screen.getByRole('textbox', { name: 'مقدار لغو کالای A' }), '۲');
    await user.type(screen.getByRole('textbox', { name: 'مقدار لغو کالای B' }), '1');
    await user.click(screen.getByRole('button', { name: 'لغو اقلام انتخاب‌شده' }));

    await waitFor(() => expect(cancelOrderLines).toHaveBeenCalledTimes(1));
    expect(cancelOrderLines).toHaveBeenCalledWith('order-a', [
      { orderLineId: 'line-a', quantity: 2 },
      { orderLineId: 'line-b', quantity: 1 }
    ]);
    expect(shipOrder).not.toHaveBeenCalled();
  });

  it('blocks the full shipment when one selected quantity is unreadable, preserves values and allows correction', async () => {
    const user = userEvent.setup();
    vi.mocked(getOrderDetail).mockResolvedValue(twoLineDetail('order-a'));
    renderPanel();
    await screen.findByText('کالای B');
    const lineA = screen.getByRole('textbox', { name: 'مقدار ارسال کالای A' });
    const lineB = screen.getByRole('textbox', { name: 'مقدار ارسال کالای B' });
    await user.type(lineA, '2');
    await user.type(lineB, '۱ ۲');
    await user.click(screen.getByRole('button', { name: 'ثبت ارسال' }));

    expect(shipOrder).not.toHaveBeenCalled();
    expect(cancelOrderLines).not.toHaveBeenCalled();
    expect(screen.getByRole('alert')).toHaveTextContent('کالای B');
    expect(lineA).toHaveValue('2');
    expect(lineB).toHaveValue('۱ ۲');
    expect(screen.queryByText('همهٔ اقلام ارسال شدند.')).not.toBeInTheDocument();

    await user.clear(lineB);
    await user.type(lineB, '1');
    await user.click(screen.getByRole('button', { name: 'ثبت ارسال' }));
    await waitFor(() => expect(shipOrder).toHaveBeenCalledTimes(1));
    expect(shipOrder).toHaveBeenCalledWith('order-a', [
      { orderLineId: 'line-a', quantity: 2 },
      { orderLineId: 'line-b', quantity: 1 }
    ], null, null);
    expect(await screen.findByText('ارسال جزئی ثبت شد؛ ۱ واحد از سفارش برای ارسال باقی مانده است.')).toBeInTheDocument();
  });

  it('blocks the full cancellation when one selected quantity is unreadable, preserves values and allows correction', async () => {
    const user = userEvent.setup();
    vi.mocked(getOrderDetail).mockResolvedValue(twoLineDetail('order-a'));
    renderPanel();
    await screen.findByText('کالای B');
    const lineA = screen.getByRole('textbox', { name: 'مقدار لغو کالای A' });
    const lineB = screen.getByRole('textbox', { name: 'مقدار لغو کالای B' });
    await user.type(lineA, '2');
    await user.type(lineB, 'ناخوانا');
    await user.click(screen.getByRole('button', { name: 'لغو اقلام انتخاب‌شده' }));

    expect(cancelOrderLines).not.toHaveBeenCalled();
    expect(shipOrder).not.toHaveBeenCalled();
    expect(screen.getByRole('alert')).toHaveTextContent('کالای B');
    expect(lineA).toHaveValue('2');
    expect(lineB).toHaveValue('ناخوانا');
    expect(screen.queryByText(/لغو ثبت شد/)).not.toBeInTheDocument();

    await user.clear(lineB);
    await user.type(lineB, '1');
    await user.click(screen.getByRole('button', { name: 'لغو اقلام انتخاب‌شده' }));
    await waitFor(() => expect(cancelOrderLines).toHaveBeenCalledTimes(1));
    expect(cancelOrderLines).toHaveBeenCalledWith('order-a', [
      { orderLineId: 'line-a', quantity: 2 },
      { orderLineId: 'line-b', quantity: 1 }
    ]);
    expect(screen.getByText(/لغو ثبت شد\. مبلغ اقلام لغوشده در این عملیات/, { selector: 'p' })).toBeInTheDocument();
  });

  it.each([0, 1, 2])('reports accepted cancellation separately from %i new inventory movements and keeps the result scoped to its order', async (restockedLines) => {
    const user = userEvent.setup();
    vi.mocked(getOrderDetail).mockImplementation(async (id) => twoLineDetail(id));
    vi.mocked(cancelOrderLines).mockResolvedValue({
      id: 'order-a', status: 'PartiallyCanceled', statusTitle: 'لغو جزئی',
      canceledAmount: 12_345, totalCanceledAmount: 45_678, restockedLines
    });
    const view = renderPanel('order-a');

    await screen.findByText('کالای B');
    await user.type(screen.getByRole('textbox', { name: 'مقدار لغو کالای A' }), '1.5');
    await user.type(screen.getByRole('textbox', { name: 'مقدار لغو کالای B' }), '2.25');
    await user.click(screen.getByRole('button', { name: 'لغو اقلام انتخاب‌شده' }));

    await waitFor(() => expect(cancelOrderLines).toHaveBeenCalledTimes(1));
    expect(cancelOrderLines).toHaveBeenCalledWith('order-a', [
      { orderLineId: 'line-a', quantity: 1.5 },
      { orderLineId: 'line-b', quantity: 2.25 }
    ]);
    expect(shipOrder).not.toHaveBeenCalled();
    await waitFor(() => expect(getOrderDetail).toHaveBeenCalledTimes(2));

    const message = screen.getByText(/لغو ثبت شد\. مبلغ اقلام لغوشده در این عملیات: ۱۲٬۳۴۵ ریال\./, { selector: 'p' });
    expect(message).toHaveTextContent(`انبار برای ${['۰', '۱', '۲'][restockedLines]} از ۲ قلم، گردش جدید گزارش کرد.`);
    expect(message).not.toHaveTextContent('آمادهٔ بازگشت');
    expect(message).toHaveAttribute('role', restockedLines < 2 ? 'alert' : 'status');
    if (restockedLines < 2) {
      expect(message).toHaveTextContent('نتیجهٔ ثبت در انبار کامل نیست و نیازمند بررسی است.');
    } else {
      expect(message).not.toHaveTextContent('نیازمند بررسی');
    }

    if (restockedLines === 1) {
      view.rerender(
        <ToastProvider>
          <OrderFulfilmentPanel orderId="order-b" onChanged={vi.fn()} />
        </ToastProvider>
      );
      expect(screen.queryByText(/مبلغ اقلام لغوشده در این عملیات/, { selector: 'p' })).not.toBeInTheDocument();
      await waitFor(() => expect(getOrderDetail).toHaveBeenLastCalledWith('order-b', expect.any(AbortSignal)));
    }
  });

  it('keeps an empty row unselected and parses Arabic digits', async () => {
    const user = userEvent.setup();
    vi.mocked(getOrderDetail).mockResolvedValue(twoLineDetail('order-a'));
    renderPanel();

    await screen.findByText('کالای B');
    await user.type(screen.getByRole('textbox', { name: 'مقدار ارسال کالای B' }), '٢');
    await user.click(screen.getByRole('button', { name: 'ثبت ارسال' }));

    await waitFor(() => expect(shipOrder).toHaveBeenCalledTimes(1));
    expect(shipOrder).toHaveBeenCalledWith('order-a', [{ orderLineId: 'line-b', quantity: 2 }], null, null);
    expect(cancelOrderLines).not.toHaveBeenCalled();
  });

  it('treats Persian and Latin decimal separators as the same quantity', async () => {
    const user = userEvent.setup();
    vi.mocked(getOrderDetail).mockResolvedValue(twoLineDetail('order-a'));
    renderPanel();

    await screen.findByText('کالای B');
    await user.type(screen.getByRole('textbox', { name: 'مقدار ارسال کالای A' }), '۱٫۵');
    await user.type(screen.getByRole('textbox', { name: 'مقدار ارسال کالای B' }), '1.5');
    await user.click(screen.getByRole('button', { name: 'ثبت ارسال' }));

    await waitFor(() => expect(shipOrder).toHaveBeenCalledTimes(1));
    expect(shipOrder).toHaveBeenCalledWith('order-a', [
      { orderLineId: 'line-a', quantity: 1.5 },
      { orderLineId: 'line-b', quantity: 1.5 }
    ], null, null);
  });

  it.each(['1,234.5', '۱٬۲۳۴٫۵'])('accepts correctly grouped thousands in %s', async (value) => {
    const user = userEvent.setup();
    const largeOrder = twoLineDetail('order-a');
    largeOrder.lines[0].quantity = 2_000;
    vi.mocked(getOrderDetail).mockResolvedValue(largeOrder);
    renderPanel();

    await screen.findByText('کالای B');
    await user.type(screen.getByRole('textbox', { name: 'مقدار ارسال کالای A' }), value);
    await user.click(screen.getByRole('button', { name: 'ثبت ارسال' }));

    await waitFor(() => expect(shipOrder).toHaveBeenCalledTimes(1));
    expect(shipOrder).toHaveBeenCalledWith('order-a', [{ orderLineId: 'line-a', quantity: 1_234.5 }], null, null);
  });

  it.each([
    ['zero', '۰', 'بزرگ‌تر از صفر'],
    ['above remaining quantity', '6', 'ماندهٔ نمایش‌داده‌شده'],
    ['ambiguous whitespace', '۱ ۲', 'قابل خواندن']
  ])('rejects %s values for shipment without sending either command', async (_label, badValue, reason) => {
    const user = userEvent.setup();
    vi.mocked(getOrderDetail).mockResolvedValue(twoLineDetail('order-a'));
    renderPanel();
    await screen.findByText('کالای B');
    await user.type(screen.getByRole('textbox', { name: 'مقدار ارسال کالای A' }), '1');
    const invalid = screen.getByRole('textbox', { name: 'مقدار ارسال کالای B' });
    await user.type(invalid, badValue);
    await user.click(screen.getByRole('button', { name: 'ثبت ارسال' }));

    expect(shipOrder).not.toHaveBeenCalled();
    expect(cancelOrderLines).not.toHaveBeenCalled();
    expect(screen.getByRole('alert')).toHaveTextContent('کالای B');
    expect(screen.getByRole('alert')).toHaveTextContent(reason);
    expect(invalid).toHaveValue(badValue);
    expect(screen.queryByText('همهٔ اقلام ارسال شدند.')).not.toBeInTheDocument();
  });

  it.each([
    ['zero', '۰', 'بزرگ‌تر از صفر'],
    ['above remaining quantity', '6', 'ماندهٔ نمایش‌داده‌شده'],
    ['ambiguous whitespace', '۱ ۲', 'قابل خواندن']
  ])('rejects %s values for cancellation without sending either command', async (_label, badValue, reason) => {
    const user = userEvent.setup();
    vi.mocked(getOrderDetail).mockResolvedValue(twoLineDetail('order-a'));
    renderPanel();
    await screen.findByText('کالای B');
    await user.type(screen.getByRole('textbox', { name: 'مقدار لغو کالای A' }), '1');
    const invalid = screen.getByRole('textbox', { name: 'مقدار لغو کالای B' });
    await user.type(invalid, badValue);
    await user.click(screen.getByRole('button', { name: 'لغو اقلام انتخاب‌شده' }));

    expect(cancelOrderLines).not.toHaveBeenCalled();
    expect(shipOrder).not.toHaveBeenCalled();
    expect(screen.getByRole('alert')).toHaveTextContent('کالای B');
    expect(screen.getByRole('alert')).toHaveTextContent(reason);
    expect(invalid).toHaveValue(badValue);
    expect(screen.queryByText(/لغو ثبت شد/)).not.toBeInTheDocument();
  });
});
