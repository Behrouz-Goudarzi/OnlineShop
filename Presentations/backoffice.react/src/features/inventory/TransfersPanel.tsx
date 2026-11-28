import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { ArrowRightLeft, LoaderCircle, Plus, X } from 'lucide-react';
import { cancelTransfer } from '../../api/resources/inventory/actions/cancelTransfer';
import { createTransfer } from '../../api/resources/inventory/actions/createTransfer';
import { listTransfers } from '../../api/resources/inventory/actions/listTransfers';
import { receiveTransfer } from '../../api/resources/inventory/actions/receiveTransfer';
import { shipTransfer } from '../../api/resources/inventory/actions/shipTransfer';
import type { TransferItem } from '../../api/resources/inventory/types';
import { useToast } from '../../components/ui/ToastProvider';
import { formatDateTime, formatNumber, parseNumericInput } from '../../lib/format';
import { ProductPicker } from './ProductPicker';
import type { InventoryLookups } from './lookups';
import styles from './InventoryPage.module.css';

interface TransfersPanelProps {
  lookups: InventoryLookups;
  productNames: Record<string, string>;
  refreshKey: number;
  onChanged: () => void;
}

interface DraftLine {
  productId: string;
  quantity: string;
}

const statusFilters = [
  { value: '', label: 'همه' },
  { value: 'Requested', label: 'درخواست‌شده' },
  { value: 'InTransit', label: 'در مسیر' },
  { value: 'PartiallyReceived', label: 'دریافت جزئی' },
  { value: 'Received', label: 'دریافت‌شده' },
  { value: 'Cancelled', label: 'لغوشده' }
];

/**
 * skill: data-table — warehouse transfers. The form only *requests* a transfer; stock moves on
 * "ship" (out of the source) and on each "receive" (into the destination), so the ledger always
 * shows where the goods are.
 */
export function TransfersPanel({ lookups, productNames, refreshKey, onChanged }: TransfersPanelProps) {
  const { notify } = useToast();
  const [rows, setRows] = useState<TransferItem[]>([]);
  const [status, setStatus] = useState('');
  const [from, setFrom] = useState(lookups.locations[0]?.id ?? '');
  const [to, setTo] = useState(lookups.locations[1]?.id ?? '');
  const [note, setNote] = useState('');
  const [lines, setLines] = useState<DraftLine[]>([{ productId: '', quantity: '' }]);
  const [busy, setBusy] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [receiving, setReceiving] = useState<{ id: string; quantities: Record<string, string> } | null>(null);
  const busyRef = useRef(false);

  useEffect(() => {
    if (!from && lookups.locations[0]) setFrom(lookups.locations[0].id);
    if (!to && lookups.locations[1]) setTo(lookups.locations[1].id);
  }, [from, to, lookups.locations]);

  const load = useCallback(
    (signal?: AbortSignal) => {
      listTransfers(status || undefined, signal)
        .then(setRows)
        .catch((cause) => {
          if (cause instanceof DOMException && cause.name === 'AbortError') return;
          setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری انتقال‌ها انجام نشد.');
        });
    },
    [status]
  );

  useEffect(() => {
    const controller = new AbortController();
    load(controller.signal);
    return () => controller.abort();
  }, [load, refreshKey]);

  const run = async (key: string, action: () => Promise<unknown>, success: string) => {
    if (busyRef.current) return;
    busyRef.current = true;
    setBusy(key);
    setError(null);
    try {
      await action();
      notify(success, 'success');
      onChanged();
    } catch (cause) {
      setError(cause instanceof Error && cause.message ? cause.message : 'عملیات انتقال انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(null);
    }
  };

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);
    if (!from || !to) { setError('مبدأ و مقصد را انتخاب کنید.'); return; }
    if (from === to) { setError('مبدأ و مقصد باید متفاوت باشند.'); return; }

    const parsed = lines
      .map((line) => ({ productId: line.productId, quantity: parseNumericInput(line.quantity) }))
      .filter((line) => line.productId);
    if (parsed.length === 0) { setError('حداقل یک کالا اضافه کنید.'); return; }
    if (parsed.some((line) => line.quantity === null || line.quantity <= 0)) {
      setError('مقدار هر قلم باید عددی بزرگ‌تر از صفر باشد.');
      return;
    }
    const unique = new Set(parsed.map((line) => line.productId));
    if (unique.size !== parsed.length) { setError('هر کالا فقط یک بار در انتقال می‌آید.'); return; }

    await run(
      'create',
      () =>
        createTransfer({
          fromLocationId: from,
          toLocationId: to,
          note: note.trim() || null,
          lines: parsed.map((line) => ({ productId: line.productId, quantity: line.quantity as number }))
        }),
      'درخواست انتقال ثبت شد.'
    );
    setLines([{ productId: '', quantity: '' }]);
    setNote('');
  };

  const startReceive = (transfer: TransferItem) => {
    setReceiving({
      id: transfer.id,
      quantities: Object.fromEntries(transfer.lines.map((line) => [line.productId, String(line.outstanding)]))
    });
  };

  const confirmReceive = async (transfer: TransferItem) => {
    if (!receiving) return;
    const payload = transfer.lines
      .map((line) => ({ productId: line.productId, quantity: parseNumericInput(receiving.quantities[line.productId] ?? '') ?? 0 }))
      .filter((line) => line.quantity > 0);
    if (payload.length === 0) { setError('مقدار دریافتی را وارد کنید.'); return; }
    await run(`receive-${transfer.id}`, () => receiveTransfer(transfer.id, payload), 'دریافت ثبت شد.');
    setReceiving(null);
  };

  return (
    <div className={styles.stack}>
      <form className={styles.card} onSubmit={submit} aria-label="درخواست انتقال بین انبارها" noValidate>
        <h2 className={styles.cardTitle}>انتقال بین انبارها</h2>
        <p className={styles.note}>
          با ثبت درخواست، موجودی جابه‌جا نمی‌شود. با «ارسال» کالا از مبدأ خارج و با «دریافت» در مقصد ثبت می‌شود؛
          باقی‌ماندهٔ ارسال‌نشده در لغو به مبدأ برمی‌گردد.
        </p>
        <div className={styles.formGrid}>
          <div className="field">
            <label htmlFor="transfer-from">از انبار</label>
            <select id="transfer-from" value={from} onChange={(event) => setFrom(event.target.value)} disabled={busy !== null}>
              {lookups.locations.map((location) => (
                <option key={location.id} value={location.id}>{location.name}</option>
              ))}
            </select>
          </div>
          <div className="field">
            <label htmlFor="transfer-to">به انبار</label>
            <select id="transfer-to" value={to} onChange={(event) => setTo(event.target.value)} disabled={busy !== null}>
              {lookups.locations.map((location) => (
                <option key={location.id} value={location.id}>{location.name}</option>
              ))}
            </select>
          </div>
          <div className="field">
            <label htmlFor="transfer-note">یادداشت</label>
            <input id="transfer-note" value={note} onChange={(event) => setNote(event.target.value)} placeholder="مثلاً تأمین شعبه" disabled={busy !== null} />
          </div>
        </div>

        <div className={styles.stack}>
          {lines.map((line, index) => (
            <div className={styles.formGrid} key={index}>
              <div className="field">
                <label htmlFor={`transfer-product-${index}`}>کالا</label>
                <ProductPicker
                  id={`transfer-product-${index}`}
                  value={line.productId}
                  onChange={(value) => setLines((current) => current.map((item, i) => (i === index ? { ...item, productId: value } : item)))}
                  disabled={busy !== null}
                />
              </div>
              <div className="field">
                <label htmlFor={`transfer-quantity-${index}`}>مقدار</label>
                <input
                  id={`transfer-quantity-${index}`}
                  value={line.quantity}
                  inputMode="numeric"
                  onChange={(event) => setLines((current) => current.map((item, i) => (i === index ? { ...item, quantity: event.target.value } : item)))}
                  disabled={busy !== null}
                />
              </div>
              <div className={styles.formActions}>
                <button
                  type="button"
                  className="button button-secondary"
                  onClick={() => setLines((current) => (current.length === 1 ? current : current.filter((_, i) => i !== index)))}
                  disabled={busy !== null || lines.length === 1}
                  aria-label="حذف این قلم"
                >
                  <X aria-hidden="true" />
                </button>
              </div>
            </div>
          ))}
          <div className={styles.formActions}>
            <button type="button" className="button button-secondary" onClick={() => setLines((current) => [...current, { productId: '', quantity: '' }])} disabled={busy !== null}>
              <Plus aria-hidden="true" />
              افزودن قلم
            </button>
            <button type="submit" className="button" disabled={busy !== null}>
              {busy === 'create' && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
              ثبت درخواست انتقال
            </button>
          </div>
        </div>
        {error && <p className={styles.error} role="alert">{error}</p>}
      </form>

      <section className={styles.card} aria-label="فهرست انتقال‌ها">
        <div className={styles.formActions}>
          <div className="field">
            <label htmlFor="transfer-status">وضعیت</label>
            <select id="transfer-status" value={status} onChange={(event) => setStatus(event.target.value)}>
              {statusFilters.map((option) => (
                <option key={option.value} value={option.value}>{option.label}</option>
              ))}
            </select>
          </div>
        </div>

        {rows.length === 0 ? (
          <p className={styles.note}>انتقالی با این وضعیت ثبت نشده است.</p>
        ) : (
          <ul className={styles.list}>
            {rows.map((transfer) => {
              const fromName = lookups.locations.find((item) => item.id === transfer.fromLocationId)?.name ?? '—';
              const toName = lookups.locations.find((item) => item.id === transfer.toLocationId)?.name ?? '—';
              const canShip = transfer.status === 'Requested';
              const canReceive = transfer.status === 'InTransit' || transfer.status === 'PartiallyReceived';
              const canCancel = canShip || canReceive;
              return (
                <li key={transfer.id} className={styles.listItem}>
                  <div>
                    <strong>
                      <ArrowRightLeft aria-hidden="true" /> {fromName} → {toName}
                    </strong>
                    <small>
                      {formatDateTime(transfer.requestedAt)} · {transfer.lines.length} قلم
                      {transfer.note ? ` · ${transfer.note}` : ''}
                    </small>
                  </div>
                  <span className={styles.badge}>{transfer.statusTitle}</span>
                  <div className={styles.formActions}>
                    {canShip && (
                      <button type="button" className="button button-secondary" onClick={() => run(`ship-${transfer.id}`, () => shipTransfer(transfer.id), 'انتقال ارسال شد.')} disabled={busy !== null}>
                        ارسال
                      </button>
                    )}
                    {canReceive && (
                      <button type="button" className="button button-secondary" onClick={() => startReceive(transfer)} disabled={busy !== null}>
                        دریافت
                      </button>
                    )}
                    {canCancel && (
                      <button
                        type="button"
                        className="button button-secondary"
                        onClick={() => {
                          if (window.confirm('این انتقال لغو شود؟ باقی‌ماندهٔ ارسال‌نشده به مبدأ برمی‌گردد.')) {
                            run(`cancel-${transfer.id}`, () => cancelTransfer(transfer.id), 'انتقال لغو شد.');
                          }
                        }}
                        disabled={busy !== null}
                      >
                        لغو
                      </button>
                    )}
                  </div>

                  {receiving?.id === transfer.id && (
                    <div className={styles.stack}>
                      {transfer.lines.map((line) => (
                        <div className="field" key={line.productId}>
                          <label htmlFor={`receive-${transfer.id}-${line.productId}`}>
                            {productNames[line.productId] ?? line.productId.slice(0, 8)} — در راه: {formatNumber(line.outstanding)}
                          </label>
                          <input
                            id={`receive-${transfer.id}-${line.productId}`}
                            value={receiving.quantities[line.productId] ?? ''}
                            inputMode="numeric"
                            onChange={(event) =>
                              setReceiving((current) =>
                                current ? { ...current, quantities: { ...current.quantities, [line.productId]: event.target.value } } : current
                              )
                            }
                          />
                        </div>
                      ))}
                      <div className={styles.formActions}>
                        <button type="button" className="button button-secondary" onClick={() => setReceiving(null)}>انصراف</button>
                        <button type="button" className="button" onClick={() => confirmReceive(transfer)} disabled={busy !== null}>
                          {busy === `receive-${transfer.id}` && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
                          ثبت دریافت
                        </button>
                      </div>
                    </div>
                  )}
                </li>
              );
            })}
          </ul>
        )}
      </section>
    </div>
  );
}
