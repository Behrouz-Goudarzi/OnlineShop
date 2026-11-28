import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { LoaderCircle, RefreshCw, RotateCcw, Search } from 'lucide-react';
import { listRefunds } from '../../api/resources/payments/actions/listRefunds';
import { createRefund } from '../../api/resources/payments/actions/createRefund';
import { listCallbacks } from '../../api/resources/payments/actions/listCallbacks';
import { verifyPendingPayments } from '../../api/resources/payments/actions/verifyPending';
import type { GatewayCallbackItem, RefundItem } from '../../api/resources/payments/types';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import styles from './PaymentsPage.module.css';

const destinationLabels: Record<string, string> = {
  Wallet: 'کیف پول',
  Gateway: 'بازگشت به درگاه'
};

const statusLabels: Record<string, string> = {
  Requested: 'در انتظار',
  Succeeded: 'انجام شد',
  Failed: 'ناموفق'
};

const formatAmount = (value: number) => new Intl.NumberFormat('fa-IR').format(value);

const formatTime = (value: string) =>
  new Date(value).toLocaleString('fa-IR', { dateStyle: 'short', timeStyle: 'short' });

/** A fresh key per attempt: a retried click must return the first refund, not pay twice (D-15). */
const newKey = () =>
  typeof crypto !== 'undefined' && 'randomUUID' in crypto
    ? crypto.randomUUID()
    : `refund-${Date.now()}-${Math.random().toString(16).slice(2)}`;

export function RefundsPanel() {
  const { notify } = useToast();
  const [refunds, setRefunds] = useState<RefundItem[]>([]);
  const [callbacks, setCallbacks] = useState<GatewayCallbackItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  const [orderId, setOrderId] = useState('');
  const [amount, setAmount] = useState('');
  const [destination, setDestination] = useState<'Wallet' | 'Gateway'>('Wallet');
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [verifying, setVerifying] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const busyRef = useRef(false);

  const load = useCallback(
    (signal?: AbortSignal) => {
      setLoading(true);
      setError(null);
      return Promise.all([listRefunds(undefined, signal), listCallbacks(undefined, signal)])
        .then(([refundRows, callbackRows]) => {
          setRefunds(refundRows);
          setCallbacks(callbackRows);
        })
        .catch((cause) => {
          if (cause instanceof DOMException && cause.name === 'AbortError') return;
          setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری بازگشت‌ها انجام نشد.');
        })
        .finally(() => {
          if (!signal?.aborted) setLoading(false);
        });
    },
    []
  );

  useEffect(() => {
    const controller = new AbortController();
    void load(controller.signal);
    return () => controller.abort();
  }, [load, refreshKey]);

  const refresh = useCallback(() => setRefreshKey((key) => key + 1), []);

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (busyRef.current) return;
    setFormError(null);

    const parsedAmount = Number(amount.replace(/[,\s]/g, ''));
    if (!orderId.trim()) { setFormError('شناسه سفارش را وارد کنید.'); return; }
    if (!Number.isFinite(parsedAmount) || parsedAmount <= 0) {
      setFormError('مبلغ بازگشت باید عددی بزرگ‌تر از صفر باشد.');
      return;
    }

    busyRef.current = true;
    setBusy(true);
    try {
      const refund = await createRefund(
        { orderId: orderId.trim(), amount: parsedAmount, destination, reason: reason.trim() || null },
        newKey()
      );
      notify(
        refund.status === 'Succeeded'
          ? `بازگشت ${formatAmount(refund.amount)} تومان ثبت شد.`
          : `درخواست بازگشت ثبت شد اما انجام نشد: ${refund.failureReason ?? 'نامشخص'}`,
        refund.status === 'Succeeded' ? 'success' : 'error'
      );
      setAmount('');
      setReason('');
      refresh();
    } catch (cause) {
      setFormError(cause instanceof Error && cause.message ? cause.message : 'ثبت بازگشت وجه انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(false);
    }
  };

  const verify = async () => {
    if (verifying) return;
    setVerifying(true);
    try {
      const result = await verifyPendingPayments();
      notify(
        result.settled > 0
          ? `${formatAmount(result.settled)} پرداخت از درگاه تأیید شد.`
          : 'پرداخت در انتظاری پیدا نشد.',
        'success'
      );
      refresh();
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'بررسی پرداخت‌های در انتظار انجام نشد.', 'error');
    } finally {
      setVerifying(false);
    }
  };

  return (
    <>
      <form className={styles.card} onSubmit={submit} aria-label="ثبت بازگشت وجه" noValidate>
        <h2 className={styles.cardTitle}>بازگشت وجه</h2>
        <p className={styles.hint}>
          مبلغ بازگشت هرگز از مانده پرداخت‌شده بیشتر نمی‌شود؛ درخواست تکراری همان نتیجه قبلی را برمی‌گرداند.
        </p>
        <div className={styles.formGrid}>
          <div className="field">
            <label htmlFor="refund-order">شناسه سفارش</label>
            <input id="refund-order" value={orderId} onChange={(event) => setOrderId(event.target.value)} disabled={busy} dir="ltr" />
          </div>
          <div className="field">
            <label htmlFor="refund-amount">مبلغ (تومان)</label>
            <input
              id="refund-amount"
              value={amount}
              onChange={(event) => setAmount(event.target.value)}
              inputMode="numeric"
              disabled={busy}
              dir="ltr"
            />
          </div>
          <div className="field">
            <label htmlFor="refund-destination">مقصد</label>
            <select
              id="refund-destination"
              value={destination}
              onChange={(event) => setDestination(event.target.value as 'Wallet' | 'Gateway')}
              disabled={busy}
            >
              <option value="Wallet">کیف پول</option>
              <option value="Gateway">بازگشت به درگاه</option>
            </select>
          </div>
          <div className="field">
            <label htmlFor="refund-reason">علت</label>
            <input id="refund-reason" value={reason} onChange={(event) => setReason(event.target.value)} disabled={busy} />
          </div>
        </div>
        {formError && <p className={styles.error} role="alert">{formError}</p>}
        <div className={styles.formActions}>
          <button type="submit" className="button" disabled={busy}>
            {busy ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <RotateCcw aria-hidden="true" />}
            ثبت بازگشت
          </button>
        </div>
      </form>

      <div className={styles.toolbar}>
        <button type="button" className="button button-secondary" onClick={verify} disabled={verifying}>
          {verifying ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Search aria-hidden="true" />}
          بررسی پرداخت‌های در انتظار
        </button>
        <button type="button" className="button button-secondary" onClick={refresh}>
          <RefreshCw aria-hidden="true" />
          به‌روزرسانی
        </button>
      </div>

      {loading ? (
        <PageLoading label="در حال بارگذاری بازگشت‌ها…" />
      ) : error ? (
        <PageError message={error} onRetry={refresh} />
      ) : refunds.length === 0 ? (
        <EmptyState title="بازگشت وجهی ثبت نشده است">
          وقتی سفارشی لغو یا مرجوع شود، بازگشت‌ها اینجا با مقصد و وضعیت نمایش داده می‌شوند.
        </EmptyState>
      ) : (
        <div className={styles.tableWrap}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>تاریخ</th>
                <th>سفارش</th>
                <th>مبلغ</th>
                <th>مقصد</th>
                <th>وضعیت</th>
                <th>علت</th>
              </tr>
            </thead>
            <tbody>
              {refunds.map((refund) => (
                <tr key={refund.id}>
                  <td data-label="تاریخ">{formatTime(refund.createdAt)}</td>
                  <td data-label="سفارش" dir="ltr" title={refund.orderId}>{refund.orderId.slice(0, 8)}</td>
                  <td data-label="مبلغ">{formatAmount(refund.amount)}</td>
                  <td data-label="مقصد">{destinationLabels[refund.destination] ?? refund.destination}</td>
                  <td data-label="وضعیت">
                    {statusLabels[refund.status] ?? refund.status}
                    {refund.failureReason ? ` — ${refund.failureReason}` : ''}
                  </td>
                  <td data-label="علت">{refund.reason || '—'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {callbacks.length > 0 && (
        <details className={styles.card}>
          <summary className={styles.cardTitle}>ردپای پاسخ درگاه پرداخت ({callbacks.length.toLocaleString('fa-IR')})</summary>
          <ul className={styles.callbackList}>
            {callbacks.slice(0, 20).map((callback) => (
              <li key={callback.id}>
                <span dir="ltr">{callback.token}</span>
                <span>{formatTime(callback.receivedAt)}</span>
                <span dir="ltr">{callback.outcome}</span>
              </li>
            ))}
          </ul>
        </details>
      )}
    </>
  );
}
