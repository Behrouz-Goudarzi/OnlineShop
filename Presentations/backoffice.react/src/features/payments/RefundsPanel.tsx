import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { LoaderCircle, RefreshCw, RotateCcw, Search } from 'lucide-react';
import { listRefunds } from '../../api/resources/payments/actions/listRefunds';
import { createRefund } from '../../api/resources/payments/actions/createRefund';
import { listRejectedRefundRegistrations } from '../../api/resources/payments/actions/listRejectedRefundRegistrations';
import { verifyPendingPayments } from '../../api/resources/payments/actions/verifyPending';
import type { RefundItem, RejectedRefundRegistrationItem } from '../../api/resources/payments/types';
import type { CreateRefundBody } from '../../api/resources/payments/actions/createRefund';
import { ApiError } from '../../api/errors';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import { formatAmount as formatMoney, formatNumber } from '../../lib/format';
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

const formatTime = (value: string) =>
  new Date(value).toLocaleString('fa-IR', { dateStyle: 'short', timeStyle: 'short' });

type ReadState<T> =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'success'; data: T };

/** A fresh key per attempt: a retried click must return the first refund, not pay twice (D-15). */
const newKey = () =>
  typeof crypto !== 'undefined' && 'randomUUID' in crypto
    ? crypto.randomUUID()
    : `refund-${Date.now()}-${Math.random().toString(16).slice(2)}`;

export function RefundsPanel() {
  const { notify } = useToast();
  const [refundState, setRefundState] = useState<ReadState<RefundItem[]>>({ status: 'loading' });
  const [rejectedState, setRejectedState] = useState<ReadState<RejectedRefundRegistrationItem[]>>({ status: 'loading' });
  const [rejectionPage, setRejectionPage] = useState(1);
  const [rejectionTotalPages, setRejectionTotalPages] = useState(1);
  const [refundReloadKey, setRefundReloadKey] = useState(0);
  const [rejectedReloadKey, setRejectedReloadKey] = useState(0);

  const [orderId, setOrderId] = useState('');
  const [amount, setAmount] = useState('');
  const [currency, setCurrency] = useState<'' | 'IRR' | 'TOM'>('');
  const [destination, setDestination] = useState<'Wallet' | 'Gateway'>('Wallet');
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [verifying, setVerifying] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [outcomeUnknown, setOutcomeUnknown] = useState(false);
  const busyRef = useRef(false);
  const pendingRequestRef = useRef<{ key: string; body: CreateRefundBody } | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    setRefundState({ status: 'loading' });
    void listRefunds(undefined, controller.signal)
      .then((data) => {
        if (!controller.signal.aborted) setRefundState({ status: 'success', data });
      })
      .catch((cause) => {
        if (controller.signal.aborted || (cause instanceof DOMException && cause.name === 'AbortError')) return;
        setRefundState({ status: 'error', message: cause instanceof Error && cause.message ? cause.message : 'خواندن فهرست بازپرداخت‌ها انجام نشد.' });
      });
    return () => controller.abort();
  }, [refundReloadKey]);

  useEffect(() => {
    const controller = new AbortController();
    setRejectedState({ status: 'loading' });
    void listRejectedRefundRegistrations(rejectionPage, 20, controller.signal)
      .then((result) => {
        if (controller.signal.aborted) return;
        setRejectedState({ status: 'success', data: result.items });
        setRejectionTotalPages(result.totalPages);
      })
      .catch((cause) => {
        if (controller.signal.aborted || (cause instanceof DOMException && cause.name === 'AbortError')) return;
        setRejectedState({ status: 'error', message: cause instanceof Error && cause.message ? cause.message : 'خواندن فهرست ثبت‌های ردشده انجام نشد.' });
      });
    return () => controller.abort();
  }, [rejectionPage, rejectedReloadKey]);

  const refreshRefunds = useCallback(() => setRefundReloadKey((key) => key + 1), []);
  const refreshRejected = useCallback(() => setRejectedReloadKey((key) => key + 1), []);
  const refresh = useCallback(() => {
    refreshRefunds();
    refreshRejected();
  }, [refreshRefunds, refreshRejected]);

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
    if (!currency) { setFormError('واحد مبلغ را مطابق پرداخت سفارش انتخاب کنید.'); return; }

    busyRef.current = true;
    setBusy(true);
    try {
      const pending = pendingRequestRef.current ?? {
        key: newKey(),
        body: { orderId: orderId.trim(), amount: parsedAmount, currency, destination, reason: reason.trim() || null }
      };
      pendingRequestRef.current = pending;
      const refund = await createRefund(pending.body, pending.key);
      pendingRequestRef.current = null;
      setOutcomeUnknown(false);
      const unit = formatMoney(refund.amount, refund.currency);
      if (refund.status === 'Succeeded') notify(`${unit} به ${destinationLabels[refund.destination] ?? refund.destination} بازگشت شد.`, 'success');
      else if (refund.status === 'Requested') notify(`درخواست ${unit} ثبت شد و در انتظار تطبیق است.`, 'info');
      else notify(`بازپرداخت ${unit} ناموفق بود: ${refund.failureReason ?? 'نیازمند بررسی'}`, 'error');
      setAmount('');
      setReason('');
      refresh();
    } catch (cause) {
      // A network failure or server error may arrive after the financial action. Keep the exact
      // body and key so the operator's next attempt is an idempotent replay.
      if (!(cause instanceof ApiError) || cause.status === 0 || cause.status >= 500) setOutcomeUnknown(true);
      else pendingRequestRef.current = null;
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
          ? `${formatNumber(result.settled)} پرداخت از درگاه تأیید شد.`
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
            <input id="refund-order" value={orderId} onChange={(event) => setOrderId(event.target.value)} disabled={busy || outcomeUnknown} dir="ltr" />
          </div>
          <div className="field">
            <label htmlFor="refund-amount">مبلغ {currency === 'IRR' ? '(ریال)' : currency === 'TOM' ? '(تومان)' : ''}</label>
            <input
              id="refund-amount"
              value={amount}
              onChange={(event) => setAmount(event.target.value)}
              inputMode="numeric"
              disabled={busy || outcomeUnknown}
              dir="ltr"
            />
          </div>
          <div className="field">
            <label htmlFor="refund-currency">واحد پرداخت سفارش</label>
            <select id="refund-currency" value={currency} onChange={(event) => setCurrency(event.target.value as '' | 'IRR' | 'TOM')} disabled={busy || outcomeUnknown}>
              <option value="">انتخاب واحد</option>
              <option value="IRR">ریال</option>
              <option value="TOM">تومان</option>
            </select>
            <small>این انتخاب فقط با واحد پرداخت ثبت‌شدهٔ سفارش تطبیق داده می‌شود.</small>
          </div>
          <div className="field">
            <label htmlFor="refund-destination">مقصد</label>
            <select
              id="refund-destination"
              value={destination}
              onChange={(event) => setDestination(event.target.value as 'Wallet' | 'Gateway')}
              disabled={busy || outcomeUnknown}
            >
              <option value="Wallet">کیف پول</option>
              <option value="Gateway">بازگشت به درگاه</option>
            </select>
          </div>
          <div className="field">
            <label htmlFor="refund-reason">علت</label>
            <input id="refund-reason" value={reason} onChange={(event) => setReason(event.target.value)} disabled={busy || outcomeUnknown} />
          </div>
        </div>
        {formError && <p className={styles.error} role="alert">{formError}</p>}
        <div className={styles.formActions}>
          <button type="submit" className="button" disabled={busy}>
            {busy ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <RotateCcw aria-hidden="true" />}
            {outcomeUnknown ? 'پیگیری همان درخواست' : 'ثبت بازگشت'}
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

      <section aria-labelledby="refund-history-title">
        <h2 id="refund-history-title" className={styles.cardTitle}>سوابق بازپرداخت</h2>
        {refundState.status === 'loading' ? (
          <PageLoading label="در حال بارگذاری بازپرداخت‌ها…" />
        ) : refundState.status === 'error' ? (
          <PageError message={refundState.message} onRetry={refreshRefunds} />
        ) : refundState.data.length === 0 ? (
          <EmptyState title="بازگشت وجهی ثبت نشده است">
            وقتی بازپرداختی ثبت شود، مبلغ، مقصد و وضعیت آن اینجا نمایش داده می‌شود.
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
                {refundState.data.map((refund) => (
                  <tr key={refund.id}>
                    <td data-label="تاریخ">{formatTime(refund.createdAt)}</td>
                    <td data-label="سفارش" dir="ltr" title={refund.orderId}>{refund.orderId.slice(0, 8)}</td>
                    <td data-label="مبلغ">{formatMoney(refund.amount, refund.currency)}</td>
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
      </section>

      <section className={styles.card} aria-labelledby="rejected-refund-title">
        <h2 id="rejected-refund-title" className={styles.cardTitle}>ثبت بازپرداخت رد شده</h2>
        <p className={styles.hint}>برای پیگیری، پرداخت را با شناسهٔ تراکنش و شواهد مالی تطبیق دهید.</p>
        {rejectedState.status === 'loading' ? (
          <p role="status">در حال بارگذاری موارد…</p>
        ) : rejectedState.status === 'error' ? (
          <div role="alert">
            <p className={styles.error}>{rejectedState.message}</p>
            <button type="button" className="button button-secondary" onClick={refreshRejected}>تلاش دوباره برای خواندن این فهرست</button>
          </div>
        ) : rejectedState.data.length === 0 ? (
          <p className={styles.hint}>موردی برای نمایش ثبت نشده است.</p>
        ) : (
          <div className={styles.tableWrap}>
            <table className={styles.table}>
              <thead>
                <tr><th>زمان</th><th>سفارش</th><th>شناسه پرداخت</th><th>مبلغ</th><th>دلیل ثبت‌شده</th></tr>
              </thead>
              <tbody>
                {rejectedState.data.map((item) => (
                  <tr key={item.paymentTransactionId}>
                    <td data-label="زمان">{formatTime(item.occurredAt)}</td>
                    <td data-label="سفارش" dir="ltr" title={item.orderId}>{item.orderId}</td>
                    <td data-label="شناسه پرداخت" dir="ltr">{item.paymentTransactionId}</td>
                    <td data-label="مبلغ">{formatMoney(item.amount, item.currency)}</td>
                    <td data-label="دلیل ثبت‌شده" dir="ltr">{item.recordedReason}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        <div className={styles.formActions}>
          <button type="button" className="button button-secondary" onClick={() => setRejectionPage((page) => Math.max(1, page - 1))} disabled={rejectedState.status === 'loading' || rejectionPage <= 1}>
            صفحه قبل
          </button>
          <span aria-live="polite">صفحه {rejectionPage.toLocaleString('fa-IR')} از {rejectionTotalPages.toLocaleString('fa-IR')}</span>
          <button type="button" className="button button-secondary" onClick={() => setRejectionPage((page) => Math.min(rejectionTotalPages, page + 1))} disabled={rejectedState.status === 'loading' || rejectionPage >= rejectionTotalPages}>
            صفحه بعد
          </button>
        </div>
      </section>
    </>
  );
}
