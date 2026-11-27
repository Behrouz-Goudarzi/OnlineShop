import { useEffect, useRef, useState, type FormEvent } from 'react';
import { LoaderCircle } from 'lucide-react';
import { adjustStock } from '../../api/resources/inventory/actions/adjustStock';
import { listStockLedger } from '../../api/resources/inventory/actions/listStockLedger';
import type { StockLedgerItem } from '../../api/resources/inventory/types';
import { useToast } from '../../components/ui/ToastProvider';
import { formatDateTime, formatNumber, parseNumericInput } from '../../lib/format';
import { ProductPicker } from './ProductPicker';
import type { InventoryLookups } from './lookups';
import styles from './InventoryPage.module.css';

interface AdjustmentPanelProps {
  lookups: InventoryLookups;
  productNames: Record<string, string>;
  refreshKey: number;
  onChanged: () => void;
}

export function AdjustmentPanel({ lookups, productNames, refreshKey, onChanged }: AdjustmentPanelProps) {
  const { notify } = useToast();
  const [productId, setProductId] = useState('');
  const [locationId, setLocationId] = useState(lookups.locations[0]?.id ?? '');
  const [quantity, setQuantity] = useState('');
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [recent, setRecent] = useState<StockLedgerItem[]>([]);
  const busyRef = useRef(false);

  useEffect(() => {
    if (!locationId && lookups.locations[0]) setLocationId(lookups.locations[0].id);
  }, [locationId, lookups.locations]);

  useEffect(() => {
    const controller = new AbortController();
    listStockLedger(controller.signal)
      .then((rows) => setRecent(rows.filter((row) => row.kind === 'Adjustment').slice(0, 8)))
      .catch(() => undefined);
    return () => controller.abort();
  }, [refreshKey]);

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (busyRef.current) return;
    setError(null);

    const parsed = parseNumericInput(quantity);
    if (!productId) { setError('کالا را انتخاب کنید.'); return; }
    if (!locationId) { setError('محل نگهداری را انتخاب کنید.'); return; }
    if (parsed === null || !Number.isFinite(parsed) || parsed === 0) {
      setError('مقدار اصلاح باید عددی غیر از صفر باشد؛ برای کاهش موجودی علامت منفی بگذارید.');
      return;
    }
    if (!reason.trim()) { setError('دلیل اصلاح موجودی الزامی است.'); return; }

    const productLabel = productNames[productId] ?? 'کالای انتخابی';
    const locationLabel = lookups.locations.find((item) => item.id === locationId)?.name ?? 'محل انتخابی';
    const direction = parsed > 0 ? 'افزایش' : 'کاهش';
    if (!window.confirm(`${direction} ${formatNumber(Math.abs(parsed))} واحد برای «${productLabel}» در «${locationLabel}» ثبت شود؟`)) return;

    busyRef.current = true;
    setBusy(true);
    try {
      await adjustStock({ productId, locationId, quantity: parsed, reason: reason.trim() });
      notify('اصلاح موجودی ثبت شد.', 'success');
      setQuantity('');
      setReason('');
      onChanged();
    } catch (cause) {
      setError(cause instanceof Error && cause.message ? cause.message : 'ثبت اصلاح موجودی انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(false);
    }
  };

  return (
    <div className={styles.stack}>
      <form className={styles.card} onSubmit={submit} aria-label="اصلاح موجودی" noValidate>
        <h2 className={styles.cardTitle}>اصلاح سریع موجودی</h2>
        <p className={styles.note}>
          مقدار مثبت موجودی را اضافه و مقدار منفی آن را کم می‌کند. برای هر اصلاح، دلیل ثبت می‌شود.
        </p>
        <div className={styles.formGrid}>
          <div className="field">
            <label htmlFor="adjust-product">کالا</label>
            <ProductPicker id="adjust-product" value={productId} onChange={setProductId} disabled={busy} />
          </div>
          <div className="field">
            <label htmlFor="adjust-location">محل نگهداری</label>
            <select id="adjust-location" value={locationId} onChange={(event) => setLocationId(event.target.value)} disabled={busy}>
              {lookups.locations.length === 0 && <option value="">محلی ثبت نشده است</option>}
              {lookups.locations.map((location) => (
                <option key={location.id} value={location.id}>{location.name}</option>
              ))}
            </select>
          </div>
          <div className="field">
            <label htmlFor="adjust-quantity">مقدار (مثبت یا منفی)</label>
            <input
              id="adjust-quantity"
              value={quantity}
              onChange={(event) => setQuantity(event.target.value)}
              inputMode="numeric"
              placeholder="مثلاً 2500 یا -500"
              disabled={busy}
            />
          </div>
          <div className="field">
            <label htmlFor="adjust-reason">دلیل</label>
            <input
              id="adjust-reason"
              value={reason}
              onChange={(event) => setReason(event.target.value)}
              placeholder="مثلاً مغایرت شمارش انبار"
              disabled={busy}
            />
          </div>
        </div>
        {error && <p className={styles.error} role="alert">{error}</p>}
        <div className={styles.formActions}>
          <button type="submit" className="button" disabled={busy}>
            {busy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
            ثبت اصلاح
          </button>
        </div>
      </form>

      <section className={styles.card} aria-label="آخرین اصلاح‌ها">
        <h2 className={styles.cardTitle}>آخرین اصلاح‌ها</h2>
        {recent.length === 0 ? (
          <p className={styles.note}>اصلاحی ثبت نشده است.</p>
        ) : (
          <ul className={styles.list}>
            {recent.map((entry) => (
              <li key={entry.id}>
                <span>{productNames[entry.productId] ?? `کالای ${entry.productId.slice(0, 8)}`}</span>
                <span className={entry.quantity >= 0 ? styles.positive : styles.negative}>
                  {entry.quantity >= 0 ? '+' : '−'}{formatNumber(Math.abs(entry.quantity))}
                </span>
                <small>{formatDateTime(entry.occurredAt)}</small>
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  );
}
