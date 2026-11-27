import { useCallback, useEffect, useState } from 'react';
import { CalendarClock, MapPin, Network, RefreshCw, Truck } from 'lucide-react';
import { listShippingMethods } from '../../api/resources/shipping/actions/listShippingMethods';
import { listShippingZones } from '../../api/resources/shipping/actions/listShippingZones';
import { listDeliverySlots } from '../../api/resources/shipping/actions/listDeliverySlots';
import type {
  DeliverySlotItem, ShippingMethodItem, ShippingZoneItem
} from '../../api/resources/shipping/types';
import { PageError, PageLoading } from '../../components/ui/PageState';
import { MethodsPanel } from './MethodsPanel';
import { ZonesPanel } from './ZonesPanel';
import { SlotsPanel } from './SlotsPanel';
import { MatrixPanel } from './MatrixPanel';
import styles from './ShippingPage.module.css';

type TabId = 'methods' | 'zones' | 'slots' | 'matrix';

const tabs: Array<{ id: TabId; label: string; icon: typeof Truck }> = [
  { id: 'methods', label: 'روش‌ها', icon: Truck },
  { id: 'zones', label: 'مناطق', icon: MapPin },
  { id: 'slots', label: 'بازه‌های تحویل', icon: CalendarClock },
  { id: 'matrix', label: 'ماتریس منطقه–روش', icon: Network }
];

export function ShippingPage() {
  const [tab, setTab] = useState<TabId>('methods');
  const [methods, setMethods] = useState<ShippingMethodItem[]>([]);
  const [zones, setZones] = useState<ShippingZoneItem[]>([]);
  const [slots, setSlots] = useState<DeliverySlotItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    Promise.all([
      listShippingMethods(controller.signal),
      listShippingZones(controller.signal),
      listDeliverySlots(controller.signal)
    ])
      .then(([methodRows, zoneRows, slotRows]) => {
        setMethods(methodRows);
        setZones(zoneRows);
        setSlots(slotRows);
      })
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری تنظیمات ارسال انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [refreshKey]);

  const refresh = useCallback(() => setRefreshKey((key) => key + 1), []);

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>ارسال و تحویل</h1>
          <p>روش‌های ارسال، مناطق، بازه‌های تحویل با ظرفیت و ارتباط منطقه با روش‌های مجاز.</p>
        </div>
        <button type="button" className="button button-secondary" onClick={refresh}>
          <RefreshCw aria-hidden="true" />
          به‌روزرسانی
        </button>
      </header>

      <div className={styles.tabs} role="tablist" aria-label="بخش‌های ارسال">
        {tabs.map((item) => {
          const Icon = item.icon;
          const selected = tab === item.id;
          return (
            <button
              key={item.id}
              type="button"
              role="tab"
              id={`shipping-tab-${item.id}`}
              aria-selected={selected}
              aria-controls="shipping-panel"
              className={`${styles.tab} ${selected ? styles.tabActive : ''}`}
              onClick={() => setTab(item.id)}
            >
              <Icon aria-hidden="true" />
              {item.label}
            </button>
          );
        })}
      </div>

      <div id="shipping-panel" role="tabpanel" aria-labelledby={`shipping-tab-${tab}`}>
        {loading ? (
          <PageLoading label="در حال بارگذاری تنظیمات ارسال…" />
        ) : error ? (
          <PageError message={error} onRetry={refresh} />
        ) : tab === 'methods' ? (
          <MethodsPanel methods={methods} onChanged={refresh} />
        ) : tab === 'zones' ? (
          <ZonesPanel zones={zones} onChanged={refresh} />
        ) : tab === 'slots' ? (
          <SlotsPanel slots={slots} zones={zones} methods={methods} onChanged={refresh} />
        ) : (
          <MatrixPanel zones={zones} methods={methods} />
        )}
      </div>
    </div>
  );
}
