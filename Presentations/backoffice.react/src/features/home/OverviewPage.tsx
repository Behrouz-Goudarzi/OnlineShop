import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowLeft, Boxes, ClipboardList, Download, Hourglass, RefreshCw, ShoppingCart, Truck } from 'lucide-react';
import { useAuth } from '../../auth/AuthProvider';
import { canUseBackOffice } from '../../auth/permissions';
import { Button, Card, DataTable, DatePicker, EmptyState, StatTile, type Column } from '../../components/ds';
import { useToast } from '../../components/ui/ToastProvider';
import { getDashboardReport } from '../../api/resources/reports/actions/getDashboardReport';
import { downloadDashboardCsv } from '../../api/resources/reports/actions/downloadReportCsv';
import { getTopProducts } from '../../api/resources/reports/actions/getTopProducts';
import { listOrders } from '../../api/resources/orders/actions/listOrders';
import type { DashboardReport, TopProductRow } from '../../api/resources/reports/types';
import type { OrderListItem } from '../../api/resources/orders/types';
import { formatAmount, formatNumber } from '../../lib/format';
import { addDaysIso, toJalaliLabel, todayIso } from '../../lib/jalali';
import { saveBlob } from '../../lib/download';
import styles from './OverviewPage.module.css';

/** A short period-over-period delta. The tile keeps one number loud and one line quiet. */
function delta(
  current: number,
  previous: number | null | undefined
): { text: string; direction: 'up' | 'down' | 'flat' } | undefined {
  if (previous === null || previous === undefined) return undefined;
  if (previous === 0) {
    return current === 0
      ? { text: 'بی‌تغییر', direction: 'flat' }
      : { text: 'تازه در این بازه', direction: 'up' };
  }
  const change = Math.round(((current - previous) / previous) * 1000) / 10;
  if (change === 0) return { text: 'بی‌تغییر', direction: 'flat' };
  return {
    text: `${change > 0 ? '+' : ''}${formatNumber(change)}٪ نسبت به بازهٔ پیشین`,
    direction: change > 0 ? 'up' : 'down'
  };
}

function percent(rate: number): string {
  return `${formatNumber(Math.round(rate * 1000) / 10)}٪`;
}

const topColumns: Column<TopProductRow>[] = [
  { key: 'name', header: 'کالا', sortValue: (row) => row.name, render: (row) => row.name },
  {
    key: 'quantity',
    header: 'مقدار فروش',
    align: 'end',
    sortValue: (row) => row.quantity,
    render: (row) => formatNumber(Math.round(row.quantity * 1000) / 1000)
  },
  {
    key: 'revenue',
    header: 'درآمد',
    align: 'end',
    sortValue: (row) => row.revenue,
    render: (row) => formatAmount(row.revenue)
  }
];

const orderStatusLabels: Record<string, string> = {
  PendingPayment: 'در انتظار پرداخت', Paid: 'پرداخت‌شده', Processing: 'در حال آماده‌سازی',
  Shipped: 'ارسال‌شده', Delivered: 'تحویل‌شده', Canceled: 'لغوشده', Refunded: 'بازپرداخت‌شده'
};

const recentOrderColumns: Column<OrderListItem>[] = [
  { key: 'orderNumber', header: 'شماره سفارش', render: (row) => <Link to="/orders">{row.orderNumber}</Link> },
  { key: 'customer', header: 'مشتری', sortValue: (row) => row.customerName, render: (row) => row.customerName },
  { key: 'createdAt', header: 'زمان ثبت', sortValue: (row) => row.createdAt, render: (row) => toJalaliLabel(row.createdAt.slice(0, 10)) },
  { key: 'status', header: 'وضعیت', render: (row) => orderStatusLabels[row.status] ?? row.status },
  { key: 'total', header: 'مبلغ', align: 'end', sortValue: (row) => row.total, render: (row) => formatAmount(row.total, row.currency) }
];

/**
 * skill: card-and-layout / progress-indicators
 * The dashboard answers the questions a shop owner asks in the morning: how much did we sell,
 * what is waiting, and which goods moved. Every number comes from `/api/admin/reports/dashboard`,
 * never from a counter kept beside it, and every tile opens the list behind it.
 */
export function OverviewPage() {
  const { user } = useAuth();
  const { notify } = useToast();
  const backOffice = canUseBackOffice(user);

  const [from, setFrom] = useState(() => addDaysIso(todayIso(), -29));
  const [to, setTo] = useState(() => todayIso());
  const [report, setReport] = useState<DashboardReport | null>(null);
  const [reportReceivedAt, setReportReceivedAt] = useState<string | null>(null);
  const [reportRefreshError, setReportRefreshError] = useState<string | null>(null);
  const [top, setTop] = useState<TopProductRow[]>([]);
  const [recentOrders, setRecentOrders] = useState<OrderListItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [downloading, setDownloading] = useState(false);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    if (!backOffice) return;
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    Promise.allSettled([
      getDashboardReport({ from, to, compare: true }, controller.signal),
      getTopProducts({ from, to, take: 7 }, controller.signal),
      listOrders({ page: 1, pageSize: 5 }, controller.signal)
    ])
      .then(([dashboardResult, productsResult, ordersResult]) => {
        if (controller.signal.aborted) return;
        if (dashboardResult.status === 'fulfilled') {
          setReport(dashboardResult.value);
          setReportReceivedAt(new Date(Date.now()).toISOString());
          setReportRefreshError(null);
        } else if (!(dashboardResult.reason instanceof DOMException && dashboardResult.reason.name === 'AbortError')) {
          setReportRefreshError(dashboardResult.reason instanceof Error && dashboardResult.reason.message
            ? dashboardResult.reason.message
            : 'دریافت گزارش انجام نشد.');
        }
        if (productsResult.status === 'fulfilled') setTop(productsResult.value);
        if (ordersResult.status === 'fulfilled') setRecentOrders(ordersResult.value.items);

        const failure = [dashboardResult, productsResult, ordersResult].find((result) =>
          result.status === 'rejected' && !(result.reason instanceof DOMException && result.reason.name === 'AbortError')
        );
        if (failure?.status === 'rejected') {
          setError(failure.reason instanceof Error && failure.reason.message
            ? failure.reason.message
            : 'بارگذاری نمای کلی انجام نشد.');
        }
      })
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری نمای کلی انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [backOffice, from, to, refreshKey]);

  const download = async () => {
    setDownloading(true);
    try {
      const blob = await downloadDashboardCsv({ from, to });
      saveBlob(blob, `sales-kpi-${from}_${to}.csv`);
      notify('گزارش شاخص‌ها دانلود شد.', 'success');
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'دانلود گزارش انجام نشد.', 'error');
    } finally {
      setDownloading(false);
    }
  };

  if (!backOffice) {
    return (
      <div className="page">
        <section className={styles.hero}>
          <span className={styles.heroIcon} aria-hidden="true"><Boxes /></span>
          <div>
            <h2>میز کار انبار</h2>
            <p>از بخش انبار، موجودی، رسیدهای خرید و اصلاح موجودی را مدیریت کنید.</p>
            <Link to="/inventory" className="button">رفتن به انبار</Link>
          </div>
        </section>
      </div>
    );
  }

  const current = report?.current;
  const previous = report?.previous ?? undefined;

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>سلام، {user?.displayName || 'همکار گرامی'}</h1>
          <p>
            {report
              ? `بازهٔ ${toJalaliLabel(report.from)} تا ${toJalaliLabel(report.to)}`
              : 'خلاصهٔ وضعیت فروشگاه از دادهٔ واقعی سفارش‌ها.'}
          </p>
        </div>
        <div className={styles.headerActions}>
          <Button
            icon={<Download size={18} aria-hidden="true" />}
            onClick={download}
            loading={downloading}
          >
            دانلود CSV
          </Button>
          <Button
            variant="primary"
            icon={<RefreshCw size={18} aria-hidden="true" />}
            onClick={() => setRefreshKey((key) => key + 1)}
            loading={loading}
          >
            به‌روزرسانی
          </Button>
        </div>
      </header>

      <Card title="بازهٔ گزارش" variant="glass">
        <div className={styles.range}>
          <DatePicker label="از تاریخ" value={from} onChange={setFrom} />
          <DatePicker label="تا تاریخ" value={to} onChange={setTo} />
        </div>
      </Card>

      {error && (
        <p className={styles.error} role="alert">
          {reportRefreshError ? `به‌روزرسانی گزارش ناموفق بود: ${reportRefreshError}` : error}
        </p>
      )}

      {report && reportReceivedAt && (
        <p className={styles.muted}>
          آخرین دریافت موفق: <time dateTime={reportReceivedAt}>{new Date(reportReceivedAt).toLocaleString('fa-IR', { dateStyle: 'short', timeStyle: 'short' })}</time>
        </p>
      )}

      <section className={styles.kpis} aria-label="شاخص‌های فروش">
        <Link className={styles.kpiLink} to="/orders">
          <StatTile
            label="درآمد (پرداخت‌شده)"
            value={loading || !current ? '…' : formatAmount(current.revenue, report?.currency)}
            delta={delta(current?.revenue ?? 0, previous?.revenue)}
          />
        </Link>
        <Link className={styles.kpiLink} to="/orders">
          <StatTile
            label="تعداد سفارش"
            value={loading || !current ? '…' : formatNumber(current.orders)}
            delta={delta(current?.orders ?? 0, previous?.orders)}
          />
        </Link>
        <Link className={styles.kpiLink} to="/orders?status=Paid">
          <StatTile
            label="سفارش پرداخت‌شده"
            value={loading || !current ? '…' : formatNumber(current.paidOrders)}
            delta={delta(current?.paidOrders ?? 0, previous?.paidOrders)}
          />
        </Link>
        <Link className={styles.kpiLink} to="/orders">
          <StatTile
            label="میانگین ارزش سفارش"
            value={loading || !current ? '…' : formatAmount(current.averageOrderValue, report?.currency)}
            delta={delta(current?.averageOrderValue ?? 0, previous?.averageOrderValue)}
          />
        </Link>
        <Link className={styles.kpiLink} to="/reports">
          <StatTile
            label="نرخ تبدیل"
            value={loading || !current ? '…' : percent(current.conversionRate)}
            delta={delta(current?.conversionRate ?? 0, previous?.conversionRate)}
          />
        </Link>
        <Link className={styles.kpiLink} to="/orders?status=Refunded">
          <StatTile
            label="مرجوع‌شده"
            value={loading || !current ? '…' : formatNumber(current.refunded)}
            delta={delta(current?.refunded ?? 0, previous?.refunded)}
          />
        </Link>
      </section>

      <Card title="مقایسهٔ درآمد دو بازه" variant="glass">
        {current && previous ? (
          <div className={styles.revenueCompare} role="group" aria-label="مقایسه درآمد پرداخت‌شده در بازه جاری و پیشین">
            <p className={styles.muted}>
              {current.revenue > previous.revenue
                ? `بیشترین درآمد مربوط به این بازه است: ${formatAmount(current.revenue, report.currency)}`
                : current.revenue < previous.revenue
                  ? `بیشترین درآمد مربوط به بازهٔ پیشین است: ${formatAmount(previous.revenue, report.currency)}`
                  : `درآمد دو بازه برابر است: ${formatAmount(current.revenue, report.currency)}`}
            </p>
            <div className={styles.revenueCompareRow}>
              <span>این بازه <small>{report ? `${toJalaliLabel(report.from)} تا ${toJalaliLabel(report.to)}` : ''}</small></span>
              <strong>{formatAmount(current.revenue, report?.currency)}</strong>
              <div className={styles.revenueTrack}><span style={{ width: `${Math.max(3, Math.min(100, current.revenue / Math.max(current.revenue, previous.revenue, 1) * 100))}%` }} /></div>
            </div>
            <div className={styles.revenueCompareRow}>
              <span>بازهٔ پیشین</span>
              <strong>{formatAmount(previous.revenue, report?.currency)}</strong>
              <div className={styles.revenueTrack}><span className={styles.revenueTrackPrevious} style={{ width: `${Math.max(3, Math.min(100, previous.revenue / Math.max(current.revenue, previous.revenue, 1) * 100))}%` }} /></div>
            </div>
          </div>
        ) : <p className={styles.muted} role="status">برای نمایش مقایسه، گزارش و بازهٔ قبلی را بارگذاری کنید.</p>}
      </Card>

      <Card title="اقدام‌های در انتظار" variant="glass">
        <ul className={styles.pending}>
          <li>
            <Link to="/orders?status=PendingPayment">
              <span className={styles.pendingIcon} aria-hidden="true"><Hourglass /></span>
              <span>
                <strong>در انتظار پرداخت</strong>
                <small>سفارش‌هایی که مشتری پرداختشان را کامل نکرده است.</small>
              </span>
              <strong className={styles.pendingCount}>{loading || !current ? '…' : formatNumber(current.pendingPayment)}</strong>
            </Link>
          </li>
          <li>
            <Link to="/orders?status=Paid">
              <span className={styles.pendingIcon} aria-hidden="true"><Truck /></span>
              <span>
                <strong>آمادهٔ ارسال</strong>
                <small>پرداخت‌شده و منتظر بسته‌بندی و ارسال.</small>
              </span>
              <strong className={styles.pendingCount}>{loading || !current ? '…' : formatNumber(current.awaitingShipment)}</strong>
            </Link>
          </li>
          <li>
            <Link to="/returns">
              <span className={styles.pendingIcon} aria-hidden="true"><ClipboardList /></span>
              <span>
                <strong>درخواست‌های مرجوعی</strong>
                <small>صف بازگشت کالا با بررسی کارشناس.</small>
              </span>
              <ArrowLeft aria-hidden="true" />
            </Link>
          </li>
          <li>
            <Link to="/orders?status=Canceled">
              <span className={styles.pendingIcon} aria-hidden="true"><ShoppingCart /></span>
              <span>
                <strong>لغو‌شده در این بازه</strong>
                <small>برای بررسی علت لغو و بازیابی سبد.</small>
              </span>
              <strong className={styles.pendingCount}>{loading || !current ? '…' : formatNumber(current.canceled)}</strong>
            </Link>
          </li>
        </ul>
      </Card>

      <Card title="پرفروش‌ترین کالاها" variant="glass" actions={<Link to="/reports" className={styles.panelLink}>گزارش کامل</Link>}>
        <DataTable
          caption="پرفروش‌ترین کالاها در بازهٔ گزارش"
          columns={topColumns}
          rows={top}
          rowKey={(row) => row.productId}
          loading={loading}
          columnChooser
          empty={
            <EmptyState
              title="در این بازه فروشی ثبت نشده"
              description="بازهٔ دیگری را انتخاب کنید یا منتظر ثبت اولین پرداخت بمانید."
            />
          }
        />
      </Card>

      <Card title="آخرین سفارش‌ها" variant="glass" actions={<Link to="/orders" className={styles.panelLink}>همهٔ سفارش‌ها</Link>}>
        <DataTable
          caption="پنج سفارش ثبت‌شدهٔ اخیر"
          columns={recentOrderColumns}
          rows={recentOrders}
          rowKey={(row) => row.id}
          loading={loading}
          columnChooser
          empty={<EmptyState title="هنوز سفارشی ثبت نشده" description="پس از ثبت سفارش، آخرین موارد در این بخش نمایش داده می‌شوند." />}
        />
      </Card>

      {report && report.notes.length > 0 && (
        <Card title="یادداشت‌های گزارش" variant="glass">
          <ul className={styles.notes}>
            {report.notes.map((note) => <li key={note}>{note}</li>)}
          </ul>
        </Card>
      )}
    </div>
  );
}

