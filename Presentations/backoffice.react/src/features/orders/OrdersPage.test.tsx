import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { listOrders } from '../../api/resources/orders/actions/listOrders';
import { listSlaQueue } from '../../api/resources/orders/actions/listSlaQueue';
import { getOrderDetail } from '../../api/resources/orders/actions/getOrderDetail';
import { getOrderTimeline } from '../../api/resources/orders/actions/getOrderTimeline';
import { createOrder } from '../../api/resources/orders/actions/createOrder';
import { changeOrderStatus } from '../../api/resources/orders/actions/changeOrderStatus';
import { addOrderNote } from '../../api/resources/orders/actions/addOrderNote';
import { listInvoices } from '../../api/resources/accounting/actions/listInvoices';
import { downloadInvoicePdf } from '../../api/resources/accounting/actions/downloadInvoicePdf';
import { listPaymentChannels } from '../../api/resources/payments/actions/listPaymentChannels';
import { listRefunds } from '../../api/resources/payments/actions/listRefunds';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import type { OrderListItem, OrderPage } from '../../api/resources/orders/types';
import type { CatalogProductListItem, CatalogProductPage } from '../../api/resources/catalog/types';
import type { InvoiceListRow } from '../../api/resources/accounting/types';
import { nextOrderStatuses } from '../../lib/orderStatus';
import { OrdersPage } from './OrdersPage';

vi.mock('../../api/resources/orders/actions/listOrders', () => ({ listOrders: vi.fn() }));
vi.mock('../../api/resources/orders/actions/listSlaQueue', () => ({ listSlaQueue: vi.fn() }));
vi.mock('../../api/resources/orders/actions/getOrderDetail', () => ({ getOrderDetail: vi.fn() }));
vi.mock('../../api/resources/orders/actions/getOrderTimeline', () => ({ getOrderTimeline: vi.fn() }));
vi.mock('../../api/resources/orders/actions/createOrder', () => ({ createOrder: vi.fn() }));
vi.mock('../../api/resources/orders/actions/changeOrderStatus', () => ({ changeOrderStatus: vi.fn() }));
vi.mock('../../api/resources/orders/actions/addOrderNote', () => ({ addOrderNote: vi.fn() }));
vi.mock('../../api/resources/accounting/actions/listInvoices', () => ({ listInvoices: vi.fn() }));
vi.mock('../../api/resources/accounting/actions/downloadInvoicePdf', () => ({ downloadInvoicePdf: vi.fn() }));
vi.mock('../../api/resources/payments/actions/listPaymentChannels', () => ({ listPaymentChannels: vi.fn() }));
vi.mock('../../api/resources/payments/actions/listRefunds', () => ({ listRefunds: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));

const listOrdersMock = vi.mocked(listOrders);
const listSlaQueueMock = vi.mocked(listSlaQueue);
const getOrderDetailMock = vi.mocked(getOrderDetail);
const getOrderTimelineMock = vi.mocked(getOrderTimeline);
const createOrderMock = vi.mocked(createOrder);
const changeOrderStatusMock = vi.mocked(changeOrderStatus);
const addOrderNoteMock = vi.mocked(addOrderNote);
const listInvoicesMock = vi.mocked(listInvoices);
const downloadInvoicePdfMock = vi.mocked(downloadInvoicePdf);
const listPaymentChannelsMock = vi.mocked(listPaymentChannels);
const listRefundsMock = vi.mocked(listRefunds);
const listProductsMock = vi.mocked(listProducts);

const order: OrderListItem = {
  id: '11111111-1111-1111-1111-111111111111',
  orderNumber: 'ORD-100001',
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

function renderOrders(initialEntry = '/') {
  return render(
    <MemoryRouter initialEntries={[initialEntry]}>
      <ToastProvider>
        <OrdersPage />
      </ToastProvider>
    </MemoryRouter>
  );
}

function RouterLocation() {
  const { pathname, search } = useLocation();
  return <output data-testid="router-location">{pathname}{search}</output>;
}

function renderOrdersWithLocation(initialEntry: string) {
  return render(
    <MemoryRouter initialEntries={[initialEntry]}>
      <ToastProvider>
        <OrdersPage />
        <RouterLocation />
      </ToastProvider>
    </MemoryRouter>
  );
}

describe('OrdersPage', () => {
  beforeEach(() => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    listOrdersMock.mockResolvedValue({ items: [order], page: 1, pageSize: 20, totalCount: 1 });
    listSlaQueueMock.mockResolvedValue({ slaHours: 48, count: 0, items: [] });
    listRefundsMock.mockResolvedValue([]);
    listInvoicesMock.mockResolvedValue([]);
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

  it('shows and searches orders by the same customer-facing business number', async () => {
    const user = userEvent.setup();
    renderOrders();
    expect(await screen.findByText('ORD-100001')).toBeInTheDocument();
    await user.type(screen.getByRole('textbox', { name: 'جست‌وجوی سفارش' }), 'ORD-100001');
    await waitFor(() => expect(listOrdersMock).toHaveBeenLastCalledWith(
      { page: 1, pageSize: 20, q: 'ORD-100001' }, expect.any(AbortSignal)));
  });

  it('keeps the current status and shows the server message when a status change fails', async () => {
    const user = userEvent.setup();
    changeOrderStatusMock.mockRejectedValue(new Error('گذار وضعیت در دامنه مجاز نیست.'));

    renderOrders();
    await screen.findByText('مشتری آزمایشی');

    await user.click(screen.getByRole('button', { name: 'جزئیات و وضعیت' }));
    const dialog = await screen.findByRole('dialog');
    expect(within(dialog).getByText('ORD-100001')).toBeInTheDocument();
    await user.click(within(dialog).getByRole('button', { name: 'ثبت وضعیت' }));

    expect(await within(dialog).findByRole('alert')).toHaveTextContent('گذار وضعیت در دامنه مجاز نیست.');
    expect(changeOrderStatusMock).toHaveBeenCalledWith(order.id, 'Paid');
    expect(within(dialog).getAllByText('در انتظار پرداخت').length).toBeGreaterThan(0);
  });

  it('shows the empty invoice message for an open order with no invoice', async () => {
    const user = userEvent.setup();
    listInvoicesMock.mockResolvedValue([]);
    renderOrders();
    await screen.findByText('مشتری آزمایشی');
    await user.click(screen.getByRole('button', { name: 'جزئیات و وضعیت' }));
    const dialog = await screen.findByRole('dialog');
    expect(await within(dialog).findByText('برای این سفارش فاکتور صادر نشده است.')).toBeInTheDocument();
  });

  it('lets an operator retry a failed invoice read without losing usable order details', async () => {
    const user = userEvent.setup();
    const invoice: InvoiceListRow = {
      id: 'invoice-1', number: 'INV-1', fiscalYear: 2026, orderId: order.id,
      customerName: order.customerName, total: order.total, currency: order.currency, issuedAt: order.createdAt
    };
    listInvoicesMock.mockRejectedValueOnce(new Error('offline')).mockResolvedValueOnce([invoice]);
    renderOrders();
    await screen.findByText('مشتری آزمایشی');
    await user.click(screen.getByRole('button', { name: 'جزئیات و وضعیت' }));
    const dialog = await screen.findByRole('dialog');
    expect(await within(dialog).findByText('بررسی فاکتور انجام نشد')).toBeInTheDocument();
    expect(within(dialog).getByRole('button', { name: 'تلاش مجدد' })).toBeInTheDocument();
    expect(within(dialog).getByText('مشتری آزمایشی')).toBeInTheDocument();
    const status = within(dialog).getByRole('combobox', { name: 'وضعیت تازه' });
    await user.selectOptions(status, 'Canceled');
    await user.click(within(dialog).getByRole('button', { name: 'تلاش مجدد' }));

    expect(await within(dialog).findByRole('button', { name: 'دریافت فاکتور برای چاپ' })).toBeInTheDocument();
    expect(status).toHaveValue('Canceled');
    expect(listInvoicesMock.mock.calls.map(([orderId]) => orderId)).toEqual([order.id, order.id]);
    expect(listInvoicesMock).toHaveBeenNthCalledWith(1, order.id, expect.any(AbortSignal));
    expect(listInvoicesMock).toHaveBeenNthCalledWith(2, order.id, expect.any(AbortSignal));
    expect(downloadInvoicePdfMock).not.toHaveBeenCalled();
  });

  it('does not offer printing when the returned invoice belongs to another order', async () => {
    const user = userEvent.setup();
    listInvoicesMock.mockResolvedValue([{
      id: 'invoice-other', number: 'INV-X', fiscalYear: 2026, orderId: 'another-order',
      customerName: order.customerName, total: order.total, currency: order.currency, issuedAt: order.createdAt
    }]);
    renderOrders();
    await screen.findByText('مشتری آزمایشی');
    await user.click(screen.getByRole('button', { name: 'جزئیات و وضعیت' }));
    const dialog = await screen.findByRole('dialog');
    expect(await within(dialog).findByText('برای این سفارش فاکتور صادر نشده است.')).toBeInTheDocument();
    expect(within(dialog).queryByRole('button', { name: 'دریافت فاکتور برای چاپ' })).not.toBeInTheDocument();
  });

  it.each(['success', 'failure'] as const)('ignores a late %s invoice read for the previous order', async (completion) => {
    const user = userEvent.setup();
    const orderB = { ...order, id: '55555555-5555-5555-5555-555555555555', customerName: 'مشتری B' };
    let resolveA!: (rows: InvoiceListRow[]) => void;
    let rejectA!: (reason: Error) => void;
    listOrdersMock.mockResolvedValue({ items: [order, orderB], page: 1, pageSize: 20, totalCount: 2 });
    listInvoicesMock.mockImplementation((orderId) => {
      if (orderId === order.id) return new Promise((resolve, reject) => { resolveA = resolve; rejectA = reject; });
      return Promise.resolve([{
        id: 'invoice-b', number: 'INV-B', fiscalYear: 2026, orderId: orderB.id,
        customerName: orderB.customerName, total: order.total, currency: order.currency, issuedAt: order.createdAt
      }]);
    });
    renderOrders();
    await screen.findByText('مشتری آزمایشی');
    const rowA = screen.getByRole('row', { name: /مشتری آزمایشی/ });
    await user.click(within(rowA).getByRole('button', { name: 'جزئیات و وضعیت' }));
    let dialog = await screen.findByRole('dialog');
    await waitFor(() => expect(listInvoicesMock).toHaveBeenCalledWith(order.id, expect.any(AbortSignal)));
    await user.click(within(dialog).getByRole('button', { name: 'بستن' }));
    const rowB = screen.getByRole('row', { name: /مشتری B/ });
    await user.click(within(rowB).getByRole('button', { name: 'جزئیات و وضعیت' }));
    dialog = await screen.findByRole('dialog');
    expect(await within(dialog).findByRole('button', { name: 'دریافت فاکتور برای چاپ' })).toBeInTheDocument();

    await act(async () => {
      if (completion === 'success') resolveA([{
        id: 'invoice-a', number: 'INV-A', fiscalYear: 2026, orderId: order.id,
        customerName: order.customerName, total: order.total, currency: order.currency, issuedAt: order.createdAt
      }]);
      else rejectA(new Error('late failure'));
    });

    expect(within(dialog).getByText('سفارش مشتری B')).toBeInTheDocument();
    expect(within(dialog).getByRole('button', { name: 'دریافت فاکتور برای چاپ' })).toBeInTheDocument();
    expect(listInvoicesMock.mock.calls.map(([orderId]) => orderId)).toEqual([order.id, orderB.id]);
  });

  it('syncs the open order status and next-status choices after a fulfilment refresh', async () => {
    const user = userEvent.setup();
    const processingOrder = { ...order, status: 'Processing' };
    const shippedOrder = { ...processingOrder, status: 'Shipped' };
    let resolveShipped!: (result: OrderPage) => void;
    let resolveDelivered!: (result: OrderPage) => void;
    let listCall = 0;
    listOrdersMock.mockImplementation(() => {
      listCall += 1;
      if (listCall === 1) return Promise.resolve({ items: [processingOrder], page: 1, pageSize: 20, totalCount: 1 });
      if (listCall === 2) return new Promise((resolve) => { resolveShipped = resolve; });
      return new Promise((resolve) => { resolveDelivered = resolve; });
    });
    getOrderDetailMock.mockResolvedValue({
      id: order.id, status: 'Processing', statusTitle: 'در حال پردازش', createdAt: order.createdAt,
      deliveredAt: null, total: order.total, shippingFee: order.shippingFee, currency: order.currency,
      lineCount: 0, lines: []
    });
    addOrderNoteMock.mockResolvedValue({
      id: 'note-a', text: 'یادداشت A', author: 'admin', createdAt: '2026-12-04T10:00:00Z'
    });

    renderOrders();
    await screen.findByText('مشتری آزمایشی');
    await user.click(screen.getByRole('button', { name: 'جزئیات و وضعیت' }));
    const dialog = await screen.findByRole('dialog');
    await screen.findByRole('textbox', { name: 'یادداشت کارشناس' });
    await user.type(screen.getByRole('textbox', { name: 'یادداشت کارشناس' }), 'یادداشت A');
    await user.click(screen.getByRole('button', { name: 'ثبت یادداشت' }));

    await waitFor(() => expect(listOrdersMock).toHaveBeenCalledTimes(2));
    await act(async () => {
      resolveShipped({ items: [shippedOrder], page: 1, pageSize: 20, totalCount: 1 });
    });
    const row = screen.getByRole('row', { name: /مشتری آزمایشی/ });
    expect(within(row).getByText('ارسال‌شده')).toBeInTheDocument();

    const currentStatus = within(dialog).getByText('وضعیت فعلی').parentElement;
    expect(currentStatus).toHaveTextContent('ارسال‌شده');
    const expectedNextStatuses = nextOrderStatuses('Shipped');
    const nextStatus = within(dialog).getByRole('combobox', { name: 'وضعیت تازه' });
    expect(Array.from((nextStatus as HTMLSelectElement).options).map((option) => option.value)).toEqual(expectedNextStatuses);
    expect(nextStatus).toHaveValue(expectedNextStatuses[0]);
    expect(expectedNextStatuses).toContain((nextStatus as HTMLSelectElement).value);
    expect(changeOrderStatusMock).not.toHaveBeenCalled();

    await user.selectOptions(nextStatus, 'Refunded');
    await user.type(within(dialog).getByRole('textbox', { name: 'یادداشت کارشناس' }), 'یادداشت دوم A');
    await user.click(within(dialog).getByRole('button', { name: 'ثبت یادداشت' }));
    await waitFor(() => expect(listOrdersMock).toHaveBeenCalledTimes(3));
    await act(async () => {
      resolveDelivered({ items: [{ ...shippedOrder, status: 'Delivered' }], page: 1, pageSize: 20, totalCount: 1 });
    });

    const deliveredRow = screen.getByRole('row', { name: /مشتری آزمایشی/ });
    expect(within(deliveredRow).getByText('تحویل‌شده')).toBeInTheDocument();
    const deliveredCurrentStatus = within(dialog).getByText('وضعیت فعلی').parentElement;
    expect(deliveredCurrentStatus).toHaveTextContent('تحویل‌شده');
    const deliveredNextStatuses = nextOrderStatuses('Delivered');
    expect(Array.from((nextStatus as HTMLSelectElement).options).map((option) => option.value)).toEqual(deliveredNextStatuses);
    expect(nextStatus).toHaveValue('Refunded');
    expect(changeOrderStatusMock).not.toHaveBeenCalled();
  });

  it('keeps order B selected with its draft when A refresh returns without B', async () => {
    const user = userEvent.setup();
    const orderA = { ...order, customerName: 'مشتری A', status: 'Processing' };
    const orderB = { ...order, id: '55555555-5555-5555-5555-555555555555', customerName: 'مشتری B', status: 'Paid' };
    let resolveRefresh!: (result: OrderPage) => void;
    let listCall = 0;
    listOrdersMock.mockImplementation(() => {
      listCall += 1;
      if (listCall === 1) return Promise.resolve({ items: [orderA, orderB], page: 1, pageSize: 20, totalCount: 2 });
      return new Promise((resolve) => { resolveRefresh = resolve; });
    });
    getOrderDetailMock.mockImplementation(async (id) => ({
      id, status: id === orderA.id ? 'Processing' : 'Paid', statusTitle: '', createdAt: order.createdAt,
      deliveredAt: null, total: order.total, shippingFee: order.shippingFee, currency: order.currency,
      lineCount: 0, lines: []
    }));
    addOrderNoteMock.mockResolvedValue({
      id: 'note-a', text: 'یادداشت A', author: 'admin', createdAt: '2026-12-04T10:00:00Z'
    });

    renderOrders();
    await screen.findByText('مشتری A');
    await screen.findByText('مشتری B');
    const rowA = screen.getByRole('row', { name: /مشتری A/ });
    await user.click(within(rowA).getByRole('button', { name: 'جزئیات و وضعیت' }));
    let dialog = await screen.findByRole('dialog');
    await screen.findByRole('textbox', { name: 'یادداشت کارشناس' });
    await user.type(screen.getByRole('textbox', { name: 'یادداشت کارشناس' }), 'یادداشت A');
    await user.click(screen.getByRole('button', { name: 'ثبت یادداشت' }));
    await waitFor(() => expect(listOrdersMock).toHaveBeenCalledTimes(2));

    await user.click(within(dialog).getByRole('button', { name: 'بستن' }));
    const rowB = screen.getByRole('row', { name: /مشتری B/ });
    await user.click(within(rowB).getByRole('button', { name: 'جزئیات و وضعیت' }));
    dialog = await screen.findByRole('dialog');
    await within(dialog).findByRole('textbox', { name: 'یادداشت کارشناس' });
    const noteB = within(dialog).getByRole('textbox', { name: 'یادداشت کارشناس' });
    await user.type(noteB, 'پیش‌نویس B');
    const bDetailCallCount = getOrderDetailMock.mock.calls.filter(([id]) => id === orderB.id).length;

    await act(async () => {
      resolveRefresh({ items: [{ ...orderA, status: 'Shipped' }], page: 1, pageSize: 20, totalCount: 2 });
    });

    expect(screen.getByRole('dialog')).toHaveTextContent('سفارش مشتری B');
    expect(within(dialog).getByText('وضعیت فعلی').parentElement).toHaveTextContent('پرداخت‌شده');
    expect(noteB).toHaveValue('پیش‌نویس B');
    expect(getOrderDetailMock.mock.calls.filter(([id]) => id === orderB.id)).toHaveLength(bDetailCallCount);
    expect(changeOrderStatusMock).not.toHaveBeenCalled();
  });

  it('keeps pagination available when a page has no rows matching the active URL filter', async () => {
    const user = userEvent.setup();
    listOrdersMock.mockImplementation(async ({ page }) => ({
      items: page === 1
        ? [{ ...order, status: 'PendingPayment' }]
        : [{ ...order, id: '55555555-5555-5555-5555-555555555555', customerName: 'خریدار پرداخت‌شده', status: 'Paid' }],
      page,
      pageSize: 20,
      totalCount: 21
    }));

    renderOrders('/orders?status=Paid');

    expect(await screen.findByText('در این صفحه سفارشی مطابق فیلتر نیست')).toBeInTheDocument();
    expect(screen.getByLabelText('فیلتر وضعیت سفارش')).toHaveValue('Paid');
    await user.click(screen.getByRole('button', { name: 'بعدی' }));

    expect(await screen.findByText('خریدار پرداخت‌شده')).toBeInTheDocument();
    expect(screen.getByLabelText('فیلتر وضعیت سفارش')).toHaveValue('Paid');
    expect(listOrdersMock).toHaveBeenLastCalledWith({ page: 2, pageSize: 20 }, expect.any(AbortSignal));
  });

  it('round-trips the SLA filter through the URL while preserving other query parameters', async () => {
    const user = userEvent.setup();
    const paidAndLate: OrderListItem = {
      ...order, id: 'os087-paid-sla', customerName: 'Paid SLA match', status: 'Paid'
    };
    const paidOnTime: OrderListItem = {
      ...order, id: 'os087-paid-no-sla', customerName: 'Paid outside SLA', status: 'Paid'
    };
    const otherStatusLate: OrderListItem = {
      ...order, id: 'os087-processing-sla', customerName: 'Processing SLA match', status: 'Processing'
    };
    listOrdersMock.mockResolvedValue({ items: [paidAndLate, paidOnTime, otherStatusLate], page: 1, pageSize: 20, totalCount: 3 });
    listSlaQueueMock.mockResolvedValue({
      slaHours: 48,
      count: 2,
      items: [paidAndLate, otherStatusLate].map((item) => ({
        id: item.id,
        customerName: item.customerName,
        status: item.status,
        statusTitle: item.status,
        statusChangedAt: item.createdAt,
        ageHours: 60,
        total: item.total
      }))
    });

    const firstRouter = renderOrdersWithLocation('/orders?status=Paid&view=compact');
    expect(await screen.findByText('Paid SLA match')).toBeInTheDocument();
    expect(screen.getByText('Paid outside SLA')).toBeInTheDocument();
    expect(screen.queryByText('Processing SLA match')).not.toBeInTheDocument();
    expect(screen.getByLabelText('فیلتر وضعیت سفارش')).toHaveValue('Paid');

    await user.click(screen.getByRole('button', { name: 'فقط سفارش‌های تأخیری' }));
    const copiedUrl = screen.getByTestId('router-location').textContent ?? '';
    const enabledParams = new URL(copiedUrl, 'https://example.test').searchParams;
    expect(enabledParams.get('status')).toBe('Paid');
    expect(enabledParams.get('view')).toBe('compact');
    expect(enabledParams.get('sla')).toBe('1');
    firstRouter.unmount();

    const freshRouter = renderOrdersWithLocation(copiedUrl);
    expect(await screen.findByText('Paid SLA match')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'نمایش همهٔ سفارش‌ها' })).toHaveAttribute('aria-pressed', 'true');
    expect(screen.queryByText('Paid outside SLA')).not.toBeInTheDocument();
    expect(screen.queryByText('Processing SLA match')).not.toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'نمایش همهٔ سفارش‌ها' }));
    const disabledParams = new URL(screen.getByTestId('router-location').textContent ?? '', 'https://example.test').searchParams;
    expect(disabledParams.get('status')).toBe('Paid');
    expect(disabledParams.get('view')).toBe('compact');
    expect(disabledParams.has('sla')).toBe(false);
    expect(screen.getByText('Paid SLA match')).toBeInTheDocument();
    expect(screen.getByText('Paid outside SLA')).toBeInTheDocument();
    expect(screen.queryByText('Processing SLA match')).not.toBeInTheDocument();
    expect(listOrdersMock).toHaveBeenCalled();
    freshRouter.unmount();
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

  it('asks before closing a changed draft and preserves or discards it by choice', async () => {
    const user = userEvent.setup();
    listOrdersMock.mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0 });

    renderOrders();
    await screen.findByText('سفارشی ثبت نشده است');
    await user.click(screen.getByRole('button', { name: 'سفارش تازه' }));
    let dialog = await screen.findByRole('dialog', { name: 'سفارش تازه' });
    await user.type(within(dialog).getByLabelText('نام مشتری'), 'مشتری OS-086');
    await waitFor(() => expect(within(dialog).getByRole('option', { name: 'کالای آزمایشی' })).toBeInTheDocument());

    const quantity = within(dialog).getByLabelText('مقدار');
    await user.clear(quantity);
    await user.type(quantity, '750');
    await user.click(within(dialog).getByRole('button', { name: 'افزودن' }));
    expect(within(dialog).getByRole('row', { name: /کالای آزمایشی/ })).toHaveTextContent('۷۵۰ گرم');

    await user.click(within(dialog).getByRole('button', { name: 'بستن' }));
    let confirmation = await screen.findByRole('alertdialog', { name: 'پیش‌نویس سفارش تغییر کرده است' });
    await user.click(within(confirmation).getByRole('button', { name: 'ادامهٔ ویرایش' }));

    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument();
    expect(within(dialog).getByLabelText('نام مشتری')).toHaveValue('مشتری OS-086');
    expect(within(dialog).getByRole('row', { name: /کالای آزمایشی/ })).toHaveTextContent('۷۵۰ گرم');

    await user.click(within(dialog).getByRole('button', { name: 'انصراف' }));
    confirmation = await screen.findByRole('alertdialog', { name: 'پیش‌نویس سفارش تغییر کرده است' });
    await user.click(within(confirmation).getByRole('button', { name: 'دور انداختن پیش‌نویس' }));
    await waitFor(() => expect(screen.queryByRole('dialog', { name: 'سفارش تازه' })).not.toBeInTheDocument());

    await user.click(screen.getByRole('button', { name: 'سفارش تازه' }));
    dialog = await screen.findByRole('dialog', { name: 'سفارش تازه' });

    expect(within(dialog).getByLabelText('نام مشتری')).toHaveValue('');
    expect(within(dialog).queryByRole('row', { name: /کالای آزمایشی/ })).not.toBeInTheDocument();
    expect(within(dialog).getByLabelText('مقدار')).toHaveValue('1');
    expect(createOrderMock).not.toHaveBeenCalled();
  });

  it('closes an untouched create form without confirmation', async () => {
    const user = userEvent.setup();
    listOrdersMock.mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0 });

    renderOrders();
    await screen.findByText('سفارشی ثبت نشده است');
    await user.click(screen.getByRole('button', { name: 'سفارش تازه' }));
    const dialog = await screen.findByRole('dialog', { name: 'سفارش تازه' });
    await user.click(within(dialog).getByRole('button', { name: 'انصراف' }));

    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument();
    expect(screen.queryByRole('dialog', { name: 'سفارش تازه' })).not.toBeInTheDocument();
    expect(createOrderMock).not.toHaveBeenCalled();
  });

  it('keeps the latest Enter search selection when an older result arrives later', async () => {
    const user = userEvent.setup();
    const rice: CatalogProductListItem = { ...product, id: 'sku-rice', name: 'برنج' };
    const tea: CatalogProductListItem = { ...product, id: 'sku-tea', name: 'چای' };
    let resolveRice!: (result: CatalogProductPage) => void;
    let resolveTea!: (result: CatalogProductPage) => void;
    listOrdersMock.mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0 });
    listProductsMock.mockImplementation(({ search }) => {
      if (search === 'برنج') return new Promise((resolve) => { resolveRice = resolve; });
      if (search === 'چای') return new Promise((resolve) => { resolveTea = resolve; });
      return Promise.resolve({ items: [], page: 1, pageSize: 20, totalCount: 0 });
    });

    renderOrders();
    await screen.findByText('سفارشی ثبت نشده است');
    await user.click(screen.getByRole('button', { name: 'سفارش تازه' }));
    const dialog = await screen.findByRole('dialog');
    const search = within(dialog).getByRole('textbox', { name: 'جست‌وجوی کالا' });
    await user.type(search, 'برنج');
    await user.keyboard('{Enter}');
    await user.clear(search);
    await user.type(search, 'چای');
    await user.keyboard('{Enter}');
    await waitFor(() => expect(listProductsMock).toHaveBeenCalledTimes(3));

    await act(async () => resolveTea({ items: [tea], page: 1, pageSize: 20, totalCount: 1 }));
    const selectedProduct = within(dialog).getByLabelText('کالا');
    expect(search).toHaveValue('چای');
    expect(selectedProduct).toHaveValue('sku-tea');
    expect(within(selectedProduct).getByRole('option', { name: 'چای' })).toBeInTheDocument();

    await act(async () => resolveRice({ items: [rice], page: 1, pageSize: 20, totalCount: 1 }));
    expect(search).toHaveValue('چای');
    expect(selectedProduct).toHaveValue('sku-tea');
    expect(selectedProduct).toHaveDisplayValue('چای');
    expect(within(selectedProduct).queryByRole('option', { name: 'برنج' })).not.toBeInTheDocument();
    await user.clear(within(dialog).getByLabelText('مقدار'));
    await user.type(within(dialog).getByLabelText('مقدار'), '250');
    await user.click(within(dialog).getByRole('button', { name: 'افزودن' }));

    expect(within(dialog).getByRole('row', { name: /چای/ })).toBeInTheDocument();
    expect(within(dialog).queryByRole('row', { name: /برنج/ })).not.toBeInTheDocument();
    expect(createOrderMock).not.toHaveBeenCalled();
  });

  it('ignores an older failed search while the latest Enter search is pending', async () => {
    const user = userEvent.setup();
    const tea: CatalogProductListItem = { ...product, id: 'sku-tea', name: 'چای' };
    let rejectRice!: (cause: Error) => void;
    let resolveTea!: (result: CatalogProductPage) => void;
    listOrdersMock.mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0 });
    listProductsMock.mockImplementation(({ search }) => {
      if (search === 'برنج') return new Promise((_, reject) => { rejectRice = reject; });
      if (search === 'چای') return new Promise((resolve) => { resolveTea = resolve; });
      return Promise.resolve({ items: [], page: 1, pageSize: 20, totalCount: 0 });
    });

    renderOrders();
    await screen.findByText('سفارشی ثبت نشده است');
    await user.click(screen.getByRole('button', { name: 'سفارش تازه' }));
    const dialog = await screen.findByRole('dialog');
    const search = within(dialog).getByRole('textbox', { name: 'جست‌وجوی کالا' });
    const searchButton = within(dialog).getByRole('button', { name: 'جست‌وجو' });
    await waitFor(() => expect(searchButton).toBeEnabled());
    await user.type(search, 'برنج');
    await user.keyboard('{Enter}');
    await user.clear(search);
    await user.type(search, 'چای');
    await user.keyboard('{Enter}');
    await waitFor(() => expect(listProductsMock).toHaveBeenCalledTimes(3));

    await act(async () => rejectRice(new Error('stale failure')));
    expect(within(dialog).queryByRole('alert')).not.toBeInTheDocument();
    expect(searchButton).toBeDisabled();

    await act(async () => resolveTea({ items: [tea], page: 1, pageSize: 20, totalCount: 1 }));
    expect(search).toHaveValue('چای');
    expect(within(dialog).getByLabelText('کالا')).toHaveValue('sku-tea');
    expect(within(dialog).queryByRole('alert')).not.toBeInTheDocument();
    expect(searchButton).toBeEnabled();
  });

  it('blocks adding the prior search result until the next search succeeds', async () => {
    const user = userEvent.setup();
    const rice: CatalogProductListItem = { ...product, id: 'sku-rice', name: 'برنج' };
    const tea: CatalogProductListItem = { ...product, id: 'sku-tea', name: 'چای' };
    let resolveRice!: (result: CatalogProductPage) => void;
    let rejectTea!: (cause: Error) => void;
    let resolveTea!: (result: CatalogProductPage) => void;
    let teaSearchCount = 0;
    listOrdersMock.mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0 });
    listProductsMock.mockImplementation(({ search }) => {
      if (search === 'برنج') return new Promise((resolve) => { resolveRice = resolve; });
      if (search === 'چای' && teaSearchCount++ === 0) return new Promise((_, reject) => { rejectTea = reject; });
      if (search === 'چای') return new Promise((resolve) => { resolveTea = resolve; });
      return Promise.resolve({ items: [], page: 1, pageSize: 20, totalCount: 0 });
    });

    renderOrders();
    await screen.findByText('سفارشی ثبت نشده است');
    await user.click(screen.getByRole('button', { name: 'سفارش تازه' }));
    const dialog = await screen.findByRole('dialog');
    const search = within(dialog).getByRole('textbox', { name: 'جست‌وجوی کالا' });
    await user.type(search, 'برنج');
    await user.keyboard('{Enter}');
    await waitFor(() => expect(listProductsMock).toHaveBeenCalledTimes(2));
    await act(async () => resolveRice({ items: [rice], page: 1, pageSize: 20, totalCount: 1 }));
    expect(within(dialog).getByLabelText('کالا')).toHaveValue('sku-rice');
    const quantity = within(dialog).getByLabelText('مقدار');
    await user.clear(quantity);
    await user.type(quantity, '250');
    const addButton = within(dialog).getByRole('button', { name: 'افزودن' });
    await user.click(addButton);
    expect(within(dialog).getByRole('row', { name: /برنج/ })).toHaveTextContent('۲۵۰ گرم');

    await user.clear(search);
    await user.type(search, 'چای');
    await user.keyboard('{Enter}');
    await waitFor(() => expect(listProductsMock).toHaveBeenCalledTimes(3));
    await user.click(addButton);
    expect(within(dialog).getByRole('row', { name: /برنج/ })).toHaveTextContent('۲۵۰ گرم');

    await act(async () => rejectTea(new Error('tea search failed')));
    expect(within(dialog).getByText('tea search failed')).toBeInTheDocument();
    await user.click(addButton);
    expect(within(dialog).getByRole('row', { name: /برنج/ })).toHaveTextContent('۲۵۰ گرم');

    await user.click(search);
    await user.keyboard('{Enter}');
    await waitFor(() => expect(listProductsMock).toHaveBeenCalledTimes(4));
    await act(async () => resolveTea({ items: [tea], page: 1, pageSize: 20, totalCount: 1 }));
    expect(within(dialog).getByLabelText('کالا')).toHaveValue('sku-tea');
    await user.click(addButton);

    expect(within(dialog).getByRole('row', { name: /برنج/ })).toHaveTextContent('۲۵۰ گرم');
    expect(within(dialog).getByRole('row', { name: /چای/ })).toHaveTextContent('۲۵۰ گرم');
    expect(createOrderMock).not.toHaveBeenCalled();
  });
});
