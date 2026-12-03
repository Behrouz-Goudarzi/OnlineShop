import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { LoaderCircle, PackageCheck, RotateCcw, StickyNote } from 'lucide-react';
import { getOrderDetail } from '../../api/resources/orders/actions/getOrderDetail';
import { getOrderTimeline } from '../../api/resources/orders/actions/getOrderTimeline';
import { shipOrder } from '../../api/resources/orders/actions/shipOrder';
import { cancelOrderLines } from '../../api/resources/orders/actions/cancelOrderLines';
import { addOrderNote } from '../../api/resources/orders/actions/addOrderNote';
import { createRefund } from '../../api/resources/payments/actions/createRefund';
import type { OrderDetail, OrderTimelineEntryItem } from '../../api/resources/orders/types';
import { useToast } from '../../components/ui/ToastProvider';
import { formatAmount, formatDateTime, formatNumber } from '../../lib/format';
import { orderStatusLabel } from '../../lib/orderStatus';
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

const refundKey = () =>
  typeof crypto !== 'undefined' && 'randomUUID' in crypto
    ? crypto.randomUUID()
    : `order-refund-${Date.now()}-${Math.random().toString(16).slice(2)}`;

/**
 * §6 fulfilment desk: ships part of an order, cancels what has not shipped, refunds the cancelled
 * money, leaves notes and shows the timeline. Every command is disabled while it is in flight.
 */
export function OrderFulfilmentPanel({ orderId, onChanged }: { orderId: string; onChanged: () => void }) {
  const { notify } = useToast();
  const [detail, setDetail] = useState<OrderDetail | null>(null);
  const [timeline, setTimeline] = useState<OrderTimelineEntryItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  const [shipQuantities, setShipQuantities] = useState<Record<string, string>>({});
  const [cancelQuantities, setCancelQuantities] = useState<Record<string, string>>({});
  const [carrier, setCarrier] = useState('');
  const [tracking, setTracking] = useState('');
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState<'ship' | 'cancel' | 'note' | 'refund' | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const busyRef = useRef(false);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    Promise.all([getOrderDetail(orderId, controller.signal), getOrderTimeline(orderId, controller.signal)])
      .then(([orderDetail, orderTimeline]) => {
        setDetail(orderDetail);
        setTimeline(orderTimeline.entries);
        setShipQuantities({});
        setCancelQuantities({});
      })
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری جزئیات سفارش انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [orderId, refreshKey]);

  const refresh = useCallback(() => setRefreshKey((key) => key + 1), []);

  const outstandingOf = (line: { quantity: number; shippedQuantity: number; canceledQuantity: number }) =>
    line.quantity - line.shippedQuantity - line.canceledQuantity;

  const collect = (source: Record<string, string>) =>
    Object.entries(source)
      .map(([orderLineId, value]) => ({ orderLineId, quantity: Number(value.replace(/[,\s]/g, '')) }))
      .filter((line) => Number.isFinite(line.quantity) && line.quantity > 0);

  const run = async (kind: 'ship' | 'cancel' | 'note', action: () => Promise<string>) => {
    if (busyRef.current) return;
    setFormError(null);
    busyRef.current = true;
    setBusy(kind);
    try {
      notify(await action(), 'success');
      onChanged();
      refresh();
    } catch (cause) {
      setFormError(cause instanceof Error && cause.message ? cause.message : 'عملیات انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(null);
    }
  };

  const submitShip = (event: FormEvent) => {
    event.preventDefault();
    const lines = collect(shipQuantities);
    if (lines.length === 0) { setFormError('مقدار ارسال برای حداقل یک قلم وارد کنید.'); return; }
    void run('ship', async () => {
      const result = await shipOrder(orderId, lines, carrier.trim() || null, tracking.trim() || null);
      setCarrier('');
      setTracking('');
      return result.partiallyShipped
        ? `ارسال جزئی ثبت شد؛ ${formatNumber(result.outstandingLines)} واحد هنوز در انبار است.`
        : 'همهٔ اقلام ارسال شدند.';
    });
  };

  const submitCancel = (event: FormEvent) => {
    event.preventDefault();
    const lines = collect(cancelQuantities);
    if (lines.length === 0) { setFormError('مقدار لغو برای حداقل یک قلم وارد کنید.'); return; }
    void run('cancel', async () => {
      const result = await cancelOrderLines(orderId, lines);
      return result.canceledAmount > 0
        ? `لغو ثبت شد. ${formatAmount(result.canceledAmount, detail?.currency ?? 'TOM')} آمادهٔ بازگشت به مشتری است.`
        : 'لغو ثبت شد.';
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

  const refundCanceled = async () => {
    if (!detail || busyRef.current) return;
    const canceled = detail.lines.reduce((sum, line) => sum + line.canceledQuantity, 0);
    if (canceled <= 0) return;
    const amount = Math.round(detail.lines.reduce((sum, line) => {
      const unit = line.quantity === 0 ? 0 : line.total / line.quantity;
      return sum + unit * line.canceledQuantity;
    }, 0));
    if (amount <= 0) return;
    if (!window.confirm(`مبلغ ${formatAmount(amount, detail.currency)} به کیف پول مشتری بازگردد؟`)) return;

    busyRef.current = true;
    setBusy('refund');
    setFormError(null);
    try {
      await createRefund({ orderId, amount, currency: detail.currency, destination: 'Wallet', reason: 'لغو جزئی سفارش' }, refundKey());
      notify(`بازگشت ${formatAmount(amount, detail.currency)} ثبت شد.`, 'success');
      refresh();
    } catch (cause) {
      setFormError(cause instanceof Error && cause.message ? cause.message : 'بازگشت وجه انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(null);
    }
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
  const canceledQuantity = detail.lines.reduce((sum, line) => sum + line.canceledQuantity, 0);
  const notes = timeline.filter((entry) => entry.kind === 'Note');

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
            <p className={styles.hint}>لغو فقط برای اقلامی است که هنوز ارسال نشده‌اند؛ کالا به انبار برمی‌گردد.</p>
            <button type="submit" className="button button-secondary" disabled={busy !== null}>
              {busy === 'cancel' ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <RotateCcw aria-hidden="true" />}
              لغو اقلام انتخاب‌شده
            </button>
          </form>
        </div>
      )}

      {canceledQuantity > 0 && (
        <button type="button" className="button button-secondary" onClick={() => void refundCanceled()} disabled={busy !== null}>
          {busy === 'refund' ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <RotateCcw aria-hidden="true" />}
          بازگشت وجه اقلام لغوشده
        </button>
      )}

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
    </section>
  );
}
