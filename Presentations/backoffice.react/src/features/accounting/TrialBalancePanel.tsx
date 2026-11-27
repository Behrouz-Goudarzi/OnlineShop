import { useEffect, useState } from 'react';
import { getTrialBalance } from '../../api/resources/accounting/actions/getTrialBalance';
import type { TrialBalanceItem } from '../../api/resources/accounting/types';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { formatNumber } from '../../lib/format';
import { accountTypeLabel } from './accountingLabels';
import styles from './AccountingPage.module.css';

export function TrialBalancePanel({ refreshKey }: { refreshKey: number }) {
  const [rows, setRows] = useState<TrialBalanceItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    getTrialBalance(controller.signal)
      .then(setRows)
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری تراز آزمایشی انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [refreshKey]);

  if (loading) return <PageLoading label="در حال محاسبهٔ تراز…" />;
  if (error) return <PageError message={error} />;
  if (rows.length === 0) {
    return (
      <EmptyState title="تراز آزمایشی خالی است">
        فقط سندهای «ثبت‌شده» در تراز دیده می‌شوند؛ پس از ثبت نخستین سند، ارقام اینجا نمایش داده می‌شود.
      </EmptyState>
    );
  }

  const totalDebit = rows.reduce((sum, row) => sum + row.debit, 0);
  const totalCredit = rows.reduce((sum, row) => sum + row.credit, 0);

  return (
    <div className={styles.stack}>
      <div className={styles.tableWrap}>
        <table className={styles.table}>
          <thead>
            <tr>
              <th>کد</th>
              <th>حساب</th>
              <th>نوع</th>
              <th>بدهکار</th>
              <th>بستانکار</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((row) => (
              <tr key={row.accountId}>
                <td data-label="کد" dir="ltr">{row.code}</td>
                <td data-label="حساب">{row.name}</td>
                <td data-label="نوع">{accountTypeLabel(row.type)}</td>
                <td data-label="بدهکار">{formatNumber(row.debit)}</td>
                <td data-label="بستانکار">{formatNumber(row.credit)}</td>
              </tr>
            ))}
          </tbody>
          <tfoot>
            <tr>
              <td colSpan={3}>جمع</td>
              <td>{formatNumber(totalDebit)}</td>
              <td>{formatNumber(totalCredit)}</td>
            </tr>
          </tfoot>
        </table>
      </div>
      <p className={styles.note}>
        مبالغ بدون واحد پول ذخیره می‌شوند؛ واحد را با سیاست پولی سامانه هماهنگ نگه دارید.
      </p>
    </div>
  );
}
