import { useCallback, useEffect, useState } from 'react';
import { Lock, LockOpen, LoaderCircle, RefreshCw } from 'lucide-react';
import { closeFiscalPeriod } from '../../api/resources/accounting/actions/closeFiscalPeriod';
import { listFiscalPeriods } from '../../api/resources/accounting/actions/listFiscalPeriods';
import { reopenFiscalPeriod } from '../../api/resources/accounting/actions/reopenFiscalPeriod';
import type { FiscalPeriodRow } from '../../api/resources/accounting/types';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import { formatDate, formatNumber } from '../../lib/format';
import styles from './AccountingPage.module.css';

/**
 * §7 fiscal periods. Closing is refused while a payment is still waiting for its gateway answer,
 * so a close can never leave an unposted sale behind (D-30).
 */
export function FiscalPeriodsPanel() {
  const { notify } = useToast();
  const [rows, setRows] = useState<FiscalPeriodRow[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    listFiscalPeriods(controller.signal)
      .then(setRows)
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری دوره‌ها انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [refreshKey]);

  const refresh = useCallback(() => setRefreshKey((key) => key + 1), []);

  const toggle = async (row: FiscalPeriodRow) => {
    if (busy) return;
    setBusy(row.id);
    try {
      if (row.isClosed) {
        await reopenFiscalPeriod(row.id);
        notify(`دورهٔ ${formatNumber(row.year)} باز شد.`, 'success');
      } else {
        await closeFiscalPeriod(row.id);
        notify(`دورهٔ ${formatNumber(row.year)} بسته شد.`, 'success');
      }
      refresh();
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'تغییر وضعیت دوره انجام نشد.', 'error');
    } finally {
      setBusy(null);
    }
  };

  if (loading) return <PageLoading label="در حال بارگذاری دوره‌ها…" />;
  if (error) return <PageError message={error} onRetry={refresh} />;

  return (
    <div className={styles.stack}>
      <div className={styles.journalFoot}>
        <p className={styles.note}>
          دوره تا وقتی پرداخت در انتظار پاسخ درگاه هست بسته نمی‌شود؛ پس از بستن، ثبت سند در آن دوره رد می‌شود.
        </p>
        <button type="button" className="button button-secondary" onClick={refresh}>
          <RefreshCw aria-hidden="true" />
          به‌روزرسانی
        </button>
      </div>

      {rows.length === 0 ? (
        <EmptyState title="دورهٔ مالی ثبت نشده است">اولین فاکتور، دورهٔ سال مالی جاری را خودکار می‌سازد.</EmptyState>
      ) : (
        <div className={styles.tableWrap}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>سال مالی</th>
                <th>آغاز</th>
                <th>پایان</th>
                <th>وضعیت</th>
                <th>اقدام</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <tr key={row.id}>
                  <td data-label="سال مالی">{formatNumber(row.year)}</td>
                  <td data-label="آغاز">{formatDate(row.start)}</td>
                  <td data-label="پایان">{formatDate(row.end)}</td>
                  <td data-label="وضعیت">
                    <span className={row.isClosed ? styles.negative : styles.positive}>
                      {row.isClosed ? 'بسته' : 'باز'}
                    </span>
                  </td>
                  <td data-label="اقدام">
                    <button
                      type="button"
                      className="button button-secondary"
                      onClick={() => toggle(row)}
                      disabled={busy === row.id}
                    >
                      {busy === row.id ? (
                        <LoaderCircle className={styles.spinner} aria-hidden="true" />
                      ) : row.isClosed ? (
                        <LockOpen aria-hidden="true" />
                      ) : (
                        <Lock aria-hidden="true" />
                      )}
                      {row.isClosed ? 'باز کردن' : 'بستن دوره'}
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
