import { useRef, useState, type FormEvent } from 'react';
import { LoaderCircle } from 'lucide-react';
import { createStockLocation } from '../../api/resources/inventory/actions/createStockLocation';
import { createSupplier } from '../../api/resources/inventory/actions/createSupplier';
import { useToast } from '../../components/ui/ToastProvider';
import { locationKindOptions, supplierKindOptions, type InventoryLookups } from './lookups';
import styles from './InventoryPage.module.css';

interface SettingsPanelProps {
  lookups: InventoryLookups;
  onChanged: () => void;
}

export function SettingsPanel({ lookups, onChanged }: SettingsPanelProps) {
  const { notify } = useToast();

  const [locationName, setLocationName] = useState('');
  const [locationKind, setLocationKind] = useState<string>(locationKindOptions[0].value);
  const [locationAddress, setLocationAddress] = useState('');
  const [locationBusy, setLocationBusy] = useState(false);
  const [locationError, setLocationError] = useState<string | null>(null);
  const locationBusyRef = useRef(false);

  const [supplierName, setSupplierName] = useState('');
  const [supplierKind, setSupplierKind] = useState<string>(supplierKindOptions[0].value);
  const [supplierPhone, setSupplierPhone] = useState('');
  const [supplierNotes, setSupplierNotes] = useState('');
  const [supplierBusy, setSupplierBusy] = useState(false);
  const [supplierError, setSupplierError] = useState<string | null>(null);
  const supplierBusyRef = useRef(false);

  const submitLocation = async (event: FormEvent) => {
    event.preventDefault();
    if (locationBusyRef.current) return;
    setLocationError(null);
    if (!locationName.trim()) { setLocationError('نام محل الزامی است.'); return; }
    locationBusyRef.current = true;
    setLocationBusy(true);
    try {
      await createStockLocation({ name: locationName.trim(), kind: locationKind, address: locationAddress.trim() || null });
      notify('محل نگهداری ساخته شد.', 'success');
      setLocationName('');
      setLocationAddress('');
      onChanged();
    } catch (cause) {
      setLocationError(cause instanceof Error && cause.message ? cause.message : 'ساخت محل انجام نشد.');
    } finally {
      locationBusyRef.current = false;
      setLocationBusy(false);
    }
  };

  const submitSupplier = async (event: FormEvent) => {
    event.preventDefault();
    if (supplierBusyRef.current) return;
    setSupplierError(null);
    if (!supplierName.trim()) { setSupplierError('نام تأمین‌کننده الزامی است.'); return; }
    supplierBusyRef.current = true;
    setSupplierBusy(true);
    try {
      await createSupplier({
        name: supplierName.trim(),
        kind: supplierKind,
        phone: supplierPhone.trim() || null,
        notes: supplierNotes.trim() || null
      });
      notify('تأمین‌کننده ساخته شد.', 'success');
      setSupplierName('');
      setSupplierPhone('');
      setSupplierNotes('');
      onChanged();
    } catch (cause) {
      setSupplierError(cause instanceof Error && cause.message ? cause.message : 'ساخت تأمین‌کننده انجام نشد.');
    } finally {
      supplierBusyRef.current = false;
      setSupplierBusy(false);
    }
  };

  return (
    <div className={styles.twoColumns}>
      <section className={styles.card} aria-labelledby="locations-title">
        <h2 id="locations-title" className={styles.cardTitle}>محل‌های نگهداری</h2>
        <form className={styles.stack} onSubmit={submitLocation} aria-label="ساخت محل نگهداری" noValidate>
          <div className="field">
            <label htmlFor="location-name">نام محل</label>
            <input id="location-name" value={locationName} onChange={(event) => setLocationName(event.target.value)} disabled={locationBusy} />
          </div>
          <div className="field">
            <label htmlFor="location-kind">نوع</label>
            <select id="location-kind" value={locationKind} onChange={(event) => setLocationKind(event.target.value)} disabled={locationBusy}>
              {locationKindOptions.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
            </select>
          </div>
          <div className="field">
            <label htmlFor="location-address">نشانی (اختیاری)</label>
            <input id="location-address" value={locationAddress} onChange={(event) => setLocationAddress(event.target.value)} disabled={locationBusy} />
          </div>
          {locationError && <p className={styles.error} role="alert">{locationError}</p>}
          <div className={styles.formActions}>
            <button type="submit" className="button" disabled={locationBusy}>
              {locationBusy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
              ساخت محل
            </button>
          </div>
        </form>
        <ul className={styles.list}>
          {lookups.locations.length === 0 && <li><span>هنوز محلی ثبت نشده است.</span></li>}
          {lookups.locations.map((location) => (
            <li key={location.id}>
              <span>{location.name}</span>
              <small>{location.kindTitle}</small>
              <small>{location.isActive ? 'فعال' : 'غیرفعال'}</small>
            </li>
          ))}
        </ul>
      </section>

      <section className={styles.card} aria-labelledby="suppliers-title">
        <h2 id="suppliers-title" className={styles.cardTitle}>تأمین‌کنندگان</h2>
        <form className={styles.stack} onSubmit={submitSupplier} aria-label="ساخت تأمین‌کننده" noValidate>
          <div className="field">
            <label htmlFor="supplier-name">نام</label>
            <input id="supplier-name" value={supplierName} onChange={(event) => setSupplierName(event.target.value)} disabled={supplierBusy} />
          </div>
          <div className="field">
            <label htmlFor="supplier-kind">نوع</label>
            <select id="supplier-kind" value={supplierKind} onChange={(event) => setSupplierKind(event.target.value)} disabled={supplierBusy}>
              {supplierKindOptions.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
            </select>
          </div>
          <div className="field">
            <label htmlFor="supplier-phone">تلفن (اختیاری)</label>
            <input id="supplier-phone" value={supplierPhone} onChange={(event) => setSupplierPhone(event.target.value)} disabled={supplierBusy} dir="ltr" />
          </div>
          <div className="field">
            <label htmlFor="supplier-notes">یادداشت (اختیاری)</label>
            <input id="supplier-notes" value={supplierNotes} onChange={(event) => setSupplierNotes(event.target.value)} disabled={supplierBusy} />
          </div>
          {supplierError && <p className={styles.error} role="alert">{supplierError}</p>}
          <div className={styles.formActions}>
            <button type="submit" className="button" disabled={supplierBusy}>
              {supplierBusy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
              ساخت تأمین‌کننده
            </button>
          </div>
        </form>
        <ul className={styles.list}>
          {lookups.suppliers.length === 0 && <li><span>هنوز تأمین‌کننده‌ای ثبت نشده است.</span></li>}
          {lookups.suppliers.map((supplier) => (
            <li key={supplier.id}>
              <span>{supplier.name}</span>
              <small>{supplier.kindTitle}</small>
              <small dir="ltr">{supplier.phone || '—'}</small>
            </li>
          ))}
        </ul>
      </section>
    </div>
  );
}
