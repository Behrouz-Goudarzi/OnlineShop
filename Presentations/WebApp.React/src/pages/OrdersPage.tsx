import { useState } from 'react';
import { Link } from 'react-router-dom';
import { listOrders } from '../api/resources/orders/actions/listOrders';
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

  return (
    <>
      <Seo title="سفارش‌های من | فروشگاه" noIndex />
      <header className="page-heading">
        <p className="eyebrow">حساب من</p>
        <h1>سفارش‌های من</h1>
      </header>

      {orders.loading ? <PageSkeleton rows={3} /> : null}
      {orders.error ? <ErrorState message={orders.error} onRetry={orders.reload} /> : null}
      {orders.data && orders.data.items.length === 0 ? (
        <EmptyState title="هنوز سفارشی ثبت نکرده‌اید." description="اولین خرید خود را از فروشگاه انجام دهید." />
      ) : null}
      {orders.data && orders.data.items.length > 0 ? (
        <>
          <div className="table-scroll">
            <table className="data-table">
              <thead>
                <tr>
                  <th>شماره سفارش</th>
                  <th>تاریخ</th>
                  <th>وضعیت</th>
                  <th>تعداد اقلام</th>
                  <th>مبلغ</th>
                </tr>
              </thead>
              <tbody>
                {orders.data.items.map((order) => (
                  <tr key={order.id}>
                    <td dir="ltr">{order.id}</td>
                    <td>{new Date(order.createdAt).toLocaleDateString('fa-IR')}</td>
                    <td>{statusNames[order.status] ?? order.status}</td>
                    <td>{order.lineCount}</td>
                    <td>{formatMoney(order.total, order.currency)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination page={page} pageSize={PAGE_SIZE} totalCount={orders.data.totalCount} onChange={setPage} />
        </>
      ) : null}
      <p className="muted">
        برای مشاهده جزئیات هر سفارش با پشتیبانی تماس بگیرید یا به <Link className="text-link" to="/pages/contact">صفحه تماس</Link> بروید.
      </p>
    </>
  );
}
