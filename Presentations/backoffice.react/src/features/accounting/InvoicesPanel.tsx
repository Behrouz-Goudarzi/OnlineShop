import { useCallback, useEffect, useState } from 'react';
import { Download, FileText, LoaderCircle, RefreshCw } from 'lucide-react';
import { downloadInvoicePdf } from '../../api/resources/accounting/actions/downloadInvoicePdf';
import { listInvoices } from '../../api/resources/accounting/actions/listInvoices';
import type { InvoiceListRow } from '../../api/resources/accounting/types';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import { formatDate, formatNumber } from '../../lib/format';
import styles from './AccountingPage.module.css';

/**
 * §7 invoices: every issued sales invoice with its gap-free number, plus the PDF download.
 * The API filters by owner, so a customer id never reaches this screen.
 */
export function InvoicesPanel() {
  const { notify } = useToast();
  const [rows, setRows] = useState<InvoiceListRow[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [downloading, setDownloading] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    listInvoices(undefined, controller.signal)
      .then(setRows)
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری فاکتورها انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [refreshKey]);

  const refresh = useCallback(() => setRefreshKey((key) => key + 1), []);

  const download = async (row: InvoiceListRow) => {
    if (downloading) return;
    setDownloading(row.id);
    try {
      const blob = await downloadInvoicePdf(row.id);
      const url = URL.createObjectURL(blob);
      const anchor = document.createElement('a');
      anchor.href = url;
      anchor.download = `invoice-${row.number}.pdf`;
      document.body.append(anchor);
      anchor.click();
      anchor.remove();
      URL.revokeObjectURL(url);
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'دریافت فایل فاکتور انجام نشد.', 'error');
    } finally {
      setDownloading(null);
    }
  };

  if (loading) return <PageLoading label="در حال بارگذاری فاکتورها…" />;
  if (error) return <PageError message={error} onRetry={refresh} />;

  return (
    <div className={styles.stack}>
      <div className={styles.journalFoot}>
        <p className={styles.note}>
          شمارهٔ فاکتور به‌صورت پیوسته و بدون جا افتادن در هر سال مالی شمسی صادر می‌شود و پس از صدور قابل ویرایش نیست.
        </p>
        <button type="button" className="button button-secondary" onClick={refresh}>
          <RefreshCw aria-hidden="true" />
          به‌روزرسانی
        </button>
      </div>

      {rows.length === 0 ? (
        <EmptyState title="هنوز فاکتوری صادر نشده است">
          فاکتور در همان لحظه‌ای صادر می‌شود که پرداخت سفارش تأیید شود.
        </EmptyState>
      ) : (
        <div className={styles.tableWrap}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>شماره</th>
                <th>سال مالی</th>
                <th>مشتری</th>
                <th>مبلغ</th>
                <th>تاریخ صدور</th>
                <th>فایل</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <tr key={row.id}>
                  <td data-label="شماره" dir="ltr">{row.number}</td>
                  <td data-label="سال مالی">{formatNumber(row.fiscalYear)}</td>
                  <td data-label="مشتری">{row.customerName}</td>
                  <td data-label="مبلغ">{formatNumber(row.total)} {row.currency === 'TOM' ? 'تومان' : row.currency}</td>
                  <td data-label="تاریخ صدور">{formatDate(row.issuedAt)}</td>
                  <td data-label="فایل">
                    <button
                      type="button"
                      className="button button-secondary"
                      onClick={() => download(row)}
                      disabled={downloading === row.id}
                      aria-label={`دریافت فایل فاکتور ${row.number}`}
                    >
                      {downloading === row.id ? (
                        <LoaderCircle className={styles.spinner} aria-hidden="true" />
                      ) : (
                        <Download aria-hidden="true" />
                      )}
                      PDF
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <p className={styles.note}>
        <FileText aria-hidden="true" style={{ width: '1rem', height: '1rem', verticalAlign: '-0.15rem' }} />{' '}
        فایل PDF با فونت فارسی و ارقام فارسی ساخته می‌شود و فقط برای صاحب فاکتور یا کارشناس بک‌آفیس قابل دریافت است.
      </p>
    </div>
  );
}
