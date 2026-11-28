import { useCallback, useEffect, useState } from 'react';
import { AlertTriangle, LoaderCircle, RefreshCw } from 'lucide-react';
import { getPostingReconciliation } from '../../api/resources/accounting/actions/getPostingReconciliation';
import { retryPosting } from '../../api/resources/accounting/actions/retryPosting';
import type { PostingReconciliation } from '../../api/resources/accounting/types';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import { formatDate, formatNumber } from '../../lib/format';
import styles from './AccountingPage.module.css';

/**
 * §7 reconciliation: a sale whose journal entry could not be written, and an issued invoice with no
 * entry at all. The retry is idempotent per invoice, so pressing it twice is harmless.
 */
export function ReconciliationPanel() {
  const { notify } = useToast();
  const [data, setData] = useState<PostingReconciliation | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [retrying, setRetrying] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    getPostingReconciliation(controller.signal)
      .then(setData)
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری مغایرت‌ها انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [refreshKey]);

  const refresh = useCallback(() => setRefreshKey((key) => key + 1), []);

  const retry = async (failureId: string) => {
    if (retrying) return;
    setRetrying(failureId);
    try {
      const result = await retryPosting(failureId);
      notify(
        result.alreadyResolved ? 'این مورد قبلاً حل شده بود.' : 'سند حسابداری با موفقیت ثبت شد.',
        'success'
      );
      refresh();
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'تلاش دوباره انجام نشد.', 'error');
    } finally {
      setRetrying(null);
    }
  };

  if (loading) return <PageLoading label="در حال بررسی مغایرت‌ها…" />;
  if (error) return <PageError message={error} onRetry={refresh} />;
  if (!data) return null;

  const clean = data.postingFailures === 0 && data.invoicesWithoutPosting === 0;

  return (
    <div className={styles.stack}>
      <div className={styles.journalFoot}>
        <p className={clean ? styles.positive : styles.negative}>
          {clean
            ? 'همهٔ فاکتورها سند حسابداری دارند.'
            : `${formatNumber(data.postingFailures)} خطای ثبت و ${formatNumber(data.invoicesWithoutPosting)} فاکتور بدون سند.`}
        </p>
        <button type="button" className="button button-secondary" onClick={refresh}>
          <RefreshCw aria-hidden="true" />
          بررسی دوباره
        </button>
      </div>

      {clean ? (
        <EmptyState title="مغایرتی وجود ندارد">
          هر فروش ثبت‌شده سند حسابداری خودش را دارد. این صفحه را بعد از تغییر سرفصل‌ها دوباره بررسی کنید.
        </EmptyState>
      ) : (
        <>
          {data.failures.length > 0 && (
            <div className={styles.tableWrap}>
              <table className={styles.table}>
                <thead>
                  <tr>
                    <th>دلیل</th>
                    <th>سفارش</th>
                    <th>زمان</th>
                    <th>اقدام</th>
                  </tr>
                </thead>
                <tbody>
                  {data.failures.map((row) => (
                    <tr key={row.id}>
                      <td data-label="دلیل">
                        <span className={styles.negative}>
                          <AlertTriangle aria-hidden="true" style={{ width: '0.95rem', height: '0.95rem', verticalAlign: '-0.15rem' }} />{' '}
                          {row.reason}
                        </span>
                      </td>
                      <td data-label="سفارش" dir="ltr">{row.orderId.slice(0, 8)}…</td>
                      <td data-label="زمان">{formatDate(row.createdAt)}</td>
                      <td data-label="اقدام">
                        <button
                          type="button"
                          className="button"
                          onClick={() => retry(row.id)}
                          disabled={retrying === row.id}
                        >
                          {retrying === row.id && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
                          تلاش دوباره
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          {data.mismatches.length > 0 && (
            <div className={styles.tableWrap}>
              <table className={styles.table}>
                <thead>
                  <tr>
                    <th>فاکتور</th>
                    <th>مشتری</th>
                    <th>مبلغ</th>
                    <th>تاریخ صدور</th>
                  </tr>
                </thead>
                <tbody>
                  {data.mismatches.map((row) => (
                    <tr key={row.invoiceId}>
                      <td data-label="فاکتور" dir="ltr">{row.number}</td>
                      <td data-label="مشتری">{row.customerName}</td>
                      <td data-label="مبلغ">{formatNumber(row.total)}</td>
                      <td data-label="تاریخ صدور">{formatDate(row.issuedAt)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </>
      )}

      <p className={styles.note}>
        سند حسابداری هرگز ویرایش نمی‌شود؛ اصلاح آن با سند برگشتی انجام می‌گیرد. اگر خطا باقی ماند، سرفصل‌های
        تنظیم‌شده در بخش حساب‌ها را بررسی کنید.
      </p>
    </div>
  );
}
