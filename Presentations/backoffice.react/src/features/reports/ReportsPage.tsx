import { useCallback, useEffect, useState } from 'react';
import { BarChart3, RefreshCw } from 'lucide-react';
import { listOrders } from '../../api/resources/orders/actions/listOrders';
import type { OrderListItem } from '../../api/resources/orders/types';
import { listShippingMethods } from '../../api/resources/shipping/actions/listShippingMethods';
import type { ShippingMethodItem } from '../../api/resources/shipping/types';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { formatAmount, formatNumber } from '../../lib/format';
import { orderStatusLabel, orderStatusTone } from '../../lib/orderStatus';
import { summarizeOrders, summarizeShippingMethods } from './orderAnalytics';
import styles from './ReportsPage.module.css';

const pageSize = 100;
const maxPages = 5;

async function loadOrderWindow(signal: AbortSignal): Promise<{ orders: OrderListItem[]; totalCount: number }> {
  const orders: OrderListItem[] = [];
  let totalCount = 0;
  for (let page = 1; page <= maxPages; page += 1) {
    const result = await listOrders({ page, pageSize }, signal);
    totalCount = result.totalCount;
    orders.push(...result.items);
    if (result.items.length < pageSize || orders.length >= totalCount) break;
  }
  return { orders, totalCount };
}

export function ReportsPage() {
  const [orders, setOrders] = useState<OrderListItem[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [methods, setMethods] = useState<ShippingMethodItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    Promise.all([loadOrderWindow(controller.signal), listShippingMethods(controller.signal)])
      .then(([window, methodRows]) => {
        setOrders(window.orders);
        setTotalCount(window.totalCount);
        setMethods(methodRows);
      })
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری گزارش‌ها انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [refreshKey]);

  const refresh = useCallback(() => setRefreshKey((key) => key + 1), []);

  const analytics = summarizeOrders(orders);
  const methodUsage = summarizeShippingMethods(orders);
  const peakDay = Math.max(1, ...analytics.daily.map((bucket) => bucket.count));
  const methodName = (id: string | null) =>
    id ? methods.find((method) => method.id === id)?.name ?? 'روش حذف‌شده' : 'بدون روش ارسال';

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>گزارش‌ها</h1>
          <p>
            همهٔ اعداد از سفارش‌های واقعی API محاسبه می‌شوند. این صفحه تا {formatNumber(maxPages * pageSize)} سفارش آخر را می‌خواند.
          </p>
        </div>
        <button type="button" className="button button-secondary" onClick={refresh}>
          <RefreshCw aria-hidden="true" />
          به‌روزرسانی
        </button>
      </header>

      {loading ? (
        <PageLoading label="در حال محاسبهٔ گزارش‌ها…" />
      ) : error ? (
        <PageError message={error} onRetry={refresh} />
      ) : orders.length === 0 ? (
        <EmptyState title="سفارشی برای گزارش نیست">وقتی سفارش ثبت شود، گزارش‌ها ساخته می‌شوند.</EmptyState>
      ) : (
        <div className={styles.stack}>
          <p className={styles.note}>
            نمونهٔ خوانده‌شده: {formatNumber(orders.length)} سفارش از مجموع {formatNumber(totalCount)} سفارش.
            {orders.length < totalCount && ' برای پنجرهٔ بزرگ‌تر، صفحه‌بندی سفارش‌ها را ببینید.'}
          </p>

          <section className={styles.kpis} aria-label="شاخص‌های کلیدی">
            <div className={styles.kpi}>
              <span className={styles.kpiLabel}>سفارش در نمونه</span>
              <strong>{formatNumber(analytics.orderCount)}</strong>
            </div>
            <div className={styles.kpi}>
              <span className={styles.kpiLabel}>جمع مبلغ سفارش‌ها</span>
              <strong>{formatAmount(analytics.revenue, orders[0]?.currency)}</strong>
            </div>
            <div className={styles.kpi}>
              <span className={styles.kpiLabel}>میانگین هر سفارش</span>
              <strong>{formatAmount(analytics.averageOrderValue, orders[0]?.currency)}</strong>
            </div>
            <div className={styles.kpi}>
              <span className={styles.kpiLabel}>مجموع سفارش‌های سامانه</span>
              <strong>{formatNumber(totalCount)}</strong>
            </div>
          </section>

          <section className={styles.card}>
            <h2 className={styles.cardTitle}>
              <BarChart3 aria-hidden="true" />
              سفارش‌های ۱۴ روز اخیر
            </h2>
            <div className={styles.chart} role="img" aria-label="نمودار تعداد سفارش روزانه در دو هفتهٔ گذشته">
              {analytics.daily.map((bucket) => (
                <div key={bucket.day} className={styles.barColumn}>
                  <span className={styles.barValue}>{bucket.count > 0 ? formatNumber(bucket.count) : ''}</span>
                  <span
                    className={styles.bar}
                    style={{ height: `${Math.max(4, Math.round((bucket.count / peakDay) * 100))}%` }}
                    title={`${bucket.day}: ${formatNumber(bucket.count)} سفارش`}
                  />
                  <span className={styles.barLabel}>{bucket.day.slice(8)}</span>
                </div>
              ))}
            </div>
          </section>

          <section className={styles.card}>
            <h2 className={styles.cardTitle}>تفکیک وضعیت</h2>
            <div className={styles.tableWrap}>
              <table className={styles.table}>
                <thead>
                  <tr>
                    <th>وضعیت</th>
                    <th>تعداد</th>
                    <th>جمع مبلغ</th>
                  </tr>
                </thead>
                <tbody>
                  {analytics.statuses.map((entry) => (
                    <tr key={entry.status}>
                      <td data-label="وضعیت">
                        <span className={`${styles.badge} ${styles[orderStatusTone(entry.status)]}`}>
                          {orderStatusLabel(entry.status)}
                        </span>
                      </td>
                      <td data-label="تعداد">{formatNumber(entry.count)}</td>
                      <td data-label="جمع مبلغ">{formatAmount(entry.amount, orders[0]?.currency)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>

          <section className={styles.card}>
            <h2 className={styles.cardTitle}>استفاده از روش‌های ارسال</h2>
            <div className={styles.tableWrap}>
              <table className={styles.table}>
                <thead>
                  <tr>
                    <th>روش</th>
                    <th>تعداد سفارش</th>
                    <th>جمع هزینهٔ ارسال</th>
                  </tr>
                </thead>
                <tbody>
                  {methodUsage.map((entry) => (
                    <tr key={entry.methodId ?? 'none'}>
                      <td data-label="روش">{methodName(entry.methodId)}</td>
                      <td data-label="تعداد سفارش">{formatNumber(entry.count)}</td>
                      <td data-label="جمع هزینهٔ ارسال">{formatAmount(entry.amount, orders[0]?.currency)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        </div>
      )}
    </div>
  );
}
