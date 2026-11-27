import { useRef, useState, type FormEvent } from 'react';
import { LoaderCircle, Pencil, Plus, Power, Trash2 } from 'lucide-react';
import { createDeliverySlot } from '../../api/resources/shipping/actions/createDeliverySlot';
import { updateDeliverySlot } from '../../api/resources/shipping/actions/updateDeliverySlot';
import { changeDeliverySlotStatus } from '../../api/resources/shipping/actions/changeDeliverySlotStatus';
import { deleteDeliverySlot } from '../../api/resources/shipping/actions/deleteDeliverySlot';
import type {
  DeliverySlotInput, DeliverySlotItem, ShippingMethodItem, ShippingZoneItem
} from '../../api/resources/shipping/types';
import { EmptyState } from '../../components/ui/PageState';
import { SidePanel } from '../../components/ui/SidePanel';
import { useToast } from '../../components/ui/ToastProvider';
import { formatNumber, parseNumericInput } from '../../lib/format';
import { dayOfWeekLabel, dayOfWeekOptions, formatTimeRange, fromTimeInput, toTimeInput } from './shippingLabels';
import styles from './ShippingPage.module.css';

interface SlotDraft {
  name: string;
  dayOfWeek: string;
  startTime: string;
  endTime: string;
  capacity: string;
  zoneId: string;
  methodId: string;
}

function emptyDraft(): SlotDraft {
  return { name: '', dayOfWeek: '', startTime: '09:00', endTime: '12:00', capacity: '20', zoneId: '', methodId: '' };
}

function draftFrom(slot: DeliverySlotItem): SlotDraft {
  return {
    name: slot.name,
    dayOfWeek: slot.dayOfWeek === null || slot.dayOfWeek === undefined ? '' : String(slot.dayOfWeek),
    startTime: toTimeInput(slot.startTime),
    endTime: toTimeInput(slot.endTime),
    capacity: String(slot.capacity),
    zoneId: slot.zoneId ?? '',
    methodId: slot.methodId ?? ''
  };
}

interface SlotsPanelProps {
  slots: DeliverySlotItem[];
  zones: ShippingZoneItem[];
  methods: ShippingMethodItem[];
  onChanged: () => void;
}

export function SlotsPanel({ slots, zones, methods, onChanged }: SlotsPanelProps) {
  const { notify } = useToast();
  const [editing, setEditing] = useState<DeliverySlotItem | null>(null);
  const [creating, setCreating] = useState(false);
  const [draft, setDraft] = useState<SlotDraft>(emptyDraft);
  const [formError, setFormError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [rowBusy, setRowBusy] = useState<string | null>(null);
  const busyRef = useRef(false);
  const rowBusyRef = useRef(false);

  const openCreate = () => { setEditing(null); setCreating(true); setDraft(emptyDraft()); setFormError(null); };
  const openEdit = (slot: DeliverySlotItem) => { setEditing(slot); setCreating(false); setDraft(draftFrom(slot)); setFormError(null); };
  const close = () => { setEditing(null); setCreating(false); setFormError(null); };
  const patch = (value: Partial<SlotDraft>) => setDraft((current) => ({ ...current, ...value }));

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (busyRef.current) return;
    setFormError(null);
    if (!draft.name.trim()) { setFormError('نام بازهٔ تحویل الزامی است.'); return; }
    const startTime = fromTimeInput(draft.startTime);
    const endTime = fromTimeInput(draft.endTime);
    if (!startTime || !endTime) { setFormError('ساعت شروع و پایان را کامل کنید.'); return; }
    if (endTime <= startTime) { setFormError('ساعت پایان باید بعد از ساعت شروع باشد.'); return; }
    const capacity = parseNumericInput(draft.capacity);
    if (capacity === null || capacity <= 0) { setFormError('ظرفیت باید عددی بزرگ‌تر از صفر باشد.'); return; }

    const payload: DeliverySlotInput = {
      name: draft.name.trim(),
      dayOfWeek: draft.dayOfWeek === '' ? null : Number(draft.dayOfWeek),
      startTime,
      endTime,
      capacity,
      zoneId: draft.zoneId || null,
      methodId: draft.methodId || null
    };

    busyRef.current = true;
    setBusy(true);
    try {
      if (editing) {
        await updateDeliverySlot(editing.id, payload);
        notify(`بازهٔ «${payload.name}» ذخیره شد.`, 'success');
      } else {
        await createDeliverySlot(payload);
        notify(`بازهٔ «${payload.name}» ساخته شد.`, 'success');
      }
      close();
      onChanged();
    } catch (cause) {
      setFormError(cause instanceof Error && cause.message ? cause.message : 'ذخیرهٔ بازهٔ تحویل انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(false);
    }
  };

  const toggle = async (slot: DeliverySlotItem) => {
    if (rowBusyRef.current) return;
    const command = slot.active ? 'deactivate' : 'activate';
    if (!window.confirm(`${slot.active ? 'غیرفعال‌سازی' : 'فعال‌سازی'} بازهٔ «${slot.name}» انجام شود؟`)) return;
    rowBusyRef.current = true;
    setRowBusy(slot.id);
    try {
      await changeDeliverySlotStatus(slot.id, command);
      notify(`بازهٔ «${slot.name}» ${slot.active ? 'غیرفعال' : 'فعال'} شد.`, 'success');
      onChanged();
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'تغییر وضعیت بازه انجام نشد.', 'error');
    } finally {
      rowBusyRef.current = false;
      setRowBusy(null);
    }
  };

  const remove = async (slot: DeliverySlotItem) => {
    if (rowBusyRef.current) return;
    if (!window.confirm(`حذف بازهٔ «${slot.name}» انجام شود؟ این عمل بازگشتی ندارد.`)) return;
    rowBusyRef.current = true;
    setRowBusy(slot.id);
    try {
      await deleteDeliverySlot(slot.id);
      notify(`بازهٔ «${slot.name}» حذف شد.`, 'success');
      onChanged();
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'حذف بازه انجام نشد.', 'error');
    } finally {
      rowBusyRef.current = false;
      setRowBusy(null);
    }
  };

  const zoneName = (id?: string | null) => zones.find((zone) => zone.id === id)?.name ?? 'همهٔ مناطق';
  const methodName = (id?: string | null) => methods.find((method) => method.id === id)?.name ?? 'همهٔ روش‌ها';

  return (
    <div className={styles.stack}>
      <div className={styles.toolbar}>
        <button type="button" className="button" onClick={openCreate}>
          <Plus aria-hidden="true" />
          بازهٔ تازه
        </button>
      </div>

      {slots.length === 0 ? (
        <EmptyState title="بازه‌ای ثبت نشده است">بازه‌های تحویل ظرفیت سفارش را کنترل می‌کنند.</EmptyState>
      ) : (
        <div className={styles.tableWrap}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>نام</th>
                <th>روز</th>
                <th>ساعت</th>
                <th>ظرفیت</th>
                <th>منطقه</th>
                <th>روش</th>
                <th>وضعیت</th>
                <th><span className="visually-hidden">عملیات</span></th>
              </tr>
            </thead>
            <tbody>
              {slots.map((slot) => (
                <tr key={slot.id}>
                  <td data-label="نام"><strong>{slot.name}</strong></td>
                  <td data-label="روز">{dayOfWeekLabel(slot.dayOfWeek)}</td>
                  <td data-label="ساعت">{formatTimeRange(slot.startTime, slot.endTime)}</td>
                  <td data-label="ظرفیت">{formatNumber(slot.capacity)}</td>
                  <td data-label="منطقه">{zoneName(slot.zoneId)}</td>
                  <td data-label="روش">{methodName(slot.methodId)}</td>
                  <td data-label="وضعیت">
                    <span className={`${styles.badge} ${slot.active ? styles.active : styles.inactive}`}>
                      {slot.active ? 'فعال' : 'غیرفعال'}
                    </span>
                  </td>
                  <td data-label="عملیات">
                    <div className={styles.rowActions}>
                      <button type="button" className="button button-secondary button-icon" onClick={() => openEdit(slot)} aria-label={`ویرایش ${slot.name}`} title="ویرایش">
                        <Pencil aria-hidden="true" />
                      </button>
                      <button type="button" className="button button-secondary button-icon" onClick={() => void toggle(slot)} disabled={rowBusy === slot.id} aria-label={`${slot.active ? 'غیرفعال‌سازی' : 'فعال‌سازی'} ${slot.name}`} title={slot.active ? 'غیرفعال‌سازی' : 'فعال‌سازی'}>
                        {rowBusy === slot.id ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Power aria-hidden="true" />}
                      </button>
                      <button type="button" className="button button-secondary button-icon" onClick={() => void remove(slot)} disabled={rowBusy === slot.id} aria-label={`حذف ${slot.name}`} title="حذف">
                        <Trash2 aria-hidden="true" />
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <SidePanel
        open={creating || editing !== null}
        title={editing ? 'ویرایش بازهٔ تحویل' : 'بازهٔ تحویل تازه'}
        description="ظرفیت، سقف سفارش‌های قابل رزرو در این بازه است."
        busy={busy}
        onClose={close}
      >
        <form className={styles.form} onSubmit={submit} aria-label="فرم بازهٔ تحویل" noValidate>
          <div className="field">
            <label htmlFor="slot-name">نام بازه</label>
            <input id="slot-name" value={draft.name} onChange={(event) => patch({ name: event.target.value })} disabled={busy} />
          </div>
          <div className={styles.formGrid}>
            <div className="field">
              <label htmlFor="slot-day">روز هفته</label>
              <select id="slot-day" value={draft.dayOfWeek} onChange={(event) => patch({ dayOfWeek: event.target.value })} disabled={busy}>
                <option value="">همهٔ روزها</option>
                {dayOfWeekOptions.map((option) => (
                  <option key={option.value} value={option.value}>{option.label}</option>
                ))}
              </select>
            </div>
            <div className="field">
              <label htmlFor="slot-start">ساعت شروع</label>
              <input id="slot-start" type="time" value={draft.startTime} onChange={(event) => patch({ startTime: event.target.value })} disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="slot-end">ساعت پایان</label>
              <input id="slot-end" type="time" value={draft.endTime} onChange={(event) => patch({ endTime: event.target.value })} disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="slot-capacity">ظرفیت</label>
              <input id="slot-capacity" inputMode="numeric" value={draft.capacity} onChange={(event) => patch({ capacity: event.target.value })} disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="slot-zone">منطقه</label>
              <select id="slot-zone" value={draft.zoneId} onChange={(event) => patch({ zoneId: event.target.value })} disabled={busy}>
                <option value="">همهٔ مناطق</option>
                {zones.map((zone) => <option key={zone.id} value={zone.id}>{zone.name}</option>)}
              </select>
            </div>
            <div className="field">
              <label htmlFor="slot-method">روش ارسال</label>
              <select id="slot-method" value={draft.methodId} onChange={(event) => patch({ methodId: event.target.value })} disabled={busy}>
                <option value="">همهٔ روش‌ها</option>
                {methods.map((method) => <option key={method.id} value={method.id}>{method.name}</option>)}
              </select>
            </div>
          </div>
          {formError && <p className={styles.error} role="alert">{formError}</p>}
          <div className={styles.formActions}>
            <button type="button" className="button button-secondary" onClick={close} disabled={busy}>انصراف</button>
            <button type="submit" className="button" disabled={busy}>
              {busy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
              ذخیرهٔ بازه
            </button>
          </div>
        </form>
      </SidePanel>
    </div>
  );
}
