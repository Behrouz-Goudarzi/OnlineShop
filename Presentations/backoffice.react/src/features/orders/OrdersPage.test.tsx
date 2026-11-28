import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { listOrders } from '../../api/resources/orders/actions/listOrders';
import { listSlaQueue } from '../../api/resources/orders/actions/listSlaQueue';
import { getOrderDetail } from '../../api/resources/orders/actions/getOrderDetail';
import { getOrderTimeline } from '../../api/resources/orders/actions/getOrderTimeline';
import { createOrder } from '../../api/resources/orders/actions/createOrder';
import { changeOrderStatus } from '../../api/resources/orders/actions/changeOrderStatus';
import { listPaymentChannels } from '../../api/resources/payments/actions/listPaymentChannels';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import type { OrderListItem } from '../../api/resources/orders/types';
import type { CatalogProductListItem } from '../../api/resources/catalog/types';
import { OrdersPage } from './OrdersPage';

vi.mock('../../api/resources/orders/actions/listOrders', () => ({ listOrders: vi.fn() }));
vi.mock('../../api/resources/orders/actions/listSlaQueue', () => ({ listSlaQueue: vi.fn() }));
vi.mock('../../api/resources/orders/actions/getOrderDetail', () => ({ getOrderDetail: vi.fn() }));
vi.mock('../../api/resources/orders/actions/getOrderTimeline', () => ({ getOrderTimeline: vi.fn() }));
vi.mock('../../api/resources/orders/actions/createOrder', () => ({ createOrder: vi.fn() }));
vi.mock('../../api/resources/orders/actions/changeOrderStatus', () => ({ changeOrderStatus: vi.fn() }));
vi.mock('../../api/resources/payments/actions/listPaymentChannels', () => ({ listPaymentChannels: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));

const listOrdersMock = vi.mocked(listOrders);
const listSlaQueueMock = vi.mocked(listSlaQueue);
const getOrderDetailMock = vi.mocked(getOrderDetail);
const getOrderTimelineMock = vi.mocked(getOrderTimeline);
const createOrderMock = vi.mocked(createOrder);
const changeOrderStatusMock = vi.mocked(changeOrderStatus);
const listPaymentChannelsMock = vi.mocked(listPaymentChannels);
const listProductsMock = vi.mocked(listProducts);

const order: OrderListItem = {
  id: '11111111-1111-1111-1111-111111111111',
  customerName: 'مشتری آزمایشی',
  createdAt: '2026-11-01T10:00:00Z',
  status: 'PendingPayment',
  total: 250000,
  lineCount: 2,
  paymentChannelId: null,
  shippingMethodId: null,
  shippingZoneId: null,
  deliverySlotId: null,
  shippingFee: 0,
  currency: 'TOM'
};

const product: CatalogProductListItem = {
  id: '22222222-2222-2222-2222-222222222222',
  name: 'کالای آزمایشی',
  categoryId: '33333333-3333-3333-3333-333333333333',
  unit: 'Gram',
  price: 120000,
  currency: 'TOM',
  imageUrl: '',
  description: '',
  available: true,
  salesUnit: 'Gram',
  salesUnitTitle: 'گرم',
  pricePerUnit: 120000,
  minimumOrderQuantity: 250,
  orderIncrement: 250,
  status: 'Published',
  statusTitle: 'منتشرشده',
  stockQuantity: 5000
};

function renderOrders() {
  return render(
    <MemoryRouter>
      <ToastProvider>
        <OrdersPage />
      </ToastProvider>
    </MemoryRouter>
  );
}

describe('OrdersPage', () => {
  beforeEach(() => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    listOrdersMock.mockResolvedValue({ items: [order], page: 1, pageSize: 20, totalCount: 1 });
    listSlaQueueMock.mockResolvedValue({ slaHours: 48, count: 0, items: [] });
    getOrderDetailMock.mockResolvedValue({
      id: order.id,
      status: order.status,
      statusTitle: 'در انتظار پرداخت',
      createdAt: order.createdAt,
      deliveredAt: null,
      total: order.total,
      shippingFee: order.shippingFee,
      currency: order.currency,
      lineCount: 1,
      lines: [{
        id: '44444444-4444-4444-4444-444444444444',
        productId: product.id,
        productName: product.name,
        unitPrice: 120000,
        quantity: 2,
        discountPercent: 0,
        total: 240000,
        nonReturnable: false,
        shippedQuantity: 0,
        canceledQuantity: 0
      }]
    });
    getOrderTimelineMock.mockResolvedValue({ orderId: order.id, entries: [] });
    listPaymentChannelsMock.mockResolvedValue([]);
    listProductsMock.mockResolvedValue({ items: [product], page: 1, pageSize: 20, totalCount: 1 });
  });

  afterEach(() => {
    vi.restoreAllMocks();
    vi.clearAllMocks();
  });

  it('keeps the current status and shows the server message when a status change fails', async () => {
    const user = userEvent.setup();
    changeOrderStatusMock.mockRejectedValue(new Error('گذار وضعیت در دامنه مجاز نیست.'));

    renderOrders();
    await screen.findByText('مشتری آزمایشی');

    await user.click(screen.getByRole('button', { name: 'جزئیات و وضعیت' }));
    const dialog = await screen.findByRole('dialog');
    await user.click(within(dialog).getByRole('button', { name: 'ثبت وضعیت' }));

    expect(await within(dialog).findByRole('alert')).toHaveTextContent('گذار وضعیت در دامنه مجاز نیست.');
    expect(changeOrderStatusMock).toHaveBeenCalledWith(order.id, 'Paid');
    expect(within(dialog).getAllByText('در انتظار پرداخت').length).toBeGreaterThan(0);
  });

  it('submits a new order only once while the request is in flight', async () => {
    const user = userEvent.setup();
    listOrdersMock.mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0 });
    createOrderMock.mockImplementation(() => new Promise<never>(() => undefined));

    renderOrders();
    await screen.findByText('سفارشی ثبت نشده است');

    await user.click(screen.getByRole('button', { name: 'سفارش تازه' }));
    const dialog = await screen.findByRole('dialog');
    await user.type(within(dialog).getByLabelText('نام مشتری'), 'خریدار حضوری');
    await waitFor(() => expect(within(dialog).getByRole('option', { name: 'کالای آزمایشی' })).toBeInTheDocument());
    const quantityInput = within(dialog).getByLabelText('مقدار');
    await user.clear(quantityInput);
    await user.type(quantityInput, '250');
    await user.click(within(dialog).getByRole('button', { name: 'افزودن' }));

    const form = within(dialog).getByRole('form', { name: 'ثبت سفارش تازه' });
    fireEvent.submit(form);
    fireEvent.submit(form);

    expect(createOrderMock).toHaveBeenCalledTimes(1);
    expect(createOrderMock.mock.calls[0]?.[0]).toMatchObject({
      customerName: 'خریدار حضوری',
      lines: [{ productId: product.id, quantity: 250 }]
    });
    expect(createOrderMock.mock.calls[0]?.[1]).toMatch(/^[0-9a-f-]{8,}$/);
  });
});
