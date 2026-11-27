import { useEffect, useRef, useState, type FormEvent } from 'react';
import { LoaderCircle, Plus, Receipt } from 'lucide-react';
import { listPurchaseReceipts } from '../../api/resources/inventory/actions/listPurchaseReceipts';
import { createPurchaseReceipt } from '../../api/resources/inventory/actions/createPurchaseReceipt';
import { addPurchaseReceiptLine } from '../../api/resources/inventory/actions/addPurchaseReceiptLine';
import { receivePurchaseReceipt } from '../../api/resources/inventory/actions/receivePurchaseReceipt';
import { cancelPurchaseReceipt } from '../../api/resources/inventory/actions/cancelPurchaseReceipt';
import type { PurchaseReceiptItem } from '../../api/resources/inventory/types';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { SidePanel } from '../../components/ui/SidePanel';
import { useToast } from '../../components/ui/ToastProvider';
import { formatAmount, formatDateTime, formatNumber, parseNumericInput } from '../../lib/format';
import { ProductPicker } from './ProductPicker';
import { receiptStatusLabels, type InventoryLookups } from './lookups';
import styles from './InventoryPage.module.css';

interface ReceiptsPanelProps {
  lookups: InventoryLookups;
  refreshKey: number;
  onChanged: () => void;
}

function nowLocalInput(): string {
  const now = new Date();
  const pad = (value: number) => String(value).padStart(2, '0');
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}T${pad(now.getHours())}:${pad(now.getMinutes())}`;
}

export function ReceiptsPanel({ lookups, refreshKey, onChanged }: ReceiptsPanelProps) {
  const { notify } = useToast();
  const [status, setStatus] = useState('');
  const [receipts, setReceipts] = useState<PurchaseReceiptItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [localKey, setLocalKey] = useState(0);

  const [supplierId, setSupplierId] = useState('');
  const [locationId, setLocationId] = useState('');
  const [invoiceNumber, setInvoiceNumber] = useState('');
  const [purchasedAt, setPurchasedAt] = useState(nowLocalInput);
  const [createBusy, setCreateBusy] = useState(false);
  const [createError, setCreateError] = useState<string | null>(null);
  const createBusyRef = useRef(false);

  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [lineProductId, setLineProductId] = useState('');
  const [lineQuantity, setLineQuantity] = useState('');
  const [lineUnitCost, setLineUnitCost] = useState('');
  const [lineCurrency, setLineCurrency] = useState('IRR');
  const [lineBusy, setLineBusy] = useState(false);
  const [lineError, setLineError] = useState<string | null>(null);
  const lineBusyRef = useRef(false);
  const [commandBusy, setCommandBusy] = useState(false);
  const commandBusyRef = useRef(false);

  useEffect(() => {
    if (!supplierId && lookups.suppliers[0]) setSupplierId(lookups.suppliers[0].id);
    if (!locationId && lookups.locations[0]) setLocationId(lookups.locations[0].id);
  }, [locationId, lookups.locations, lookups.suppliers, supplierId]);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    listPurchaseReceipts(status || undefined, controller.signal)
      .then(setReceipts)
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری رسیدها انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [localKey, refreshKey, status]);

  const selected = receipts.find((item) => item.id === selectedId) ?? null;

  const submitCreate = async (event: FormEvent) => {
    event.preventDefault();
    if (createBusyRef.current) return;
    setCreateError(null);
    if (!supplierId) { setCreateError('تأمین‌کننده را انتخاب کنید.'); return; }
    if (!locationId) { setCreateError('محل دریافت را انتخاب کنید.'); return; }
    if (!invoiceNumber.trim()) { setCreateError('شماره فاکتور الزامی است.'); return; }
    const parsedDate = new Date(purchasedAt);
    if (Number.isNaN(parsedDate.getTime())) { setCreateError('تاریخ خرید معتبر نیست.'); return; }

    createBusyRef.current = true;
    setCreateBusy(true);
    try {
      const result = await createPurchaseReceipt({
        supplierId,
        destinationLocationId: locationId,
        invoiceNumber: invoiceNumber.trim(),
        purchasedAt: parsedDate.toISOString()
      });
      notify(`رسید «${invoiceNumber.trim()}» ساخته شد؛ اکنون ردیف‌ها را اضافه کنید.`, 'success');
      setInvoiceNumber('');
      setPurchasedAt(nowLocalInput());
      setSelectedId(result.id);
      setLocalKey((key) => key + 1);
      onChanged();
    } catch (cause) {
      setCreateError(cause instanceof Error && cause.message ? cause.message : 'ساخت رسید انجام نشد.');
    } finally {
      createBusyRef.current = false;
      setCreateBusy(false);
    }
  };

  const submitLine = async (event: FormEvent) => {
    event.preventDefault();
    if (!selected || lineBusyRef.current) return;
    setLineError(null);
    if (selected.status !== 'Draft') { setLineError('فقط رسید پیش‌نویس قابل ویرایش است.'); return; }
    if (!lineProductId) { setLineError('کالا را انتخاب کنید.'); return; }
    const quantity = parseNumericInput(lineQuantity);
    if (quantity === null || quantity <= 0) { setLineError('مقدار باید عددی بزرگ‌تر از صفر باشد.'); return; }
    const unitCost = parseNumericInput(lineUnitCost);
    if (unitCost === null || unitCost < 0) { setLineError('بهای واحد باید عددی نامنفی باشد.'); return; }

    lineBusyRef.current = true;
    setLineBusy(true);
    try {
      await addPurchaseReceiptLine(selected.id, { productId: lineProductId, quantity, unitCost, currency: lineCurrency });
      notify('ردیف به رسید اضافه شد.', 'success');
      setLineQuantity('');
      setLineUnitCost('');
      setLocalKey((key) => key + 1);
      onChanged();
    } catch (cause) {
      setLineError(cause instanceof Error && cause.message ? cause.message : 'افزودن ردیف انجام نشد.');
    } finally {
      lineBusyRef.current = false;
      setLineBusy(false);
    }
  };

  const receive = async () => {
    if (!selected || commandBusyRef.current) return;
    if (!window.confirm(`رسید «${selected.invoiceNumber}» دریافت شود؟ موجودی ردیف‌ها به انبار اضافه می‌شود.`)) return;
    commandBusyRef.current = true;
    setCommandBusy(true);
    try {
      await receivePurchaseReceipt(selected.id);
      notify(`رسید «${selected.invoiceNumber}» دریافت شد.`, 'success');
      setLocalKey((key) => key + 1);
      onChanged();
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'دریافت رسید انجام نشد.', 'error');
    } finally {
      commandBusyRef.current = false;
      setCommandBusy(false);
    }
  };

  const cancel = async () => {
    if (!selected || commandBusyRef.current) return;
    if (!window.confirm(`رسید «${selected.invoiceNumber}» لغو شود؟ این کار برگشت‌پذیر نیست.`)) return;
    commandBusyRef.current = true;
    setCommandBusy(true);
    try {
      await cancelPurchaseReceipt(selected.id);
      notify(`رسید «${selected.invoiceNumber}» لغو شد.`, 'success');
      setLocalKey((key) => key + 1);
      onChanged();
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'لغو رسید انجام نشد.', 'error');
    } finally {
      commandBusyRef.current = false;
      setCommandBusy(false);
    }
  };

  return (
    <div className={styles.stack}>
      <form className={styles.card} onSubmit={submitCreate} aria-label="ساخت رسید خرید" noValidate>
        <h2 className={styles.cardTitle}>رسید خرید تازه</h2>
        <div className={styles.formGrid}>
          <div className="field">
            <label htmlFor="receipt-supplier">تأمین‌کننده</label>
            <select id="receipt-supplier" value={supplierId} onChange={(event) => setSupplierId(event.target.value)} disabled={createBusy}>
              {lookups.suppliers.length === 0 && <option value="">تأمین‌کننده‌ای ثبت نشده است</option>}
              {lookups.suppliers.map((supplier) => (
                <option key={supplier.id} value={supplier.id}>{supplier.name}</option>
              ))}
            </select>
          </div>
          <div className="field">
            <label htmlFor="receipt-location">محل دریافت</label>
            <select id="receipt-location" value={locationId} onChange={(event) => setLocationId(event.target.value)} disabled={createBusy}>
              {lookups.locations.length === 0 && <option value="">محلی ثبت نشده است</option>}
              {lookups.locations.map((location) => (
                <option key={location.id} value={location.id}>{location.name}</option>
              ))}
            </select>
          </div>
          <div className="field">
            <label htmlFor="receipt-invoice">شماره فاکتور</label>
            <input id="receipt-invoice" value={invoiceNumber} onChange={(event) => setInvoiceNumber(event.target.value)} disabled={createBusy} placeholder="مثلاً 1404-118" />
          </div>
          <div className="field">
            <label htmlFor="receipt-date">تاریخ خرید</label>
            <input id="receipt-date" type="datetime-local" value={purchasedAt} onChange={(event) => setPurchasedAt(event.target.value)} disabled={createBusy} />
          </div>
        </div>
        {createError && <p className={styles.error} role="alert">{createError}</p>}
        <div className={styles.formActions}>
          <button type="submit" className="button" disabled={createBusy}>
            {createBusy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
            ساخت رسید
          </button>
        </div>
      </form>

      <div className={styles.filters}>
        <select value={status} onChange={(event) => setStatus(event.target.value)} aria-label="فیلتر وضعیت رسید">
          <option value="">همهٔ وضعیت‌ها</option>
          <option value="Draft">پیش‌نویس</option>
          <option value="Received">دریافت‌شده</option>
          <option value="Cancelled">لغو‌شده</option>
        </select>
        <span className={styles.muted}>{formatNumber(receipts.length)} رسید</span>
      </div>

      {loading ? (
        <PageLoading label="در حال بارگذاری رسیدها…" />
      ) : error ? (
        <PageError message={error} />
      ) : receipts.length === 0 ? (
        <EmptyState title="رسیدی ثبت نشده است">نخستین فاکتور تأمین‌کننده را از فرم بالا بسازید.</EmptyState>
      ) : (
        <div className={styles.tableWrap}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>فاکتور</th>
                <th>تأمین‌کننده</th>
                <th>محل</th>
                <th>وضعیت</th>
                <th>ردیف</th>
                <th>مبلغ</th>
                <th>تاریخ</th>
                <th><span className="visually-hidden">عملیات</span></th>
              </tr>
            </thead>
            <tbody>
              {receipts.map((receipt) => (
                <tr key={receipt.id}>
                  <td data-label="فاکتور"><strong>{receipt.invoiceNumber}</strong></td>
                  <td data-label="تأمین‌کننده">{receipt.supplierName}</td>
                  <td data-label="محل">{receipt.locationName}</td>
                  <td data-label="وضعیت">
                    <span className={`${styles.badge} ${styles[receipt.status.toLowerCase()] ?? ''}`}>
                      {receipt.statusTitle || receiptStatusLabels[receipt.status] || receipt.status}
                    </span>
                  </td>
                  <td data-label="ردیف">{formatNumber(receipt.lineCount)}</td>
                  <td data-label="مبلغ">{formatAmount(receipt.total, receipt.currency)}</td>
                  <td data-label="تاریخ">{formatDateTime(receipt.purchasedAt)}</td>
                  <td data-label="عملیات">
                    <button type="button" className="button button-secondary" onClick={() => { setSelectedId(receipt.id); setLineError(null); }}>
                      <Receipt aria-hidden="true" />
                      باز کردن
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <SidePanel
        open={selected !== null}
        title="رسید خرید"
        description={selected ? `فاکتور ${selected.invoiceNumber}` : undefined}
        busy={commandBusy}
        onClose={() => setSelectedId(null)}
      >
        {selected && (
          <div className={styles.stack}>
            <dl className={styles.details}>
              <div><dt>تأمین‌کننده</dt><dd>{selected.supplierName}</dd></div>
              <div><dt>محل دریافت</dt><dd>{selected.locationName}</dd></div>
              <div><dt>وضعیت</dt><dd>{selected.statusTitle || receiptStatusLabels[selected.status] || selected.status}</dd></div>
              <div><dt>تعداد ردیف</dt><dd>{formatNumber(selected.lineCount)}</dd></div>
              <div><dt>مبلغ</dt><dd>{formatAmount(selected.total, selected.currency)}</dd></div>
              <div><dt>تاریخ خرید</dt><dd>{formatDateTime(selected.purchasedAt)}</dd></div>
              {selected.receivedAt && <div><dt>زمان دریافت</dt><dd>{formatDateTime(selected.receivedAt)}</dd></div>}
            </dl>

            {selected.status === 'Draft' ? (
              <>
                <form className={styles.card} onSubmit={submitLine} aria-label="افزودن ردیف به رسید" noValidate>
                  <h2 className={styles.cardTitle}>افزودن ردیف</h2>
                  <div className="field">
                    <label htmlFor="line-product">کالا</label>
                    <ProductPicker id="line-product" value={lineProductId} onChange={setLineProductId} disabled={lineBusy} />
                  </div>
                  <div className={styles.formGrid}>
                    <div className="field">
                      <label htmlFor="line-quantity">مقدار</label>
                      <input id="line-quantity" value={lineQuantity} onChange={(event) => setLineQuantity(event.target.value)} inputMode="numeric" disabled={lineBusy} />
                    </div>
                    <div className="field">
                      <label htmlFor="line-cost">بهای واحد</label>
                      <input id="line-cost" value={lineUnitCost} onChange={(event) => setLineUnitCost(event.target.value)} inputMode="numeric" disabled={lineBusy} />
                    </div>
                    <div className="field">
                      <label htmlFor="line-currency">ارز</label>
                      <select id="line-currency" value={lineCurrency} onChange={(event) => setLineCurrency(event.target.value)} disabled={lineBusy}>
                        <option value="IRR">ریال</option>
                        <option value="TOM">تومان</option>
                      </select>
                    </div>
                  </div>
                  {lineError && <p className={styles.error} role="alert">{lineError}</p>}
                  <div className={styles.formActions}>
                    <button type="submit" className="button button-secondary" disabled={lineBusy}>
                      {lineBusy ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Plus aria-hidden="true" />}
                      افزودن ردیف
                    </button>
                  </div>
                </form>

                <div className={styles.formActions}>
                  <button type="button" className="button button-danger" onClick={() => void cancel()} disabled={commandBusy}>
                    لغو رسید
                  </button>
                  <button type="button" className="button" onClick={() => void receive()} disabled={commandBusy || selected.lineCount === 0}>
                    {commandBusy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
                    دریافت رسید
                  </button>
                </div>
                {selected.lineCount === 0 && <p className={styles.note}>برای دریافت، دست‌کم یک ردیف لازم است.</p>}
              </>
            ) : (
              <p className={styles.note}>
                این رسید {selected.status === 'Received' ? 'دریافت شده' : 'لغو شده'} و دیگر قابل ویرایش نیست.
              </p>
            )}
          </div>
        )}
      </SidePanel>
    </div>
  );
}
