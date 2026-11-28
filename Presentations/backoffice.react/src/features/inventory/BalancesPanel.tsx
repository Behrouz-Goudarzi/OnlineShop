import { useEffect, useMemo, useState } from 'react';
import { CircleAlert, CircleCheck } from 'lucide-react';
import { listStockBalances } from '../../api/resources/inventory/actions/listStockBalances';
import { listStockAvailability } from '../../api/resources/inventory/actions/listStockAvailability';
import type { StockAvailabilityItem, StockBalanceItem } from '../../api/resources/inventory/types';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { formatNumber } from '../../lib/format';
import type { InventoryLookups } from './lookups';
import styles from './InventoryPage.module.css';

interface BalancesPanelProps {
  lookups: InventoryLookups;
  productNames: Record<string, string>;
  refreshKey: number;
}

export function BalancesPanel({ lookups, productNames, refreshKey }: BalancesPanelProps) {
  const [balances, setBalances] = useState<StockBalanceItem[]>([]);
  const [availability, setAvailability] = useState<StockAvailabilityItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    listStockBalances(controller.signal)
      .then(async (rows) => {
        setBalances(rows);
        const ids = [...new Set(rows.map((row) => row.productId))].slice(0, 50);
        if (ids.length === 0) {
          setAvailability([]);
          return;
        }
        setAvailability(await listStockAvailability(ids, controller.signal));
      })
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری موجودی انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [refreshKey]);

  const locationNames = useMemo(
    () => Object.fromEntries(lookups.locations.map((location) => [location.id, location.name])),
    [lookups.locations]
  );

  const productLabel = (id: string) => productNames[id] ?? `کالای ${id.slice(0, 8)}`;

  if (loading) return <PageLoading label="در حال بارگذاری موجودی…" />;
  if (error) return <PageError message={error} />;
  if (balances.length === 0) {
    return (
      <EmptyState title="موجودی ثبت نشده است">
        با ثبت رسید خرید یا اصلاح موجودی، نخستین گردش انبار ساخته می‌شود.
      </EmptyState>
    );
  }

  return (
    <div className={styles.stack}>
      {availability.length > 0 && (
        <section className={styles.availability} aria-label="دسترس‌پذیری کالاها">
          {availability.map((item) => (
            <div key={item.productId} className={styles.availabilityCard}>
              <div className={styles.availabilityHeading}>
                <strong>{productLabel(item.productId)}</strong>
                <span className={`${styles.stockState} ${item.available > 0 ? styles.inStock : styles.outOfStock}`}>
                  {item.available > 0 ? <CircleCheck aria-hidden="true" /> : <CircleAlert aria-hidden="true" />}
                  {item.available > 0 ? 'قابل فروش' : 'ناموجود'}
                </span>
              </div>
              <dl>
                <div><dt>موجود</dt><dd>{formatNumber(item.onHand)}</dd></div>
                <div><dt>رزرو</dt><dd>{formatNumber(item.reserved)}</dd></div>
                <div><dt>قابل فروش</dt><dd>{formatNumber(item.available)}</dd></div>
              </dl>
            </div>
          ))}
        </section>
      )}

      <div className={styles.tableWrap}>
        <table className={styles.table}>
          <thead>
            <tr>
              <th>کالا</th>
              <th>محل نگهداری</th>
              <th>موجودی</th>
            </tr>
          </thead>
          <tbody>
            {balances.map((row) => (
              <tr key={`${row.productId}-${row.locationId}`}>
                <td data-label="کالا">{productLabel(row.productId)}</td>
                <td data-label="محل نگهداری">{locationNames[row.locationId] ?? 'محل نامشخص'}</td>
                <td data-label="موجودی"><strong>{formatNumber(row.quantity)}</strong></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <p className={styles.note}>
        دسترس‌پذیری برای ۵۰ کالای نخستِ همین فهرست محاسبه شده است؛ API این گزارش را برای فهرست کالاهای انتخابی می‌دهد.
      </p>
    </div>
  );
}
