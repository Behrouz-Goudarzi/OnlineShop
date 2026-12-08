import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { CreditCard, LoaderCircle, RefreshCw } from 'lucide-react';
import { listPaymentChannels } from '../../api/resources/payments/actions/listPaymentChannels';
import { createPaymentChannel } from '../../api/resources/payments/actions/createPaymentChannel';
import type { PaymentChannelItem } from '../../api/resources/payments/types';
import { listAccounts } from '../../api/resources/accounting/actions/listAccounts';
import type { AccountItem } from '../../api/resources/accounting/types';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import { RefundsPanel } from './RefundsPanel';
import styles from './PaymentsPage.module.css';

const kindOptions = [
  { value: 1, label: 'درگاه آنلاین' },
  { value: 2, label: 'پوز نقدی' },
  { value: 3, label: 'کالابرگ' },
  { value: 4, label: 'پرداخت در محل' }
] as const;

const kindLabels: Record<string, string> = {
  OnlineGateway: 'درگاه آنلاین',
  PosCash: 'پوز نقدی',
  PosWelfare: 'کالابرگ',
  CashOnDelivery: 'پرداخت در محل'
};

export function PaymentsPage() {
  const { notify } = useToast();
  const [channels, setChannels] = useState<PaymentChannelItem[]>([]);
  const [accounts, setAccounts] = useState<AccountItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  const [name, setName] = useState('');
  const [kind, setKind] = useState<number>(kindOptions[0].value);
  const [provider, setProvider] = useState('');
  const [terminalName, setTerminalName] = useState('');
  const [accountId, setAccountId] = useState('');
  const [busy, setBusy] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const busyRef = useRef(false);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    Promise.all([listPaymentChannels(controller.signal), listAccounts(controller.signal)])
      .then(([channelRows, accountRows]) => {
        setChannels(channelRows);
        setAccounts(accountRows);
        setAccountId((current) => accountRows.some((account) => account.id === current) ? current : (accountRows[0]?.id ?? ''));
      })
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری کانال‌های پرداخت انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [refreshKey]);

  const refresh = useCallback(() => setRefreshKey((key) => key + 1), []);

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (busyRef.current) return;
    setFormError(null);
    if (!name.trim()) { setFormError('نام کانال الزامی است.'); return; }
    if (!accountId) { setFormError('سرفصل حسابداری را انتخاب کنید.'); return; }

    busyRef.current = true;
    setBusy(true);
    try {
      await createPaymentChannel({
        name: name.trim(),
        kind,
        provider: provider.trim() || null,
        terminalName: terminalName.trim() || null,
        accountingAccountId: accountId
      });
      notify(`کانال «${name.trim()}» ساخته شد.`, 'success');
      setName('');
      setProvider('');
      setTerminalName('');
      refresh();
    } catch (cause) {
      setFormError(cause instanceof Error && cause.message ? cause.message : 'ساخت کانال پرداخت انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(false);
    }
  };

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>پرداخت‌ها</h1>
          <p>کانال‌های فعال پرداخت؛ فقط همین کانال‌ها در سفارش قابل انتخاب‌اند.</p>
        </div>
        <button type="button" className="button button-secondary" onClick={refresh}>
          <RefreshCw aria-hidden="true" />
          به‌روزرسانی
        </button>
      </header>

      <form className={styles.card} onSubmit={submit} aria-label="ساخت کانال پرداخت" noValidate>
        <h2 className={styles.cardTitle}>کانال پرداخت تازه</h2>
        <div className={styles.formGrid}>
          <div className="field">
            <label htmlFor="channel-name">نام کانال</label>
            <input id="channel-name" value={name} onChange={(event) => setName(event.target.value)} disabled={busy} />
          </div>
          <div className="field">
            <label htmlFor="channel-kind">نوع</label>
            <select id="channel-kind" value={kind} onChange={(event) => setKind(Number(event.target.value))} disabled={busy}>
              {kindOptions.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
            </select>
          </div>
          <div className="field">
            <label htmlFor="channel-provider">درگاه / ارائه‌دهنده</label>
            <input id="channel-provider" value={provider} onChange={(event) => setProvider(event.target.value)} disabled={busy} dir="ltr" />
            <p className={styles.hint}>کانال SEP تا تکمیل راستی‌آزمایی غیرفعال می‌ماند.</p>
          </div>
          <div className="field">
            <label htmlFor="channel-terminal">نام پایانه</label>
            <input id="channel-terminal" value={terminalName} onChange={(event) => setTerminalName(event.target.value)} disabled={busy} />
          </div>
          <div className="field">
            <label htmlFor="channel-account">سرفصل حسابداری</label>
            <select id="channel-account" value={accountId} onChange={(event) => setAccountId(event.target.value)} disabled={busy}>
              {accounts.length === 0 && <option value="">حسابی ثبت نشده است</option>}
              {accounts.map((account) => (
                <option key={account.id} value={account.id}>{account.code} — {account.name}</option>
              ))}
            </select>
          </div>
        </div>
        {formError && <p className={styles.error} role="alert">{formError}</p>}
        <div className={styles.formActions}>
          <button type="submit" className="button" disabled={busy}>
            {busy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
            ساخت کانال
          </button>
        </div>
      </form>

      {loading ? (
        <PageLoading label="در حال بارگذاری کانال‌ها…" />
      ) : error ? (
        <PageError message={error} onRetry={refresh} />
      ) : channels.length === 0 ? (
        <EmptyState title="کانال پرداختی ثبت نشده است">
          تا وقتی کانال فعالی نباشد، سفارش‌ها بدون کانال پرداخت ثبت می‌شوند.
        </EmptyState>
      ) : (
        <div className={styles.tableWrap}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>نام</th>
                <th>نوع</th>
                <th>ارائه‌دهنده</th>
                <th>پایانه</th>
                <th>سرفصل</th>
                <th>وضعیت</th>
              </tr>
            </thead>
            <tbody>
              {channels.map((channel) => (
                <tr key={channel.id}>
                  <td data-label="نام">
                    <span className={styles.nameCell}>
                      <CreditCard aria-hidden="true" />
                      {channel.name}
                    </span>
                  </td>
                  <td data-label="نوع">{kindLabels[channel.kind] ?? channel.kind}</td>
                  <td data-label="ارائه‌دهنده" dir="ltr">{channel.provider || '—'}</td>
                  <td data-label="پایانه">{channel.terminalName || '—'}</td>
                  <td data-label="سرفصل">
                    {accounts.find((account) => account.id === channel.accountingAccountId)?.name ?? '—'}
                  </td>
                  <td data-label="وضعیت">{channel.isActive ? 'فعال' : 'غیرفعال'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <RefundsPanel />
    </div>
  );
}
