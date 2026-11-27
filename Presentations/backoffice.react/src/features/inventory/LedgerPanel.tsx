import { useEffect, useState } from 'react';
import { listStockLedger } from '../../api/resources/inventory/actions/listStockLedger';
import type { StockLedgerItem } from '../../api/resources/inventory/types';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { formatDateTime, formatNumber } from '../../lib/format';
import { movementKindLabels, type InventoryLookups } from './lookups';
import styles from './InventoryPage.module.css';

interface LedgerPanelProps {
  lookups: InventoryLookups;
  productNames: Record<string, string>;
  refreshKey: number;
}

export function LedgerPanel({ lookups, productNames, refreshKey }: LedgerPanelProps) {
  const [entries, setEntries] = useState<StockLedgerItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    listStockLedger(controller.signal)
      .then(setEntries)
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری دفتر انبار انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [refreshKey]);

  const locationNames = Object.fromEntries(lookups.locations.map((location) => [location.id, location.name]));

  if (loading) return <PageLoading label="در حال بارگذاری دفتر انبار…" />;
  if (error) return <PageError message={error} />;
  if (entries.length === 0) {
    return <EmptyState title="گردشی در انبار ثبت نشده است">پس از نخستین رسید یا اصلاح، گردش‌ها اینجا دیده می‌شوند.</EmptyState>;
  }

  return (
    <div className={styles.stack}>
      <div className={styles.tableWrap}>
        <table className={styles.table}>
          <thead>
            <tr>
              <th>زمان</th>
              <th>کالا</th>
              <th>محل</th>
              <th>مقدار</th>
              <th>نوع</th>
              <th>مرجع</th>
            </tr>
          </thead>
          <tbody>
            {entries.map((entry) => (
              <tr key={entry.id}>
                <td data-label="زمان">{formatDateTime(entry.occurredAt)}</td>
                <td data-label="کالا">{productNames[entry.productId] ?? `کالای ${entry.productId.slice(0, 8)}`}</td>
                <td data-label="محل">{locationNames[entry.locationId] ?? 'محل نامشخص'}</td>
                <td data-label="مقدار">
                  <span className={entry.quantity >= 0 ? styles.positive : styles.negative}>
                    {entry.quantity >= 0 ? '+' : '−'}{formatNumber(Math.abs(entry.quantity))}
                  </span>
                </td>
                <td data-label="نوع">{movementKindLabels[entry.kind] ?? entry.kind}</td>
                <td data-label="مرجع">{entry.reference || '—'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <p className={styles.note}>API حداکثر ۲۰۰ گردش آخر را برمی‌گرداند.</p>
    </div>
  );
}
