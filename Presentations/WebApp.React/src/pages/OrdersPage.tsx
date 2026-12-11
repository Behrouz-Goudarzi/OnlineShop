import { Fragment, useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { errorMessage } from '../api/errors';
import { getOrder, type OrderDetail } from '../api/resources/orders/actions/getOrder';
import { downloadInvoicePdf } from '../api/resources/orders/actions/downloadInvoicePdf';
import { listInvoices, type CustomerInvoiceRow } from '../api/resources/orders/actions/listInvoices';
import { listOrders } from '../api/resources/orders/actions/listOrders';
import { listPaymentChannels } from '../api/resources/payments/actions/listPaymentChannels';
import { startPayment } from '../api/resources/payments/actions/startPayment';
import { Button } from '../components/ui/Button';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Pagination } from '../components/ui/Pagination';
import { formatMoney } from '../components/ui/Price';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';

const PAGE_SIZE = 10;

const statusNames: Record<string, string> = {
  Draft: 'پیش‌نویس',
  PendingPayment: 'در انتظار پرداخت',
  Paid: 'پرداخت‌شده',
  Expired: 'منقضی',
  Canceled: 'لغوشده',
  Refunded: 'بازگشت وجه'
};

export function OrdersPage() {
  const [page, setPage] = useState(1);
  const orders = useAsync((signal) => listOrders(page, PAGE_SIZE, signal), [page]);
  const [paying, setPaying] = useState<string | null>(null);
  const paymentInFlight = useRef<string | null>(null);
  const [payError, setPayError] = useState<string | null>(null);
  const [invoiceError, setInvoiceError] = useState<string | null>(null);
  const [invoices, setInvoices] = useState<CustomerInvoiceRow[]>([]);
  const [downloading, setDownloading] = useState<string | null>(null);
  const [orderDetail, setOrderDetail] = useState<{ orderId: string; loading: boolean; data?: OrderDetail; error?: string } | null>(null);
  const detailRequest = useRef<AbortController | null>(null);

  // The invoice of each paid order. A missing list is not an error the customer can act on, so a
  // failure here leaves the column empty instead of blocking the page.
  useEffect(() => {
    const controller = new AbortController();
    listInvoices(controller.signal)
      .then(setInvoices)
      .catch(() => undefined);
    return () => {
      controller.abort();
      detailRequest.current?.abort();
    };
  }, []);

  const invoiceFor = (orderId: string) => invoices.find((invoice) => invoice.orderId === orderId);

  async function loadOrderDetails(orderId: string) {
    detailRequest.current?.abort();
    const controller = new AbortController();
    detailRequest.current = controller;
    setOrderDetail({ orderId, loading: true });
    try {
      const data = await getOrder(orderId, controller.signal);
      if (detailRequest.current === controller) setOrderDetail({ orderId, loading: false, data });
    } catch (failure) {
      if (controller.signal.aborted) return;
      if (detailRequest.current === controller) setOrderDetail({ orderId, loading: false, error: errorMessage(failure) });
    }
  }

  function toggleOrderDetails(orderId: string) {
    if (orderDetail?.orderId === orderId) {
      detailRequest.current?.abort();
      detailRequest.current = null;
      setOrderDetail(null);
      return;
    }
    void loadOrderDetails(orderId);
  }

  async function downloadInvoice(invoiceId: string, number: string) {
    if (downloading) return;
    setInvoiceError(null);
    setDownloading(invoiceId);
    try {
      const blob = await downloadInvoicePdf(invoiceId);
      const url = URL.createObjectURL(blob);
      const anchor = document.createElement('a');
      anchor.href = url;
      anchor.download = `invoice-${number}.pdf`;
      document.body.append(anchor);
      anchor.click();
      anchor.remove();
      URL.revokeObjectURL(url);
    } catch (failure) {
      setInvoiceError(`\u062f\u0631\u06cc\u0627\u0641\u062a \u0641\u0627\u06a9\u062a\u0648\u0631 \u0646\u0627\u0645\u0648\u0641\u0642 \u0628\u0648\u062f: ${errorMessage(failure)}`);
    } finally {
      setDownloading(null);
    }
  }

  async function pay(orderId: string) {
    if (paymentInFlight.current !== null) return;
    paymentInFlight.current = orderId;
    setPayError(null);
    setPaying(orderId);
    try {
      const channels = await listPaymentChannels();
      const channel = channels.find((item) => item.kind === 'OnlineGateway');
      if (!channel) {
        setPayError('روش پرداخت آنلاین فعالی ثبت نشده است. با پشتیبانی تماس بگیرید.');
        return;
      }
      const payment = await startPayment(orderId, channel.id);
      if (payment.redirectUrl) window.location.assign(payment.redirectUrl);
      else if (payment.status === 'paid') {
        setPayError(null);
        orders.reload();
      } else setPayError('تلاش پرداخت قبلی ناموفق بوده است. برای شروع دوباره اقدام کنید.');
    } catch (failure) {
      setPayError(errorMessage(failure));
    } finally {
      paymentInFlight.current = null;
      setPaying(null);
    }
  }

  return (
    <>
      <Seo title="سفارش‌های من | فروشگاه" noIndex />
      <header className="page-heading">
        <p className="eyebrow">حساب من</p>
        <h1>سفارش‌های من</h1>
      </header>

      {orders.loading ? <PageSkeleton rows={3} /> : null}
      {orders.error ? <ErrorState message={orders.error} onRetry={orders.reload} /> : null}
      {payError ? <p className="inline-error" role="alert">{payError}</p> : null}
      {invoiceError ? <p className="inline-error" role="alert">{invoiceError}</p> : null}
      {orders.data && orders.data.items.length === 0 ? (
        <EmptyState title="هنوز سفارشی ثبت نکرده‌اید." description="اولین خرید خود را از فروشگاه انجام دهید." />
      ) : null}
      {orders.data && orders.data.items.length > 0 ? (
        <>
          <div className="table-scroll">
            <table className="data-table" aria-label="سفارش‌های من">
              <thead>
                <tr>
                  <th>شماره سفارش</th>
                  <th>تاریخ</th>
                  <th>وضعیت</th>
                  <th>تعداد اقلام</th>
                  <th>مبلغ</th>
                  <th>پرداخت</th>
                  <th>فاکتور</th>
                  <th>جزئیات</th>
                </tr>
              </thead>
              <tbody>
                {orders.data.items.map((order) => (
                  <Fragment key={order.id}>
                  <tr>
                    <th scope="row"><bdi>{order.orderNumber}</bdi></th>
                    <td>{new Date(order.createdAt).toLocaleDateString('fa-IR')}</td>
                    <td>{statusNames[order.status] ?? order.status}</td>
                    <td>{order.lineCount}</td>
                    <td>{formatMoney(order.total, order.currency)}</td>
                    <td>
                      {order.status === 'PendingPayment' ? (
                        <Button variant="secondary" loading={paying === order.id} onClick={() => pay(order.id)}>
                          پرداخت
                        </Button>
                      ) : (
                        <span className="muted">—</span>
                      )}
                    </td>
                    <td>
                      {invoiceFor(order.id) ? (
                        <Button
                          variant="ghost"
                          loading={downloading === invoiceFor(order.id)?.id}
                          onClick={() => {
                            const invoice = invoiceFor(order.id);
                            if (invoice) void downloadInvoice(invoice.id, invoice.number);
                          }}
                        >
                          دریافت PDF
                        </Button>
                      ) : (
                        <span className="muted">—</span>
                      )}
                    </td>
                    <td><Button variant="secondary" aria-expanded={orderDetail?.orderId === order.id} aria-controls={orderDetail?.orderId === order.id ? `order-detail-${order.id}` : undefined} onClick={() => void toggleOrderDetails(order.id)}>
                      {orderDetail?.orderId === order.id ? 'بستن جزئیات' : `جزئیات ${order.orderNumber}`}
                    </Button></td>
                  </tr>
                  {orderDetail?.orderId === order.id ? <tr><td colSpan={8} id={`order-detail-${order.id}`}>
                    {orderDetail.loading ? <PageSkeleton rows={2} /> : null}
                    {orderDetail.error ? <ErrorState message={orderDetail.error} onRetry={() => void loadOrderDetails(order.id)} /> : null}
                    {orderDetail.data ? <section className="order-detail-surface" aria-label={`جزئیات سفارش ${order.orderNumber}`}>
                      <h2>سفارش <bdi>{orderDetail.data.orderNumber}</bdi></h2>
                      <p>وضعیت: {orderDetail.data.statusTitle}</p>
                      <ul>{orderDetail.data.lines.map((line) => <li key={line.productId}>
                        {line.productName} — {line.quantity.toLocaleString('fa-IR')} — {formatMoney(line.total, orderDetail.data?.currency)}
                      </li>)}</ul>
                      <Link className="text-link" to={`/returns?orderId=${encodeURIComponent(order.id)}`}>درخواست مرجوعی</Link>
                    </section> : null}
                  </td></tr> : null}
                  </Fragment>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination page={page} pageSize={PAGE_SIZE} totalCount={orders.data.totalCount} onChange={setPage} />
        </>
      ) : null}
      <p className="muted">
        کالایی مشکل داشته؟ <Link className="text-link" to="/returns">درخواست مرجوعی</Link> ثبت کنید. برای سایر موارد با{' '}
        <Link className="text-link" to="/contact">پشتیبانی</Link> در تماس باشید.
      </p>
    </>
  );
}
