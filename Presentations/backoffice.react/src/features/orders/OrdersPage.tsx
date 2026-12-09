import { useCallback, useEffect, useMemo, useRef, useState, type FormEvent } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Activity, CheckCircle2, Clock3, FileDown, LoaderCircle, PackageCheck, Plus, RefreshCw, RotateCcw, Search, ShoppingCart, Truck, XCircle, Trash2 } from 'lucide-react';
import { listOrders } from '../../api/resources/orders/actions/listOrders';
import { listSlaQueue } from '../../api/resources/orders/actions/listSlaQueue';
import { createOrder } from '../../api/resources/orders/actions/createOrder';
import { changeOrderStatus } from '../../api/resources/orders/actions/changeOrderStatus';
import { listInvoices } from '../../api/resources/accounting/actions/listInvoices';
import { downloadInvoicePdf } from '../../api/resources/accounting/actions/downloadInvoicePdf';
import type { InvoiceListRow } from '../../api/resources/accounting/types';
import { listPaymentChannels } from '../../api/resources/payments/actions/listPaymentChannels';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import type { OrderListItem, OrderPage, SlaQueueResult } from '../../api/resources/orders/types';
import type { PaymentChannelItem } from '../../api/resources/payments/types';
import type { CatalogProductListItem } from '../../api/resources/catalog/types';
import { ConfirmDialog } from '../../components/ds';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { SidePanel } from '../../components/ui/SidePanel';
import { useToast } from '../../components/ui/ToastProvider';
import { formatAmount, formatDateTime, formatNumber, parseNumericInput } from '../../lib/format';
import { nextOrderStatuses, orderStatusHint, orderStatusLabel, orderStatusTone } from '../../lib/orderStatus';
import { newIdempotencyKey, orderDraftTotal, quantityError, type OrderDraftLine } from './orderDraft';
import { OrderFulfilmentPanel } from './OrderFulfilmentPanel';
import styles from './OrdersPage.module.css';

const PAGE_SIZE = 20;

function isAbort(cause: unknown): boolean {
  return cause instanceof DOMException && cause.name === 'AbortError';
}

function messageOf(cause: unknown, fallback: string): string {
  return cause instanceof Error && cause.message ? cause.message : fallback;
}

function OrderStatusPill({ status }: { status: string }) {
  const Icon = status === 'PendingPayment' ? Clock3
    : status === 'Paid' || status === 'Delivered' ? CheckCircle2
    : status === 'Processing' || status === 'PartiallyShipped' ? PackageCheck
    : status === 'Shipped' ? Truck
    : status === 'Canceled' || status === 'Expired' ? XCircle
    : status === 'Refunded' ? RotateCcw : Activity;
  return <span className={`${styles.badge} ${styles.statusBadge} ${styles[orderStatusTone(status)]}`}><Icon aria-hidden="true" />{orderStatusLabel(status)}</span>;
}

export function OrdersPage() {
  const { notify } = useToast();
  const [searchParams, setSearchParams] = useSearchParams();

  const [page, setPage] = useState(1);
  const [data, setData] = useState<OrderPage | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const [search, setSearch] = useState('');
  // The dashboard links here with ?status=Paid, so the tile opens the exact list behind it.
  const [statusFilter, setStatusFilter] = useState(() => searchParams.get('status') ?? '');
  const slaOnly = searchParams.get('sla') === '1';

  useEffect(() => {
    const status = searchParams.get('status');
    if (status !== null) setStatusFilter(status);
  }, [searchParams]);

  const [selected, setSelected] = useState<OrderListItem | null>(null);
  const [invoice, setInvoice] = useState<InvoiceListRow | null>(null);
  const [invoiceOrderId, setInvoiceOrderId] = useState<string | null>(null);
  const [invoiceLoading, setInvoiceLoading] = useState(false);
  const [invoiceError, setInvoiceError] = useState(false);
  const [invoiceRetry, setInvoiceRetry] = useState(0);
  const [invoiceBusy, setInvoiceBusy] = useState(false);
  const [sla, setSla] = useState<SlaQueueResult | null>(null);
  const [nextStatus, setNextStatus] = useState('');
  const [statusBusy, setStatusBusy] = useState(false);
  const [statusError, setStatusError] = useState<string | null>(null);
  const statusBusyRef = useRef(false);

  const [createOpen, setCreateOpen] = useState(false);
  const [discardDraftOpen, setDiscardDraftOpen] = useState(false);
  const [customerName, setCustomerName] = useState('');
  const [channelId, setChannelId] = useState('');
  const [confirmOrder, setConfirmOrder] = useState(true);
  const [lines, setLines] = useState<OrderDraftLine[]>([]);
  const [channels, setChannels] = useState<PaymentChannelItem[]>([]);
  const [channelsError, setChannelsError] = useState<string | null>(null);
  const [productSearch, setProductSearch] = useState('');
  const [products, setProducts] = useState<CatalogProductListItem[]>([]);
  const [productsLoading, setProductsLoading] = useState(false);
  const [productsError, setProductsError] = useState<string | null>(null);
  const [selectedProductId, setSelectedProductId] = useState('');
  const [quantity, setQuantity] = useState('1');
  const [createBusy, setCreateBusy] = useState(false);
  const [createError, setCreateError] = useState<string | null>(null);
  const [idempotencyKey, setIdempotencyKey] = useState(newIdempotencyKey);
  const createBusyRef = useRef(false);
  const productSearchRequestRef = useRef(0);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    listOrders({ page, pageSize: PAGE_SIZE, q: search.trim() || undefined }, controller.signal)
      .then((result) => {
        if (controller.signal.aborted) return;
        setData(result);
      })
      .catch((cause) => {
        if (isAbort(cause)) return;
        setError(messageOf(cause, 'بارگذاری سفارش‌ها انجام نشد.'));
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [page, refreshKey, search]);

  useEffect(() => {
    if (!selected || !data) return;
    const refreshedOrder = data.items.find((order) => order.id === selected.id);
    if (!refreshedOrder || refreshedOrder.status === selected.status) return;

    setSelected(refreshedOrder);
    setNextStatus((current) => {
      const available = nextOrderStatuses(refreshedOrder.status);
      return available.includes(current) ? current : available[0] ?? '';
    });
  }, [data, selected]);

  // §6: the SLA queue is a separate read, so a slow queue never blocks the order list.
  useEffect(() => {
    const controller = new AbortController();
    listSlaQueue(controller.signal)
      .then((result) => setSla(result))
      .catch(() => {
        if (!controller.signal.aborted) setSla(null);
      });
    return () => controller.abort();
  }, [refreshKey]);

  useEffect(() => {
    if (!selected) { setInvoice(null); setInvoiceOrderId(null); setInvoiceLoading(false); setInvoiceError(false); return; }
    const controller = new AbortController();
    const orderId = selected.id;
    setInvoiceOrderId(orderId);
    setInvoice(null);
    setInvoiceLoading(true);
    setInvoiceError(false);
    listInvoices(orderId, controller.signal)
      .then((rows) => {
        if (controller.signal.aborted) return;
        setInvoice(rows.find((row) => row.orderId === orderId) ?? null);
      })
      .catch(() => {
        if (controller.signal.aborted) return;
        setInvoice(null);
        setInvoiceError(true);
      })
      .finally(() => { if (!controller.signal.aborted) setInvoiceLoading(false); });
    return () => controller.abort();
  }, [selected?.id, invoiceRetry]);

  const items = data?.items ?? [];
  const total = data?.totalCount ?? 0;
  const pageCount = Math.max(1, Math.ceil(total / PAGE_SIZE));

  const visibleItems = useMemo(() => {
    const term = search.trim();
    const slaIds = slaOnly ? new Set((sla?.items ?? []).map((row) => row.id)) : null;
    return items.filter((order) => {
      if (slaIds && !slaIds.has(order.id)) return false;
      if (statusFilter && order.status !== statusFilter) return false;
      if (!term) return true;
      return order.customerName.toLowerCase().includes(term.toLowerCase()) || order.orderNumber.toLowerCase().includes(term.toLowerCase());
    });
  }, [items, search, statusFilter, slaOnly, sla]);

  const openDetails = (order: OrderListItem) => {
    setSelected(order);
    setNextStatus(nextOrderStatuses(order.status)[0] ?? '');
    setStatusError(null);
  };

  const toggleSlaFilter = () => {
    const next = new URLSearchParams(searchParams);
    if (slaOnly) next.delete('sla');
    else next.set('sla', '1');
    setSearchParams(next);
  };

  const openInvoice = async () => {
    if (!selected || !invoice || invoice.orderId !== selected.id || invoiceBusy) return;
    setInvoiceBusy(true);
    try {
      const file = await downloadInvoicePdf(invoice.id);
      const url = URL.createObjectURL(file);
      const link = document.createElement('a');
      link.href = url;
      link.target = '_blank';
      link.rel = 'noopener';
      link.download = `invoice-${invoice.number}.pdf`;
      document.body.append(link);
      link.click();
      link.remove();
      window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch (cause) {
      notify(messageOf(cause, 'دریافت فاکتور انجام نشد.'), 'error');
    } finally {
      setInvoiceBusy(false);
    }
  };

  const submitStatus = async (event: FormEvent) => {
    event.preventDefault();
    if (!selected || !nextStatus || statusBusyRef.current) return;
    const label = orderStatusLabel(nextStatus);
    if (!window.confirm(`وضعیت سفارش «${selected.customerName}» به «${label}» تغییر کند؟`)) return;

    statusBusyRef.current = true;
    setStatusBusy(true);
    setStatusError(null);
    try {
      const result = await changeOrderStatus(selected.id, nextStatus);
      setData((current) => current
        ? { ...current, items: current.items.map((item) => item.id === result.id ? { ...item, status: result.status } : item) }
        : current);
      setSelected((current) => current && current.id === result.id ? { ...current, status: result.status } : current);
      setNextStatus(nextOrderStatuses(result.status)[0] ?? '');
      notify(`وضعیت سفارش «${selected.customerName}» به «${orderStatusLabel(result.status)}» تغییر کرد.`, 'success');
      setRefreshKey((key) => key + 1);
    } catch (cause) {
      setStatusError(messageOf(cause, 'تغییر وضعیت سفارش انجام نشد.'));
    } finally {
      statusBusyRef.current = false;
      setStatusBusy(false);
    }
  };

  const loadChannels = useCallback(async () => {
    setChannelsError(null);
    try {
      setChannels(await listPaymentChannels());
    } catch (cause) {
      setChannelsError(messageOf(cause, 'دریافت کانال‌های پرداخت انجام نشد.'));
    }
  }, []);

  const searchProducts = useCallback(async (term: string) => {
    const requestId = ++productSearchRequestRef.current;
    setSelectedProductId('');
    setProductsLoading(true);
    setProductsError(null);
    try {
      const result = await listProducts({ pageSize: 20, status: 'Published', search: term || undefined });
      if (requestId !== productSearchRequestRef.current) return;
      setProducts(result.items);
      setSelectedProductId((current) => result.items.some((item) => item.id === current) ? current : (result.items[0]?.id ?? ''));
    } catch (cause) {
      if (requestId !== productSearchRequestRef.current) return;
      setProductsError(messageOf(cause, 'دریافت کالاها انجام نشد.'));
    } finally {
      if (requestId === productSearchRequestRef.current) setProductsLoading(false);
    }
  }, []);

  const resetCreateDraft = useCallback(() => {
    setCustomerName('');
    setChannelId('');
    setConfirmOrder(true);
    setLines([]);
    setProductSearch('');
    setProducts([]);
    setProductsLoading(false);
    setProductsError(null);
    setSelectedProductId('');
    setQuantity('1');
    setCreateError(null);
    setIdempotencyKey(newIdempotencyKey());
    productSearchRequestRef.current += 1;
  }, []);

  const requestCreateClose = () => {
    if (createBusyRef.current) return;
    const changed = customerName.trim() || channelId || lines.length > 0 || !confirmOrder ||
      productSearch.trim() || quantity !== '1' || (selectedProductId && selectedProductId !== products[0]?.id);
    if (changed) {
      setDiscardDraftOpen(true);
      return;
    }
    setCreateOpen(false);
  };

  const discardCreateDraft = () => {
    if (createBusyRef.current) return;
    resetCreateDraft();
    setCreateOpen(false);
    setDiscardDraftOpen(false);
  };

  const closeDiscardDraftDialog = useCallback(() => setDiscardDraftOpen(false), []);

  const openCreate = () => {
    resetCreateDraft();
    setDiscardDraftOpen(false);
    setCreateOpen(true);
    void loadChannels();
    void searchProducts('');
  };

  const addLine = () => {
    setCreateError(null);
    const product = products.find((item) => item.id === selectedProductId);
    if (!product) {
      setCreateError('یک کالا انتخاب کنید.');
      return;
    }
    const parsed = parseNumericInput(quantity);
    if (parsed === null) {
      setCreateError('مقدار کالا را وارد کنید.');
      return;
    }
    const existing = lines.find((line) => line.productId === product.id);
    const merged = (existing?.quantity ?? 0) + parsed;
    const problem = quantityError(merged, product.minimumOrderQuantity, product.orderIncrement);
    if (problem) {
      setCreateError(problem);
      return;
    }
    setLines((current) => {
      const match = current.find((line) => line.productId === product.id);
      if (match) {
        return current.map((line) => line.productId === product.id ? { ...line, quantity: line.quantity + parsed } : line);
      }
      return [...current, {
        productId: product.id,
        name: product.name,
        unitTitle: product.salesUnitTitle,
        quantity: parsed,
        minimum: product.minimumOrderQuantity,
        increment: product.orderIncrement,
        price: product.pricePerUnit
      }];
    });
  };

  const removeLine = (productId: string) => {
    setLines((current) => current.filter((line) => line.productId !== productId));
  };

  const submitCreate = async (event: FormEvent) => {
    event.preventDefault();
    if (createBusyRef.current) return;
    setCreateError(null);
    if (!customerName.trim()) {
      setCreateError('نام مشتری الزامی است.');
      return;
    }
    if (lines.length === 0) {
      setCreateError('حداقل یک کالا به سفارش اضافه کنید.');
      return;
    }

    createBusyRef.current = true;
    setCreateBusy(true);
    try {
      const result = await createOrder({
        customerName: customerName.trim(),
        paymentChannelId: channelId || null,
        lines: lines.map((line) => ({ productId: line.productId, quantity: line.quantity })),
        confirm: confirmOrder
      }, idempotencyKey);
      notify(`سفارش «${customerName.trim()}» با وضعیت «${orderStatusLabel(result.status)}» ثبت شد.`, 'success');
      setCreateOpen(false);
      setPage(1);
      setRefreshKey((key) => key + 1);
    } catch (cause) {
      setCreateError(messageOf(cause, 'ثبت سفارش انجام نشد.'));
    } finally {
      createBusyRef.current = false;
      setCreateBusy(false);
    }
  };

  const draftTotal = orderDraftTotal(lines);
  const draftCurrency = 'TOM';

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>سفارش‌ها</h1>
          <p>{formatNumber(total)} سفارش ثبت شده است.</p>
        </div>
        <div className={styles.headerActions}>
          <button type="button" className="button button-secondary" onClick={() => setRefreshKey((key) => key + 1)}>
            <RefreshCw aria-hidden="true" />
            به‌روزرسانی
          </button>
          <button type="button" className="button" onClick={openCreate}>
            <Plus aria-hidden="true" />
            سفارش تازه
          </button>
        </div>
      </header>

      <div className={styles.filters}>
        <label className={styles.search}>
          <Search aria-hidden="true" />
          <span className="visually-hidden">جست‌وجوی سفارش</span>
          <input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="نام مشتری یا شناسهٔ سفارش" />
        </label>
        <select value={statusFilter} onChange={(event) => setStatusFilter(event.target.value)} aria-label="فیلتر وضعیت سفارش">
          <option value="">همهٔ وضعیت‌ها</option>
          <option value="Draft">پیش‌نویس</option>
          <option value="PendingPayment">در انتظار پرداخت</option>
          <option value="Paid">پرداخت‌شده</option>
          <option value="Processing">در حال پردازش</option>
          <option value="PartiallyShipped">ارسال جزئی</option>
          <option value="Shipped">ارسال‌شده</option>
          <option value="Delivered">تحویل‌شده</option>
          <option value="DeliveryFailed">تحویل ناموفق</option>
          <option value="Canceled">لغو‌شده</option>
          <option value="Expired">منقضی</option>
          <option value="Refunded">بازگشت وجه</option>
        </select>
      </div>
      <p className={styles.filterNote}>
          جست‌وجو با نام یا شمارهٔ تجاری در سرور انجام می‌شود؛ فیلتر وضعیت روی صفحهٔ جاری اعمال می‌شود.
      </p>

      {sla && sla.count > 0 && (
        <div className={styles.slaBanner} role="status">
          <span>
            {formatNumber(sla.count)} سفارش بیش از {formatNumber(sla.slaHours)} ساعت در صف انجام مانده است.
          </span>
          <button
            type="button"
            className="button button-secondary"
            onClick={toggleSlaFilter}
            aria-pressed={slaOnly}
          >
            {slaOnly ? 'نمایش همهٔ سفارش‌ها' : 'فقط سفارش‌های تأخیری'}
          </button>
        </div>
      )}

      {loading && !data ? (
        <PageLoading label="در حال بارگذاری سفارش‌ها…" />
      ) : error ? (
        <PageError message={error} onRetry={() => setRefreshKey((key) => key + 1)} />
      ) : total === 0 ? (
        <EmptyState title="سفارشی ثبت نشده است">
          نخستین سفارش را از دکمهٔ «سفارش تازه» ثبت کنید.
        </EmptyState>
      ) : visibleItems.length === 0 ? (
        <>
          <EmptyState title="در این صفحه سفارشی مطابق فیلتر نیست">
            فیلتر روی همین صفحه اعمال شده است؛ برای ادامه، صفحه‌های بعدی را بدون پاک‌کردن فیلتر بررسی کنید.
          </EmptyState>
          <nav className={styles.pagination} aria-label="صفحه‌بندی سفارش‌ها">
            <button type="button" className="button button-secondary" onClick={() => setPage((current) => Math.max(1, current - 1))} disabled={page <= 1}>
              قبلی
            </button>
            <span>صفحهٔ {formatNumber(page)} از {formatNumber(pageCount)}</span>
            <button type="button" className="button button-secondary" onClick={() => setPage((current) => Math.min(pageCount, current + 1))} disabled={page >= pageCount}>
              بعدی
            </button>
          </nav>
        </>
      ) : (
        <>
          <div className={styles.tableWrap}>
            <table className={styles.table}>
              <thead>
                <tr>
                  <th>مشتری</th>
                  <th>تاریخ ثبت</th>
                  <th>وضعیت</th>
                  <th>اقلام</th>
                  <th>مبلغ</th>
                  <th><span className="visually-hidden">عملیات</span></th>
                </tr>
              </thead>
              <tbody>
                {visibleItems.map((order) => (
                  <tr key={order.id}>
                    <td data-label="مشتری">
                      <div className={styles.customerCell}>
                        <ShoppingCart aria-hidden="true" />
                        <div>
                          <strong>{order.customerName}</strong>
                          <small dir="ltr">{order.orderNumber}</small>
                        </div>
                      </div>
                    </td>
                    <td data-label="تاریخ ثبت">{formatDateTime(order.createdAt)}</td>
                    <td data-label="وضعیت">
                      <OrderStatusPill status={order.status} />
                    </td>
                    <td data-label="اقلام">{formatNumber(order.lineCount)}</td>
                    <td data-label="مبلغ">{formatAmount(order.total, order.currency)}</td>
                    <td data-label="عملیات">
                      <div className={styles.rowActions}>
                        <button type="button" className="button button-secondary" onClick={() => openDetails(order)}>
                          جزئیات و وضعیت
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <nav className={styles.pagination} aria-label="صفحه‌بندی سفارش‌ها">
            <button type="button" className="button button-secondary" onClick={() => setPage((current) => Math.max(1, current - 1))} disabled={page <= 1}>
              قبلی
            </button>
            <span>صفحهٔ {formatNumber(page)} از {formatNumber(pageCount)}</span>
            <button type="button" className="button button-secondary" onClick={() => setPage((current) => Math.min(pageCount, current + 1))} disabled={page >= pageCount}>
              بعدی
            </button>
          </nav>
        </>
      )}

      <SidePanel
        open={selected !== null}
        title="جزئیات سفارش"
        description={selected ? `سفارش ${selected.customerName}` : undefined}
        busy={statusBusy}
        onClose={() => setSelected(null)}
      >
        {selected && (
          <div className={styles.detail}>
            <dl className={styles.details}>
              <div><dt>مشتری</dt><dd>{selected.customerName}</dd></div>
              <div><dt>شماره سفارش</dt><dd dir="ltr" className={styles.mono}>{selected.orderNumber}</dd></div>
              <div><dt>تاریخ ثبت</dt><dd>{formatDateTime(selected.createdAt)}</dd></div>
              <div><dt>تعداد اقلام</dt><dd>{formatNumber(selected.lineCount)}</dd></div>
              <div><dt>هزینهٔ ارسال</dt><dd>{formatAmount(selected.shippingFee, selected.currency)}</dd></div>
              <div><dt>مبلغ کل</dt><dd><strong>{formatAmount(selected.total, selected.currency)}</strong></dd></div>
              <div>
                <dt>وضعیت فعلی</dt>
                <dd>
                  <OrderStatusPill status={selected.status} />
                </dd>
              </div>
            </dl>

            <div className={styles.invoiceAction}>
              {invoiceOrderId !== selected.id || invoiceLoading ? <span className="ds-muted" role="status">در حال بررسی فاکتور…</span>
                : invoiceError ? <span role="alert">بررسی فاکتور انجام نشد <button type="button" className="button button-secondary" onClick={() => setInvoiceRetry((retry) => retry + 1)}>تلاش مجدد</button></span>
                : invoice?.orderId === selected.id ? (
                <button type="button" className="button button-secondary" onClick={() => void openInvoice()} disabled={invoiceBusy}>
                  {invoiceBusy ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <FileDown aria-hidden="true" />}
                  دریافت فاکتور برای چاپ
                </button>
              ) : <span className="ds-muted">برای این سفارش فاکتور صادر نشده است.</span>}
            </div>

            {nextOrderStatuses(selected.status).length === 0 ? (
              <p className={styles.note} role="status">{orderStatusHint(selected.status)}</p>
            ) : (
              <form className={styles.statusForm} onSubmit={submitStatus} aria-label="تغییر وضعیت سفارش">
                <div className="field">
                  <label htmlFor="order-next-status">وضعیت تازه</label>
                  <select
                    id="order-next-status"
                    value={nextStatus}
                    onChange={(event) => setNextStatus(event.target.value)}
                    disabled={statusBusy}
                  >
                    {nextOrderStatuses(selected.status).map((status) => (
                      <option key={status} value={status}>{orderStatusLabel(status)}</option>
                    ))}
                  </select>
                  <span className="hint">{orderStatusHint(selected.status)}</span>
                </div>
                {statusError && <p className={styles.error} role="alert">{statusError}</p>}
                <button type="submit" className="button" disabled={statusBusy || !nextStatus}>
                  {statusBusy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
                  ثبت وضعیت
                </button>
              </form>
            )}

            <OrderFulfilmentPanel
              orderId={selected.id}
              onChanged={() => setRefreshKey((key) => key + 1)}
            />
          </div>
        )}
      </SidePanel>

      <SidePanel
        open={createOpen}
        title="سفارش تازه"
        description="ثبت سفارش از سوی کارشناس فروش با کلید یکتای تکرارناپذیر."
        busy={createBusy}
        onClose={requestCreateClose}
      >
        <form className={styles.createForm} onSubmit={submitCreate} aria-label="ثبت سفارش تازه" noValidate>
          <div className="field">
            <label htmlFor="order-customer">نام مشتری</label>
            <input
              id="order-customer"
              value={customerName}
              onChange={(event) => setCustomerName(event.target.value)}
              disabled={createBusy}
              placeholder="مثلاً مشتری حضوری"
            />
          </div>

          <div className="field">
            <label htmlFor="order-channel">کانال پرداخت</label>
            <select id="order-channel" value={channelId} onChange={(event) => setChannelId(event.target.value)} disabled={createBusy}>
              <option value="">بدون کانال پرداخت</option>
              {channels.map((channel) => (
                <option key={channel.id} value={channel.id}>{channel.name}</option>
              ))}
            </select>
            {channelsError && <span className="error">{channelsError}</span>}
            {!channelsError && channels.length === 0 && (
              <span className="hint">کانال پرداخت فعالی ثبت نشده است؛ سفارش بدون کانال ثبت می‌شود.</span>
            )}
          </div>

          <fieldset className={styles.fieldset}>
            <legend>افزودن کالا</legend>
            <div className={styles.productSearch}>
              <input
                value={productSearch}
                onChange={(event) => setProductSearch(event.target.value)}
                onKeyDown={(event) => {
                  if (event.key !== 'Enter') return;
                  event.preventDefault();
                  void searchProducts(productSearch.trim());
                }}
                placeholder="جست‌وجوی نام کالا"
                aria-label="جست‌وجوی کالا"
                disabled={createBusy}
              />
              <button type="button" className="button button-secondary" onClick={() => void searchProducts(productSearch.trim())} disabled={productsLoading || createBusy}>
                {productsLoading ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Search aria-hidden="true" />}
                جست‌وجو
              </button>
            </div>
            {productsError && <p className={styles.error} role="alert">{productsError}</p>}
            {!productsLoading && products.length === 0 && !productsError && (
              <p className={styles.note}>کالای منتشرشده‌ای برای انتخاب موجود نیست.</p>
            )}
            {products.length > 0 && (
              <div className={styles.addRow}>
                <label className="visually-hidden" htmlFor="order-product">کالا</label>
                <select id="order-product" value={selectedProductId} onChange={(event) => setSelectedProductId(event.target.value)} disabled={createBusy}>
                  {products.map((product) => (
                    <option key={product.id} value={product.id}>{product.name}</option>
                  ))}
                </select>
                <label className="visually-hidden" htmlFor="order-quantity">مقدار</label>
                <input
                  id="order-quantity"
                  value={quantity}
                  onChange={(event) => setQuantity(event.target.value)}
                  inputMode="numeric"
                  disabled={createBusy}
                />
                <button type="button" className="button button-secondary" onClick={addLine} disabled={createBusy}>
                  <Plus aria-hidden="true" />
                  افزودن
                </button>
              </div>
            )}
            {products.length > 0 && (
              <p className={styles.note}>
                مقدار باید عدد صحیح باشد؛ برای کالای وزنی، گرم و برای بسته‌ای، تعداد کامل.
              </p>
            )}
          </fieldset>

          {lines.length > 0 && (
            <div className={styles.lines}>
              <table>
                <thead>
                  <tr>
                    <th>کالا</th>
                    <th>مقدار</th>
                    <th>جمع</th>
                    <th><span className="visually-hidden">حذف</span></th>
                  </tr>
                </thead>
                <tbody>
                  {lines.map((line) => (
                    <tr key={line.productId}>
                      <td>{line.name}</td>
                      <td>{formatNumber(line.quantity)} {line.unitTitle}</td>
                      <td>{formatAmount(line.price * line.quantity, draftCurrency)}</td>
                      <td>
                        <button
                          type="button"
                          className="button button-ghost button-icon"
                          onClick={() => removeLine(line.productId)}
                          disabled={createBusy}
                          aria-label={`حذف ${line.name}`}
                        >
                          <Trash2 aria-hidden="true" />
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
              <p className={styles.total}>جمع اقلام: {formatAmount(draftTotal, draftCurrency)}</p>
            </div>
          )}

          <label className={styles.checkbox}>
            <input type="checkbox" checked={confirmOrder} onChange={(event) => setConfirmOrder(event.target.checked)} disabled={createBusy} />
            <span>ثبت به‌عنوان «در انتظار پرداخت» و رزرو موجودی</span>
          </label>
          <p className={styles.note}>
            اگر این گزینه خاموش باشد سفارش پیش‌نویس می‌ماند و موجودی رزرو نمی‌شود.
          </p>

          {createError && <p className={styles.error} role="alert">{createError}</p>}

          <div className={styles.formActions}>
            <button type="button" className="button button-secondary" onClick={requestCreateClose} disabled={createBusy}>
              انصراف
            </button>
            <button type="submit" className="button" disabled={createBusy}>
              {createBusy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
              ثبت سفارش
            </button>
          </div>
        </form>
      </SidePanel>

      <ConfirmDialog
        open={discardDraftOpen}
        title="پیش‌نویس سفارش تغییر کرده است"
        description="می‌خواهید به ویرایش ادامه دهید یا پیش‌نویس را دور بیندازید؟"
        cancelLabel="ادامهٔ ویرایش"
        confirmLabel="دور انداختن پیش‌نویس"
        onClose={closeDiscardDraftDialog}
        onConfirm={discardCreateDraft}
      />
    </div>
  );
}
