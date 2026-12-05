import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { LoaderCircle, PackageCheck, RotateCcw, StickyNote } from 'lucide-react';
import { getOrderDetail } from '../../api/resources/orders/actions/getOrderDetail';
import { getOrderTimeline } from '../../api/resources/orders/actions/getOrderTimeline';
import { shipOrder } from '../../api/resources/orders/actions/shipOrder';
import { cancelOrderLines } from '../../api/resources/orders/actions/cancelOrderLines';
import { addOrderNote } from '../../api/resources/orders/actions/addOrderNote';
import { listRefunds } from '../../api/resources/payments/actions/listRefunds';
import type { RefundItem } from '../../api/resources/payments/types';
import type { OrderDetail, OrderTimelineEntryItem } from '../../api/resources/orders/types';
import { useToast } from '../../components/ui/ToastProvider';
import { formatAmount, formatDateTime, formatNumber, toLatinDigits } from '../../lib/format';
import { orderStatusLabel } from '../../lib/orderStatus';
import { CancellationReceiptLookup } from './CancellationReceiptLookup';
import styles from './OrderFulfilmentPanel.module.css';

const shippableStatuses = new Set(['Paid', 'Processing', 'PartiallyShipped']);
const timelineLabels: Record<string, string> = {
  Created: 'ثبت سفارش',
  StatusChanged: 'تغییر وضعیت',
  LineShipped: 'ارسال قلم',
  LineCanceled: 'لغو قلم',
  Note: 'یادداشت',
  DeliveryFailed: 'تحویل ناموفق',
  PaymentSettled: 'تسویه پرداخت'
};

/** §6 fulfilment desk: ships, cancels, leaves notes and shows order history. */
export function OrderFulfilmentPanel(props: { orderId: string; onChanged: () => void }) {
  return <OrderFulfilmentPanelForOrder key={props.orderId} {...props} />;
}

function OrderFulfilmentPanelForOrder({ orderId, onChanged }: { orderId: string; onChanged: () => void }) {
  const { notify } = useToast();
  const [detail, setDetail] = useState<OrderDetail | null>(null);
  const [timeline, setTimeline] = useState<OrderTimelineEntryItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const [refundRefreshKey, setRefundRefreshKey] = useState(0);
  const [refundHistory, setRefundHistory] = useState<
    | { orderId: string; status: 'loading' }
    | { orderId: string; status: 'error'; message: string }
    | { orderId: string; status: 'loaded'; items: RefundItem[] }
    | null
  >(null);

  const [shipQuantities, setShipQuantities] = useState<Record<string, string>>({});
  const [cancelQuantities, setCancelQuantities] = useState<Record<string, string>>({});
  const [carrier, setCarrier] = useState('');
  const [tracking, setTracking] = useState('');
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState<'ship' | 'cancel' | 'note' | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const [cancelOutcome, setCancelOutcome] = useState<{ orderId: string; message: string; incomplete: boolean } | null>(null);
  const busyRef = useRef(false);
  const actionOwnerActive = useRef(true);

  useEffect(() => {
    actionOwnerActive.current = true;
    return () => { actionOwnerActive.current = false; };
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    let active = true;
    setLoading(true);
    setError(null);
    Promise.all([getOrderDetail(orderId, controller.signal), getOrderTimeline(orderId, controller.signal)])
      .then(([orderDetail, orderTimeline]) => {
        if (!active) return;
        setDetail(orderDetail);
        setTimeline(orderTimeline.entries);
        setShipQuantities({});
        setCancelQuantities({});
      })
      .catch((cause) => {
        if (!active || (cause instanceof DOMException && cause.name === 'AbortError')) return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری جزئیات سفارش انجام نشد.');
      })
      .finally(() => {
        if (active && !controller.signal.aborted) setLoading(false);
      });
    return () => {
      active = false;
      controller.abort();
    };
  }, [orderId, refreshKey]);

  useEffect(() => {
    const controller = new AbortController();
    setRefundHistory({ orderId, status: 'loading' });
    void listRefunds(orderId, controller.signal)
      .then((items) => {
        if (!controller.signal.aborted) setRefundHistory({ orderId, status: 'loaded', items });
      })
      .catch((cause) => {
        if (controller.signal.aborted || (cause instanceof DOMException && cause.name === 'AbortError')) return;
        setRefundHistory({
          orderId,
          status: 'error',
          message: cause instanceof Error && cause.message ? cause.message : 'خواندن سوابق بازپرداخت انجام نشد.'
        });
      });
    return () => controller.abort();
  }, [orderId, refundRefreshKey]);

  const refresh = useCallback(() => {
    setRefreshKey((key) => key + 1);
    setRefundRefreshKey((key) => key + 1);
  }, []);
  const refreshRefundHistory = useCallback(() => setRefundRefreshKey((key) => key + 1), []);

  const outstandingOf = (line: { quantity: number; shippedQuantity: number; canceledQuantity: number }) =>
    line.quantity - line.shippedQuantity - line.canceledQuantity;

  const collect = (source: Record<string, string>) => {
    const lines: Array<{ orderLineId: string; quantity: number }> = [];
    for (const [orderLineId, rawValue] of Object.entries(source)) {
      if (!rawValue.trim()) continue;

      const line = detail?.lines.find((candidate) => candidate.id === orderLineId);
      const productName = line?.productName ?? 'قلم سفارش';
      const normalized = toLatinDigits(rawValue).trim();
      const sign = normalized[0] === '-' || normalized[0] === '+' ? normalized[0] : '';
      const unsigned = sign ? normalized.slice(1) : normalized;
      const decimalParts = unsigned.split(/[.٫]/);
      const [integerPart, fractionPart] = decimalParts;
      const hasCommaGrouping = integerPart?.includes(',') ?? false;
      const hasArabicGrouping = integerPart?.includes('٬') ?? false;
      const groupingSeparator = hasCommaGrouping ? ',' : hasArabicGrouping ? '٬' : null;
      const groups = integerPart && groupingSeparator ? integerPart.split(groupingSeparator) : [integerPart ?? ''];
      const validInteger = groupingSeparator
        ? !hasCommaGrouping || !hasArabicGrouping
          ? /^\d{1,3}$/.test(groups[0]) && groups.slice(1).every((group) => /^\d{3}$/.test(group))
          : false
        : /^\d+$/.test(integerPart ?? '');
      const validDecimal = decimalParts.length <= 2
        && (decimalParts.length === 1 || Boolean(fractionPart && /^\d+$/.test(fractionPart)));
      const validFraction = fractionPart === undefined || /^\d+$/.test(fractionPart);
      const quantity = validInteger && validDecimal && validFraction && integerPart
        ? Number(`${sign}${groups.join('')}${fractionPart === undefined ? '' : `.${fractionPart}`}`)
        : Number.NaN;

      if (!Number.isFinite(quantity)) {
        return { lines, error: `مقدار واردشده برای «${productName}» قابل خواندن نیست؛ قالب عدد را بررسی کنید.` };
      }
      if (quantity <= 0) {
        return { lines, error: `مقدار «${productName}» باید بزرگ‌تر از صفر باشد.` };
      }

      const outstanding = line ? outstandingOf(line) : 0;
      if (quantity > outstanding) {
        return { lines, error: `مقدار «${productName}» از ماندهٔ نمایش‌داده‌شده (${formatNumber(outstanding)}) بیشتر است.` };
      }

      lines.push({ orderLineId, quantity });
    }
    return { lines, error: null };
  };

  const run = async (kind: 'ship' | 'cancel' | 'note', action: () => Promise<string>) => {
    if (busyRef.current) return;
    setFormError(null);
    busyRef.current = true;
    setBusy(kind);
    try {
      const message = await action();
      if (actionOwnerActive.current) notify(message, 'success');
      onChanged();
      if (actionOwnerActive.current) refresh();
    } catch (cause) {
      if (actionOwnerActive.current) {
        setFormError(cause instanceof Error && cause.message ? cause.message : 'عملیات انجام نشد.');
      }
    } finally {
      busyRef.current = false;
      if (actionOwnerActive.current) setBusy(null);
    }
  };

  const submitShip = (event: FormEvent) => {
    event.preventDefault();
    const collected = collect(shipQuantities);
    if (collected.error) { setFormError(collected.error); return; }
    const lines = collected.lines;
    if (lines.length === 0) { setFormError('مقدار ارسال برای حداقل یک قلم وارد کنید.'); return; }
    void run('ship', async () => {
      const result = await shipOrder(orderId, lines, carrier.trim() || null, tracking.trim() || null);
      setCarrier('');
      setTracking('');
      return result.outstandingLines === 0
        ? 'ارسال ثبت شد. از این سفارش مقداری برای ارسال باقی نمانده است.'
        : `ارسال جزئی ثبت شد؛ ${formatNumber(result.outstandingLines)} واحد از سفارش برای ارسال باقی مانده است.`;
    });
  };

  const submitCancel = (event: FormEvent) => {
    event.preventDefault();
    const collected = collect(cancelQuantities);
    if (collected.error) { setFormError(collected.error); return; }
    const lines = collected.lines;
    if (lines.length === 0) { setFormError('مقدار لغو برای حداقل یک قلم وارد کنید.'); return; }
    void run('cancel', async () => {
      const result = await cancelOrderLines(orderId, lines);
      const incomplete = result.restockedLines < lines.length;
      const message = `لغو ثبت شد. مبلغ اقلام لغوشده در این عملیات: ${formatAmount(result.canceledAmount, detail?.currency ?? 'TOM')}. انبار برای ${formatNumber(result.restockedLines)} از ${formatNumber(lines.length)} قلم، گردش جدید گزارش کرد.${incomplete ? ' نتیجهٔ ثبت در انبار کامل نیست و نیازمند بررسی است.' : ''}`;
      setCancelOutcome({ orderId, message, incomplete });
      return message;
    });
  };

  const submitNote = (event: FormEvent) => {
    event.preventDefault();
    if (!note.trim()) { setFormError('متن یادداشت خالی است.'); return; }
    void run('note', async () => {
      await addOrderNote(orderId, note.trim());
      setNote('');
      return 'یادداشت ثبت شد.';
    });
  };

  if (loading) {
    return <p className={styles.state} role="status"><LoaderCircle className={styles.spinner} aria-hidden="true" /> در حال بارگذاری اقلام…</p>;
  }
  if (error) {
    return (
      <p className={styles.error} role="alert">
        {error}
        <button type="button" className="button button-secondary" onClick={refresh}>تلاش دوباره</button>
      </p>
    );
  }
  if (!detail) return null;

  const canFulfil = shippableStatuses.has(detail.status);
  const hasOutstanding = detail.lines.some((line) => outstandingOf(line) > 0);
  const notes = timeline.filter((entry) => entry.kind === 'Note');
  const currentRefundHistory = refundHistory?.orderId === orderId ? refundHistory : null;

  return (
    <section className={styles.panel} aria-label="انجام سفارش">
      <h3 className={styles.title}>اقلام و ارسال</h3>
      <div className={styles.tableWrap}>
        <table className={styles.table}>
          <thead>
            <tr>
              <th>کالا</th>
              <th>سفارش</th>
              <th>ارسال‌شده</th>
              <th>لغوشده</th>
              <th>باقی‌مانده</th>
              <th>ارسال</th>
              <th>لغو</th>
            </tr>
          </thead>
          <tbody>
            {detail.lines.map((line) => {
              const outstanding = outstandingOf(line);
              return (
                <tr key={line.id}>
                  <td data-label="کالا">{line.productName}</td>
                  <td data-label="سفارش">{formatNumber(line.quantity)}</td>
                  <td data-label="ارسال‌شده">{formatNumber(line.shippedQuantity)}</td>
                  <td data-label="لغوشده">{formatNumber(line.canceledQuantity)}</td>
                  <td data-label="باقی‌مانده">{formatNumber(outstanding)}</td>
                  <td data-label="ارسال">
                    <input
                      value={shipQuantities[line.id] ?? ''}
                      onChange={(event) => setShipQuantities((current) => ({ ...current, [line.id]: event.target.value }))}
                      inputMode="decimal"
                      disabled={!canFulfil || outstanding <= 0 || busy !== null}
                      aria-label={`مقدار ارسال ${line.productName}`}
                      placeholder={outstanding > 0 ? String(outstanding) : '—'}
                    />
                  </td>
                  <td data-label="لغو">
                    <input
                      value={cancelQuantities[line.id] ?? ''}
                      onChange={(event) => setCancelQuantities((current) => ({ ...current, [line.id]: event.target.value }))}
                      inputMode="decimal"
                      disabled={!canFulfil || outstanding <= 0 || busy !== null}
                      aria-label={`مقدار لغو ${line.productName}`}
                      placeholder={outstanding > 0 ? String(outstanding) : '—'}
                    />
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>

      {formError && <p className={styles.error} role="alert">{formError}</p>}

      {canFulfil && hasOutstanding && (
        <div className={styles.actions}>
          <form className={styles.inline} onSubmit={submitShip}>
            <div className="field">
              <label htmlFor="ship-carrier">شرکت حمل</label>
              <input id="ship-carrier" value={carrier} onChange={(event) => setCarrier(event.target.value)} disabled={busy !== null} />
            </div>
            <div className="field">
              <label htmlFor="ship-tracking">کد رهگیری</label>
              <input id="ship-tracking" value={tracking} onChange={(event) => setTracking(event.target.value)} disabled={busy !== null} dir="ltr" />
            </div>
            <button type="submit" className="button" disabled={busy !== null}>
              {busy === 'ship' ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <PackageCheck aria-hidden="true" />}
              ثبت ارسال
            </button>
          </form>
          <form className={styles.inline} onSubmit={submitCancel}>
            <p className={styles.hint}>لغو فقط برای اقلامی است که هنوز ارسال نشده‌اند. نتیجهٔ ثبت گردش انبار پس از پاسخ عملیات نمایش داده می‌شود.</p>
            {cancelOutcome?.orderId === orderId && (
              <p className={cancelOutcome.incomplete ? styles.error : styles.hint} role={cancelOutcome.incomplete ? 'alert' : 'status'}>
                {cancelOutcome.message}
              </p>
            )}
            <button type="submit" className="button button-secondary" disabled={busy !== null}>
              {busy === 'cancel' ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <RotateCcw aria-hidden="true" />}
              لغو اقلام انتخاب‌شده
            </button>
          </form>
        </div>
      )}

      <CancellationReceiptLookup orderId={orderId} />

      <h3 className={styles.title}>یادداشت</h3>
      <form className={styles.inline} onSubmit={submitNote}>
        <div className="field">
          <label htmlFor="order-note">یادداشت کارشناس</label>
          <textarea
            id="order-note"
            value={note}
            onChange={(event) => setNote(event.target.value)}
            rows={2}
            maxLength={2000}
            disabled={busy !== null}
            placeholder="مثلاً مشتری خواست بسته‌بندی هدیه شود."
          />
        </div>
        <button type="submit" className="button button-secondary" disabled={busy !== null || !note.trim()}>
          {busy === 'note' ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <StickyNote aria-hidden="true" />}
          ثبت یادداشت
        </button>
      </form>

      <h3 className={styles.title}>تاریخچه</h3>
      <ol className={styles.timeline}>
        {timeline.length === 0 && <li className={styles.hint}>هنوز رویدادی ثبت نشده است.</li>}
        {timeline.map((entry) => (
          <li key={entry.id}>
            <span className={styles.timelineKind}>{timelineLabels[entry.kind] ?? entry.kind}</span>
            <span className={styles.timelineBody}>
              {entry.fromStatus && entry.toStatus
                ? `${orderStatusLabel(entry.fromStatus)} ← ${orderStatusLabel(entry.toStatus)}`
                : entry.toStatus ? orderStatusLabel(entry.toStatus) : null}
              {entry.note ? ` — ${entry.note}` : ''}
            </span>
            <span className={styles.timelineMeta}>{formatDateTime(entry.occurredAt)}</span>
          </li>
        ))}
      </ol>
      {notes.length > 0 && <p className={styles.hint}>{formatNumber(notes.length)} یادداشت ثبت شده است.</p>}

      <section aria-labelledby="order-refund-history-title">
        <h3 id="order-refund-history-title" className={styles.title}>سوابق بازپرداخت سفارش</h3>
        <p className={styles.hint}>این موارد سوابق مالی کل سفارش هستند و به‌تنهایی بازپرداخت یک قلم خاص را ثابت نمی‌کنند.</p>
        {!currentRefundHistory || currentRefundHistory.status === 'loading' ? (
          <p role="status">در حال خواندن سوابق بازپرداخت…</p>
        ) : currentRefundHistory.status === 'error' ? (
          <p className={styles.error} role="alert">
            {currentRefundHistory.message}
            <button type="button" className="button button-secondary" onClick={refreshRefundHistory}>تلاش دوباره</button>
          </p>
        ) : currentRefundHistory.items.length === 0 ? (
          <p className={styles.hint}>برای این سفارش سابقهٔ بازپرداختی ثبت نشده است. خالی بودن فهرست مجوز ثبت بازپرداخت نیست.</p>
        ) : (
          <div className={styles.tableWrap}>
            <table className={styles.table}>
              <thead><tr><th>مبلغ</th><th>وضعیت</th></tr></thead>
              <tbody>
                {currentRefundHistory.items.map((refund) => (
                  <tr key={refund.id}>
                    <td data-label="مبلغ">{formatAmount(refund.amount, refund.currency)}</td>
                    <td data-label="وضعیت">{{ Requested: 'در انتظار', Succeeded: 'انجام‌شده', Failed: 'ناموفق' }[refund.status] ?? refund.status}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </section>
  );
}
