import { useRef, useState, type FormEvent } from 'react';
import { LoaderCircle, Pencil, Plus, Power, Trash2 } from 'lucide-react';
import { createShippingMethod } from '../../api/resources/shipping/actions/createShippingMethod';
import { updateShippingMethod } from '../../api/resources/shipping/actions/updateShippingMethod';
import { changeShippingMethodStatus } from '../../api/resources/shipping/actions/changeShippingMethodStatus';
import { deleteShippingMethod } from '../../api/resources/shipping/actions/deleteShippingMethod';
import type { ShippingMethodInput, ShippingMethodItem } from '../../api/resources/shipping/types';
import { EmptyState } from '../../components/ui/PageState';
import { SidePanel } from '../../components/ui/SidePanel';
import { useToast } from '../../components/ui/ToastProvider';
import { formatAmount, formatNumber, parseNumericInput } from '../../lib/format';
import { deliveryTypeLabel, deliveryTypeOptions } from './shippingLabels';
import styles from './ShippingPage.module.css';

interface MethodDraft {
  name: string;
  code: string;
  description: string;
  deliveryType: number;
  baseFee: string;
  freeOverAmount: string;
  estimatedDays: string;
  sortOrder: string;
}

function emptyDraft(): MethodDraft {
  return { name: '', code: '', description: '', deliveryType: 1, baseFee: '0', freeOverAmount: '', estimatedDays: '1', sortOrder: '0' };
}

function draftFrom(method: ShippingMethodItem): MethodDraft {
  return {
    name: method.name,
    code: method.code,
    description: method.description ?? '',
    deliveryType: method.deliveryType,
    baseFee: String(method.baseFee),
    freeOverAmount: method.freeOverAmount === null || method.freeOverAmount === undefined ? '' : String(method.freeOverAmount),
    estimatedDays: String(method.estimatedDays),
    sortOrder: String(method.sortOrder)
  };
}

export function MethodsPanel({ methods, onChanged }: { methods: ShippingMethodItem[]; onChanged: () => void }) {
  const { notify } = useToast();
  const [editing, setEditing] = useState<ShippingMethodItem | null>(null);
  const [creating, setCreating] = useState(false);
  const [draft, setDraft] = useState<MethodDraft>(emptyDraft);
  const [formError, setFormError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [rowBusy, setRowBusy] = useState<string | null>(null);
  const busyRef = useRef(false);
  const rowBusyRef = useRef(false);

  const openCreate = () => { setEditing(null); setCreating(true); setDraft(emptyDraft()); setFormError(null); };
  const openEdit = (method: ShippingMethodItem) => { setEditing(method); setCreating(false); setDraft(draftFrom(method)); setFormError(null); };
  const close = () => { setEditing(null); setCreating(false); setFormError(null); };
  const patch = (value: Partial<MethodDraft>) => setDraft((current) => ({ ...current, ...value }));

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (busyRef.current) return;
    setFormError(null);
    if (!draft.name.trim()) { setFormError('نام روش ارسال الزامی است.'); return; }
    if (!draft.code.trim()) { setFormError('کد روش ارسال الزامی است.'); return; }
    const baseFee = parseNumericInput(draft.baseFee);
    if (baseFee === null || baseFee < 0) { setFormError('هزینهٔ پایه باید عددی نامنفی باشد.'); return; }
    const freeOver = draft.freeOverAmount.trim() ? parseNumericInput(draft.freeOverAmount) : null;
    if (freeOver !== null && freeOver < 0) { setFormError('سقف ارسال رایگان باید نامنفی باشد.'); return; }

    const payload: ShippingMethodInput = {
      name: draft.name.trim(),
      code: draft.code.trim(),
      description: draft.description.trim() || null,
      deliveryType: draft.deliveryType,
      baseFee,
      freeOverAmount: freeOver,
      estimatedDays: parseNumericInput(draft.estimatedDays) ?? 0,
      sortOrder: parseNumericInput(draft.sortOrder) ?? 0
    };

    busyRef.current = true;
    setBusy(true);
    try {
      if (editing) {
        await updateShippingMethod(editing.id, payload);
        notify(`روش «${payload.name}» ذخیره شد.`, 'success');
      } else {
        await createShippingMethod(payload);
        notify(`روش «${payload.name}» ساخته شد.`, 'success');
      }
      close();
      onChanged();
    } catch (cause) {
      setFormError(cause instanceof Error && cause.message ? cause.message : 'ذخیرهٔ روش ارسال انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(false);
    }
  };

  const toggle = async (method: ShippingMethodItem) => {
    if (rowBusyRef.current) return;
    const command = method.active ? 'deactivate' : 'activate';
    if (!window.confirm(`${method.active ? 'غیرفعال‌سازی' : 'فعال‌سازی'} روش «${method.name}» انجام شود؟`)) return;
    rowBusyRef.current = true;
    setRowBusy(method.id);
    try {
      await changeShippingMethodStatus(method.id, command);
      notify(`روش «${method.name}» ${method.active ? 'غیرفعال' : 'فعال'} شد.`, 'success');
      onChanged();
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'تغییر وضعیت روش انجام نشد.', 'error');
    } finally {
      rowBusyRef.current = false;
      setRowBusy(null);
    }
  };

  const remove = async (method: ShippingMethodItem) => {
    if (rowBusyRef.current) return;
    if (!window.confirm(`حذف روش «${method.name}» انجام شود؟ این عمل بازگشتی ندارد.`)) return;
    rowBusyRef.current = true;
    setRowBusy(method.id);
    try {
      await deleteShippingMethod(method.id);
      notify(`روش «${method.name}» حذف شد.`, 'success');
      onChanged();
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'حذف روش ارسال انجام نشد.', 'error');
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
          روش تازه
        </button>
      </div>

      {methods.length === 0 ? (
        <EmptyState title="روشی ثبت نشده است">نخستین روش ارسال را بسازید.</EmptyState>
      ) : (
        <div className={styles.tableWrap}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>نام</th>
                <th>کد</th>
                <th>نوع</th>
                <th>هزینه</th>
                <th>رایگان از</th>
                <th>روز</th>
                <th>وضعیت</th>
                <th><span className="visually-hidden">عملیات</span></th>
              </tr>
            </thead>
            <tbody>
              {methods.map((method) => (
                <tr key={method.id}>
                  <td data-label="نام"><strong>{method.name}</strong></td>
                  <td data-label="کد" dir="ltr">{method.code}</td>
                  <td data-label="نوع">{deliveryTypeLabel(method.deliveryType)}</td>
                  <td data-label="هزینه">{formatAmount(method.baseFee, 'TOM')}</td>
                  <td data-label="رایگان از">{method.freeOverAmount ? formatAmount(method.freeOverAmount, 'TOM') : '—'}</td>
                  <td data-label="روز">{formatNumber(method.estimatedDays)}</td>
                  <td data-label="وضعیت">
                    <span className={`${styles.badge} ${method.active ? styles.active : styles.inactive}`}>
                      {method.active ? 'فعال' : 'غیرفعال'}
                    </span>
                  </td>
                  <td data-label="عملیات">
                    <div className={styles.rowActions}>
                      <button type="button" className="button button-secondary button-icon" onClick={() => openEdit(method)} aria-label={`ویرایش ${method.name}`} title="ویرایش">
                        <Pencil aria-hidden="true" />
                      </button>
                      <button type="button" className="button button-secondary button-icon" onClick={() => void toggle(method)} disabled={rowBusy === method.id} aria-label={`${method.active ? 'غیرفعال‌سازی' : 'فعال‌سازی'} ${method.name}`} title={method.active ? 'غیرفعال‌سازی' : 'فعال‌سازی'}>
                        {rowBusy === method.id ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Power aria-hidden="true" />}
                      </button>
                      <button type="button" className="button button-secondary button-icon" onClick={() => void remove(method)} disabled={rowBusy === method.id} aria-label={`حذف ${method.name}`} title="حذف">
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
        title={editing ? 'ویرایش روش ارسال' : 'روش ارسال تازه'}
        description="روش غیرفعال در فروشگاه دیده نمی‌شود و در سفارش قابل انتخاب نیست."
        busy={busy}
        onClose={close}
      >
        <form className={styles.form} onSubmit={submit} aria-label="فرم روش ارسال" noValidate>
          <div className={styles.formGrid}>
            <div className="field">
              <label htmlFor="method-name">نام</label>
              <input id="method-name" value={draft.name} onChange={(event) => patch({ name: event.target.value })} disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="method-code">کد</label>
              <input id="method-code" value={draft.code} onChange={(event) => patch({ code: event.target.value })} dir="ltr" disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="method-type">نوع تحویل</label>
              <select id="method-type" value={draft.deliveryType} onChange={(event) => patch({ deliveryType: Number(event.target.value) })} disabled={busy}>
                {deliveryTypeOptions.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
              </select>
            </div>
            <div className="field">
              <label htmlFor="method-base">هزینهٔ پایه (تومان)</label>
              <input id="method-base" inputMode="numeric" value={draft.baseFee} onChange={(event) => patch({ baseFee: event.target.value })} disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="method-free">رایگان از (تومان)</label>
              <input id="method-free" inputMode="numeric" value={draft.freeOverAmount} onChange={(event) => patch({ freeOverAmount: event.target.value })} disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="method-days">مدت تقریبی (روز)</label>
              <input id="method-days" inputMode="numeric" value={draft.estimatedDays} onChange={(event) => patch({ estimatedDays: event.target.value })} disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="method-sort">ترتیب نمایش</label>
              <input id="method-sort" inputMode="numeric" value={draft.sortOrder} onChange={(event) => patch({ sortOrder: event.target.value })} disabled={busy} />
            </div>
          </div>
          <div className="field">
            <label htmlFor="method-description">توضیح</label>
            <textarea id="method-description" rows={2} value={draft.description} onChange={(event) => patch({ description: event.target.value })} disabled={busy} />
          </div>
          {formError && <p className={styles.error} role="alert">{formError}</p>}
          <div className={styles.formActions}>
            <button type="button" className="button button-secondary" onClick={close} disabled={busy}>انصراف</button>
            <button type="submit" className="button" disabled={busy}>
              {busy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
              ذخیرهٔ روش
            </button>
          </div>
        </form>
      </SidePanel>
    </div>
  );
}
