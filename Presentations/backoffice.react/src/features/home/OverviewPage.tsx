import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowLeft, Boxes, ClipboardList, RefreshCw, ShoppingCart, Wallet } from 'lucide-react';
import { useAuth } from '../../auth/AuthProvider';
import { canUseBackOffice } from '../../auth/permissions';
import { listOrders } from '../../api/resources/orders/actions/listOrders';
import type { OrderListItem } from '../../api/resources/orders/types';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import { formatAmount, formatDateTime, formatNumber } from '../../lib/format';
import { orderStatusLabel, orderStatusTone } from '../../lib/orderStatus';
import styles from './OverviewPage.module.css';

interface Snapshot {
  orders: OrderListItem[];
  orderCount: number;
  productCount: number;
  publishedProducts: number;
}

export function OverviewPage() {
  const { user } = useAuth();
  const backOffice = canUseBackOffice(user);
  const [snapshot, setSnapshot] = useState<Snapshot | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    if (!backOffice) return;
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    Promise.all([
      listOrders({ page: 1, pageSize: 6 }, controller.signal),
      listProducts({ page: 1, pageSize: 100 }, controller.signal)
    ])
      .then(([orderPage, productPage]) => {
        setSnapshot({
          orders: orderPage.items,
          orderCount: orderPage.totalCount,
          productCount: productPage.totalCount,
          publishedProducts: productPage.items.filter((product) => product.status === 'Published').length
        });
      })
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری نمای کلی انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [backOffice, refreshKey]);

  const recentRevenue = snapshot?.orders.reduce((sum, order) => sum + order.total, 0) ?? 0;

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>سلام، {user?.displayName || 'همکار گرامی'}</h1>
          <p>خلاصهٔ وضعیت فروشگاه از دادهٔ واقعی سفارش‌ها و کاتالوگ.</p>
        </div>
        {backOffice && (
          <button type="button" className="button button-secondary" onClick={() => setRefreshKey((key) => key + 1)}>
            <RefreshCw aria-hidden="true" />
            به‌روزرسانی
          </button>
        )}
      </header>

      {!backOffice ? (
        <section className={styles.hero}>
          <span className={styles.heroIcon} aria-hidden="true"><Boxes /></span>
          <div>
            <h2>میز کار انبار</h2>
            <p>از بخش انبار، موجودی، رسیدهای خرید و اصلاح موجودی را مدیریت کنید.</p>
            <Link to="/inventory" className="button">رفتن به انبار</Link>
          </div>
        </section>
      ) : (
        <>
          <section className={styles.kpis} aria-label="شاخص‌های فروشگاه">
            <div className={styles.kpi}>
              <span className={styles.kpiIcon} aria-hidden="true"><ShoppingCart /></span>
              <span className={styles.kpiLabel}>کل سفارش‌ها</span>
              <strong>{loading ? '…' : formatNumber(snapshot?.orderCount ?? 0)}</strong>
            </div>
            <div className={styles.kpi}>
              <span className={styles.kpiIcon} aria-hidden="true"><Wallet /></span>
              <span className={styles.kpiLabel}>جمع ۶ سفارش آخر</span>
              <strong>{loading ? '…' : formatAmount(recentRevenue, snapshot?.orders[0]?.currency)}</strong>
            </div>
            <div className={styles.kpi}>
              <span className={styles.kpiIcon} aria-hidden="true"><ClipboardList /></span>
              <span className={styles.kpiLabel}>کل محصولات</span>
              <strong>{loading ? '…' : formatNumber(snapshot?.productCount ?? 0)}</strong>
            </div>
            <div className={styles.kpi}>
              <span className={styles.kpiIcon} aria-hidden="true"><Boxes /></span>
              <span className={styles.kpiLabel}>منتشرشده (۱۰۰ مورد آخر)</span>
              <strong>{loading ? '…' : formatNumber(snapshot?.publishedProducts ?? 0)}</strong>
            </div>
          </section>

          {error && <p className={styles.error} role="alert">{error}</p>}

          <section className={styles.panel}>
            <div className={styles.panelHead}>
              <h2>آخرین سفارش‌ها</h2>
              <Link to="/orders" className={styles.panelLink}>همهٔ سفارش‌ها</Link>
            </div>
            {loading ? (
              <p className={styles.muted}>در حال بارگذاری…</p>
            ) : !snapshot || snapshot.orders.length === 0 ? (
              <p className={styles.muted}>هنوز سفارشی ثبت نشده است.</p>
            ) : (
              <ul className={styles.orderList}>
                {snapshot.orders.map((order) => (
                  <li key={order.id}>
                    <div>
                      <strong>{order.customerName}</strong>
                      <span className={styles.muted}>{formatDateTime(order.createdAt)}</span>
                    </div>
                    <span className={`${styles.badge} ${styles[orderStatusTone(order.status)]}`}>
                      {orderStatusLabel(order.status)}
                    </span>
                    <strong className={styles.amount}>{formatAmount(order.total, order.currency)}</strong>
                  </li>
                ))}
              </ul>
            )}
          </section>

          <section className={styles.links} aria-label="دسترسی سریع">
            <Link to="/catalog/new" className={styles.linkCard}>
              <span>افزودن محصول</span>
              <small>ساخت کالای تازه در کاتالوگ</small>
              <ArrowLeft aria-hidden="true" />
            </Link>
            <Link to="/orders" className={styles.linkCard}>
              <span>سفارش‌ها</span>
              <small>پیگیری و تغییر وضعیت سفارش</small>
              <ArrowLeft aria-hidden="true" />
            </Link>
            <Link to="/inventory" className={styles.linkCard}>
              <span>انبار</span>
              <small>موجودی، رسید خرید و اصلاح</small>
              <ArrowLeft aria-hidden="true" />
            </Link>
            <Link to="/reports" className={styles.linkCard}>
              <span>گزارش‌ها</span>
              <small>فروش، وضعیت و روش ارسال</small>
              <ArrowLeft aria-hidden="true" />
            </Link>
          </section>
        </>
      )}
    </div>
  );
}
