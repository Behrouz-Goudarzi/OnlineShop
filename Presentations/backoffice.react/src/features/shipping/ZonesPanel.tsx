import { useRef, useState, type FormEvent } from 'react';
import { LoaderCircle, Pencil, Plus, Power, Trash2 } from 'lucide-react';
import { createShippingZone } from '../../api/resources/shipping/actions/createShippingZone';
import { updateShippingZone } from '../../api/resources/shipping/actions/updateShippingZone';
import { changeShippingZoneStatus } from '../../api/resources/shipping/actions/changeShippingZoneStatus';
import { deleteShippingZone } from '../../api/resources/shipping/actions/deleteShippingZone';
import type { ShippingZoneInput, ShippingZoneItem } from '../../api/resources/shipping/types';
import { EmptyState } from '../../components/ui/PageState';
import { SidePanel } from '../../components/ui/SidePanel';
import { useToast } from '../../components/ui/ToastProvider';
import styles from './ShippingPage.module.css';

interface ZoneDraft {
  name: string;
  code: string;
  province: string;
  city: string;
}

function emptyDraft(): ZoneDraft {
  return { name: '', code: '', province: '', city: '' };
}

function draftFrom(zone: ShippingZoneItem): ZoneDraft {
  return { name: zone.name, code: zone.code, province: zone.province ?? '', city: zone.city ?? '' };
}

export function ZonesPanel({ zones, onChanged }: { zones: ShippingZoneItem[]; onChanged: () => void }) {
  const { notify } = useToast();
  const [editing, setEditing] = useState<ShippingZoneItem | null>(null);
  const [creating, setCreating] = useState(false);
  const [draft, setDraft] = useState<ZoneDraft>(emptyDraft);
  const [formError, setFormError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [rowBusy, setRowBusy] = useState<string | null>(null);
  const busyRef = useRef(false);
  const rowBusyRef = useRef(false);

  const openCreate = () => { setEditing(null); setCreating(true); setDraft(emptyDraft()); setFormError(null); };
  const openEdit = (zone: ShippingZoneItem) => { setEditing(zone); setCreating(false); setDraft(draftFrom(zone)); setFormError(null); };
  const close = () => { setEditing(null); setCreating(false); setFormError(null); };
  const patch = (value: Partial<ZoneDraft>) => setDraft((current) => ({ ...current, ...value }));

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (busyRef.current) return;
    setFormError(null);
    if (!draft.name.trim()) { setFormError('نام منطقه الزامی است.'); return; }
    if (!draft.code.trim()) { setFormError('کد منطقه الزامی است.'); return; }

    const payload: ShippingZoneInput = {
      name: draft.name.trim(),
      code: draft.code.trim(),
      province: draft.province.trim() || null,
      city: draft.city.trim() || null
    };

    busyRef.current = true;
    setBusy(true);
    try {
      if (editing) {
        await updateShippingZone(editing.id, payload);
        notify(`منطقهٔ «${payload.name}» ذخیره شد.`, 'success');
      } else {
        await createShippingZone(payload);
        notify(`منطقهٔ «${payload.name}» ساخته شد.`, 'success');
      }
      close();
      onChanged();
    } catch (cause) {
      setFormError(cause instanceof Error && cause.message ? cause.message : 'ذخیرهٔ منطقه انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(false);
    }
  };

  const toggle = async (zone: ShippingZoneItem) => {
    if (rowBusyRef.current) return;
    const command = zone.active ? 'deactivate' : 'activate';
    if (!window.confirm(`${zone.active ? 'غیرفعال‌سازی' : 'فعال‌سازی'} منطقهٔ «${zone.name}» انجام شود؟`)) return;
    rowBusyRef.current = true;
    setRowBusy(zone.id);
    try {
      await changeShippingZoneStatus(zone.id, command);
      notify(`منطقهٔ «${zone.name}» ${zone.active ? 'غیرفعال' : 'فعال'} شد.`, 'success');
      onChanged();
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'تغییر وضعیت منطقه انجام نشد.', 'error');
    } finally {
      rowBusyRef.current = false;
      setRowBusy(null);
    }
  };

  const remove = async (zone: ShippingZoneItem) => {
    if (rowBusyRef.current) return;
    if (!window.confirm(`حذف منطقهٔ «${zone.name}» انجام شود؟ این عمل بازگشتی ندارد.`)) return;
    rowBusyRef.current = true;
    setRowBusy(zone.id);
    try {
      await deleteShippingZone(zone.id);
      notify(`منطقهٔ «${zone.name}» حذف شد.`, 'success');
      onChanged();
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'حذف منطقه انجام نشد.', 'error');
    } finally {
      rowBusyRef.current = false;
      setRowBusy(null);
    }
  };

  return (
    <div className={styles.stack}>
      <div className={styles.toolbar}>
        <button type="button" className="button" onClick={openCreate}>
          <Plus aria-hidden="true" />
          منطقهٔ تازه
        </button>
      </div>

      {zones.length === 0 ? (
        <EmptyState title="منطقه‌ای ثبت نشده است">برای تعریف هزینه و بازهٔ تحویل، نخست منطقه بسازید.</EmptyState>
      ) : (
        <div className={styles.tableWrap}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>نام</th>
                <th>کد</th>
                <th>استان</th>
                <th>شهر</th>
                <th>وضعیت</th>
                <th><span className="visually-hidden">عملیات</span></th>
              </tr>
            </thead>
            <tbody>
              {zones.map((zone) => (
                <tr key={zone.id}>
                  <td data-label="نام"><strong>{zone.name}</strong></td>
                  <td data-label="کد" dir="ltr">{zone.code}</td>
                  <td data-label="استان">{zone.province || '—'}</td>
                  <td data-label="شهر">{zone.city || '—'}</td>
                  <td data-label="وضعیت">
                    <span className={`${styles.badge} ${zone.active ? styles.active : styles.inactive}`}>
                      {zone.active ? 'فعال' : 'غیرفعال'}
                    </span>
                  </td>
                  <td data-label="عملیات">
                    <div className={styles.rowActions}>
                      <button type="button" className="button button-secondary button-icon" onClick={() => openEdit(zone)} aria-label={`ویرایش ${zone.name}`} title="ویرایش">
                        <Pencil aria-hidden="true" />
                      </button>
                      <button type="button" className="button button-secondary button-icon" onClick={() => void toggle(zone)} disabled={rowBusy === zone.id} aria-label={`${zone.active ? 'غیرفعال‌سازی' : 'فعال‌سازی'} ${zone.name}`} title={zone.active ? 'غیرفعال‌سازی' : 'فعال‌سازی'}>
                        {rowBusy === zone.id ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Power aria-hidden="true" />}
                      </button>
                      <button type="button" className="button button-secondary button-icon" onClick={() => void remove(zone)} disabled={rowBusy === zone.id} aria-label={`حذف ${zone.name}`} title="حذف">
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
        title={editing ? 'ویرایش منطقه' : 'منطقهٔ ارسال تازه'}
        description="منطقهٔ غیرفعال در فروشگاه دیده نمی‌شود."
        busy={busy}
        onClose={close}
      >
        <form className={styles.form} onSubmit={submit} aria-label="فرم منطقهٔ ارسال" noValidate>
          <div className={styles.formGrid}>
            <div className="field">
              <label htmlFor="zone-name">نام منطقه</label>
              <input id="zone-name" value={draft.name} onChange={(event) => patch({ name: event.target.value })} disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="zone-code">کد</label>
              <input id="zone-code" value={draft.code} onChange={(event) => patch({ code: event.target.value })} dir="ltr" disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="zone-province">استان</label>
              <input id="zone-province" value={draft.province} onChange={(event) => patch({ province: event.target.value })} disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="zone-city">شهر</label>
              <input id="zone-city" value={draft.city} onChange={(event) => patch({ city: event.target.value })} disabled={busy} />
            </div>
          </div>
          {formError && <p className={styles.error} role="alert">{formError}</p>}
          <div className={styles.formActions}>
            <button type="button" className="button button-secondary" onClick={close} disabled={busy}>انصراف</button>
            <button type="submit" className="button" disabled={busy}>
              {busy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
              ذخیرهٔ منطقه
            </button>
          </div>
        </form>
      </SidePanel>
    </div>
  );
}
