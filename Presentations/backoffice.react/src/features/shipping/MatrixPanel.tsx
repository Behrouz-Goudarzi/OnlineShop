import { useEffect, useRef, useState } from 'react';
import { LoaderCircle, Save } from 'lucide-react';
import { listZoneMethodIds } from '../../api/resources/shipping/actions/listZoneMethodIds';
import { setZoneMethods } from '../../api/resources/shipping/actions/setZoneMethods';
import type { ShippingMethodItem, ShippingZoneItem } from '../../api/resources/shipping/types';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import { deliveryTypeLabel } from './shippingLabels';
import styles from './ShippingPage.module.css';

interface MatrixPanelProps {
  zones: ShippingZoneItem[];
  methods: ShippingMethodItem[];
}

export function MatrixPanel({ zones, methods }: MatrixPanelProps) {
  const { notify } = useToast();
  const [zoneId, setZoneId] = useState(zones[0]?.id ?? '');
  const [selected, setSelected] = useState<string[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);
  const savingRef = useRef(false);

  useEffect(() => {
    if (!zoneId) return;
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    listZoneMethodIds(zoneId, controller.signal)
      .then((ids) => setSelected(ids))
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری ماتریس منطقه انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [zoneId, reloadKey]);

  const toggle = (methodId: string) => {
    setSelected((current) =>
      current.includes(methodId) ? current.filter((id) => id !== methodId) : [...current, methodId]
    );
  };

  const save = async () => {
    if (savingRef.current || !zoneId) return;
    setSaveError(null);
    savingRef.current = true;
    setSaving(true);
    try {
      await setZoneMethods(zoneId, selected);
      notify('ماتریس منطقه–روش ذخیره شد.', 'success');
    } catch (cause) {
      setSaveError(cause instanceof Error && cause.message ? cause.message : 'ذخیرهٔ ماتریس انجام نشد.');
    } finally {
      savingRef.current = false;
      setSaving(false);
    }
  };

  if (zones.length === 0) {
    return <EmptyState title="منطقه‌ای وجود ندارد">نخست یک منطقهٔ ارسال بسازید.</EmptyState>;
  }

  return (
    <div className={styles.stack}>
      <div className={styles.card}>
        <div className="field">
          <label htmlFor="matrix-zone">منطقه</label>
          <select id="matrix-zone" value={zoneId} onChange={(event) => setZoneId(event.target.value)} disabled={saving}>
            {zones.map((zone) => (
              <option key={zone.id} value={zone.id}>{zone.name} ({zone.code})</option>
            ))}
          </select>
        </div>
        <p className={styles.note}>
          فقط روش‌های انتخاب‌شده برای این منطقه در فروشگاه قابل انتخاب‌اند. ذخیره، کل فهرست این منطقه را جایگزین می‌کند.
        </p>
      </div>

      {loading ? (
        <PageLoading label="در حال بارگذاری ماتریس…" />
      ) : error ? (
        <PageError message={error} onRetry={() => setReloadKey((key) => key + 1)} />
      ) : methods.length === 0 ? (
        <EmptyState title="روشی وجود ندارد">نخست روش‌های ارسال را بسازید.</EmptyState>
      ) : (
        <div className={styles.card}>
          <ul className={styles.matrixList}>
            {methods.map((method) => (
              <li key={method.id}>
                <label className={styles.checkbox}>
                  <input
                    type="checkbox"
                    checked={selected.includes(method.id)}
                    onChange={() => toggle(method.id)}
                    disabled={saving}
                  />
                  <span>
                    {method.name}
                    <span className={styles.subtle}>
                      {deliveryTypeLabel(method.deliveryType)} · {method.code}
                      {method.active ? '' : ' · غیرفعال'}
                    </span>
                  </span>
                </label>
              </li>
            ))}
          </ul>
          {saveError && <p className={styles.error} role="alert">{saveError}</p>}
          <div className={styles.formActions}>
            <button type="button" className="button" onClick={() => void save()} disabled={saving}>
              {saving ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Save aria-hidden="true" />}
              ذخیرهٔ ماتریس
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
