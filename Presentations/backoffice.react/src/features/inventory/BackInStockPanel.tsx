import { useCallback, useEffect, useRef, useState } from 'react';
import { BellRing, LoaderCircle } from 'lucide-react';
import { listBackInStock } from '../../api/resources/inventory/actions/listBackInStock';
import { listOutbox } from '../../api/resources/inventory/actions/listOutbox';
import { notifyBackInStock } from '../../api/resources/inventory/actions/notifyBackInStock';
import type { BackInStockRow, OutboxItem } from '../../api/resources/inventory/types';
import { useToast } from '../../components/ui/ToastProvider';
import { formatDateTime, formatNumber } from '../../lib/format';
import styles from './InventoryPage.module.css';

interface BackInStockPanelProps {
  productNames: Record<string, string>;
  refreshKey: number;
  onChanged: () => void;
}

type OutboxFilter = 'pending' | 'failed' | 'processed';

/**
 * skill: data-table — customers waiting for a product, plus the notification outbox. A run notifies
 * at most `Inventory:BackInStockBatchSize` people, so one restock cannot flood the provider.
 */
export function BackInStockPanel({ productNames, refreshKey, onChanged }: BackInStockPanelProps) {
  const { notify } = useToast();
  const [rows, setRows] = useState<BackInStockRow[]>([]);
  const [outbox, setOutbox] = useState<OutboxItem[]>([]);
  const [filter, setFilter] = useState<OutboxFilter>('pending');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const busyRef = useRef(false);

  const load = useCallback(
    (signal?: AbortSignal) => {
      Promise.all([listBackInStock(signal), listOutbox(filter, signal)])
        .then(([waiting, messages]) => {
          setRows(waiting);
          setOutbox(messages);
        })
        .catch((cause) => {
          if (cause instanceof DOMException && cause.name === 'AbortError') return;
          setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری صف اطلاع‌رسانی انجام نشد.');
        });
    },
    [filter]
  );

  useEffect(() => {
    const controller = new AbortController();
    load(controller.signal);
    return () => controller.abort();
  }, [load, refreshKey]);

  const send = async (productId: string) => {
    if (busyRef.current) return;
    busyRef.current = true;
    setBusy(productId);
    setError(null);
    try {
      await notifyBackInStock(productId);
      notify('اطلاع‌رسانی در صف قرار گرفت.', 'success');
      onChanged();
    } catch (cause) {
      setError(cause instanceof Error && cause.message ? cause.message : 'ثبت اطلاع‌رسانی انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(null);
    }
  };

  return (
    <div className={styles.stack}>
      <section className={styles.card} aria-label="در انتظار موجودی">
        <h2 className={styles.cardTitle}>در انتظار موجودی</h2>
        <p className={styles.note}>
          هر ردیف یعنی چند نفر منتظر این کالا هستند. با رسیدن موجودی، ارسال اطلاع‌رسانی در دسته‌های محدود انجام می‌شود.
        </p>
        {rows.length === 0 ? (
          <p className={styles.note}>کسی در انتظار موجودی نیست.</p>
        ) : (
          <ul className={styles.list}>
            {rows.map((row) => (
              <li key={row.productId} className={styles.listItem}>
                <div>
                  <strong>{productNames[row.productId] ?? `کالای ${row.productId.slice(0, 8)}`}</strong>
                  <small>قدیمی‌ترین درخواست: {formatDateTime(row.oldestRequestAt)}</small>
                </div>
                <span className={`${styles.badge} ${styles.waiting}`}>{formatNumber(row.waiting)} نفر</span>
                <div className={styles.formActions}>
                  <button type="button" className="button button-secondary" onClick={() => send(row.productId)} disabled={busy !== null}>
                    {busy === row.productId ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <BellRing aria-hidden="true" />}
                    ارسال اطلاع
                  </button>
                </div>
              </li>
            ))}
          </ul>
        )}
      </section>

      <section className={styles.card} aria-label="صندوق اطلاع‌رسانی">
        <div className={styles.formActions}>
          <div className="field">
            <label htmlFor="outbox-filter">وضعیت پیام‌ها</label>
            <select id="outbox-filter" value={filter} onChange={(event) => setFilter(event.target.value as OutboxFilter)}>
              <option value="pending">در انتظار ارسال</option>
              <option value="failed">ناموفق</option>
              <option value="processed">ارسال‌شده</option>
            </select>
          </div>
        </div>
        {error && <p className={styles.error} role="alert">{error}</p>}
        {outbox.length === 0 ? (
          <p className={styles.note}>پیامی با این وضعیت وجود ندارد.</p>
        ) : (
          <div className={styles.tableWrap}>
            <table className={styles.table}>
              <thead>
                <tr>
                  <th scope="col">نوع</th>
                  <th scope="col">کالا</th>
                  <th scope="col">زمان</th>
                  <th scope="col">تلاش</th>
                  <th scope="col">آخرین خطا</th>
                </tr>
              </thead>
              <tbody>
                {outbox.map((message) => (
                  <tr key={message.id}>
                    <td>{message.type === 'BackInStock' ? 'بازگشت به موجودی' : 'هشدار موجودی کم'}</td>
                    <td>{productNames[message.payload.split('|')[0]] ?? message.payload.split('|')[0].slice(0, 8)}</td>
                    <td>{formatDateTime(message.occurredAt)}</td>
                    <td>{formatNumber(message.attempts)}</td>
                    <td>{message.lastError ?? '—'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}
