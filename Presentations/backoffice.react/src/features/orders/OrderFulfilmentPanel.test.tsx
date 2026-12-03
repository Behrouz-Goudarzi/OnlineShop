import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { act, render, screen, waitFor, within } from '@testing-library/react';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { getOrderDetail } from '../../api/resources/orders/actions/getOrderDetail';
import { getOrderTimeline } from '../../api/resources/orders/actions/getOrderTimeline';
import { listRefunds } from '../../api/resources/payments/actions/listRefunds';
import { createRefund } from '../../api/resources/payments/actions/createRefund';
import type { OrderDetail } from '../../api/resources/orders/types';
import type { RefundItem } from '../../api/resources/payments/types';
import { OrderFulfilmentPanel } from './OrderFulfilmentPanel';

vi.mock('../../api/resources/orders/actions/getOrderDetail', () => ({ getOrderDetail: vi.fn() }));
vi.mock('../../api/resources/orders/actions/getOrderTimeline', () => ({ getOrderTimeline: vi.fn() }));
vi.mock('../../api/resources/orders/actions/shipOrder', () => ({ shipOrder: vi.fn() }));
vi.mock('../../api/resources/orders/actions/cancelOrderLines', () => ({ cancelOrderLines: vi.fn() }));
vi.mock('../../api/resources/orders/actions/addOrderNote', () => ({ addOrderNote: vi.fn() }));
vi.mock('../../api/resources/payments/actions/listRefunds', () => ({ listRefunds: vi.fn() }));
vi.mock('../../api/resources/payments/actions/createRefund', () => ({ createRefund: vi.fn() }));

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

function renderPanel(orderId = 'order-a') {
  return render(
    <ToastProvider>
      <OrderFulfilmentPanel orderId={orderId} onChanged={vi.fn()} />
    </ToastProvider>
  );
}

describe('OrderFulfilmentPanel refund history', () => {
  beforeEach(() => {
    vi.mocked(getOrderDetail).mockImplementation(async (id) => detail(id));
    vi.mocked(getOrderTimeline).mockImplementation(async (id) => ({ orderId: id, entries: [] }));
    vi.mocked(listRefunds).mockResolvedValue([]);
  });

  afterEach(() => vi.clearAllMocks());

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
});
