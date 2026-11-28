import { useCallback, useEffect, useState } from 'react';
import { BookOpen, CalendarRange, FileText, RefreshCw, Scale, ShieldCheck, Table2 } from 'lucide-react';
import { listAccounts } from '../../api/resources/accounting/actions/listAccounts';
import type { AccountItem } from '../../api/resources/accounting/types';
import { PageError, PageLoading } from '../../components/ui/PageState';
import { AccountsPanel } from './AccountsPanel';
import { JournalPanel } from './JournalPanel';
import { TrialBalancePanel } from './TrialBalancePanel';
import { InvoicesPanel } from './InvoicesPanel';
import { ReconciliationPanel } from './ReconciliationPanel';
import { FiscalPeriodsPanel } from './FiscalPeriodsPanel';
import styles from './AccountingPage.module.css';

type TabId = 'accounts' | 'journal' | 'trial' | 'invoices' | 'reconciliation' | 'periods';

const tabs: Array<{ id: TabId; label: string; icon: typeof BookOpen }> = [
  { id: 'accounts', label: 'حساب‌ها', icon: BookOpen },
  { id: 'journal', label: 'سند حسابداری', icon: Scale },
  { id: 'trial', label: 'تراز آزمایشی', icon: Table2 },
  { id: 'invoices', label: 'فاکتورها', icon: FileText },
  { id: 'reconciliation', label: 'مغایرت و ثبت سند', icon: ShieldCheck },
  { id: 'periods', label: 'دوره‌های مالی', icon: CalendarRange }
];

export function AccountingPage() {
  const [tab, setTab] = useState<TabId>('accounts');
  const [accounts, setAccounts] = useState<AccountItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    listAccounts(controller.signal)
      .then(setAccounts)
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری حساب‌ها انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [refreshKey]);

  const refresh = useCallback(() => setRefreshKey((key) => key + 1), []);

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>حسابداری</h1>
          <p>دفتر حساب‌ها، ثبت سند و تراز آزمایشی بر پایهٔ دادهٔ واقعی API.</p>
        </div>
        <button type="button" className="button button-secondary" onClick={refresh}>
          <RefreshCw aria-hidden="true" />
          به‌روزرسانی
        </button>
      </header>

      <div className={styles.tabs} role="tablist" aria-label="بخش‌های حسابداری">
        {tabs.map((item) => {
          const Icon = item.icon;
          const selected = tab === item.id;
          return (
            <button
              key={item.id}
              type="button"
              role="tab"
              id={`accounting-tab-${item.id}`}
              aria-selected={selected}
              aria-controls="accounting-panel"
              className={`${styles.tab} ${selected ? styles.tabActive : ''}`}
              onClick={() => setTab(item.id)}
            >
              <Icon aria-hidden="true" />
              {item.label}
            </button>
          );
        })}
      </div>

      <div id="accounting-panel" role="tabpanel" aria-labelledby={`accounting-tab-${tab}`}>
        {loading ? (
          <PageLoading label="در حال بارگذاری حساب‌ها…" />
        ) : error ? (
          <PageError message={error} onRetry={refresh} />
        ) : tab === 'accounts' ? (
          <AccountsPanel accounts={accounts} onChanged={refresh} />
        ) : tab === 'journal' ? (
          <JournalPanel accounts={accounts} onChanged={refresh} />
        ) : tab === 'trial' ? (
          <TrialBalancePanel refreshKey={refreshKey} />
        ) : tab === 'invoices' ? (
          <InvoicesPanel />
        ) : tab === 'reconciliation' ? (
          <ReconciliationPanel />
        ) : (
          <FiscalPeriodsPanel />
        )}
      </div>
    </div>
  );
}
