import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { ArrowRightLeft, BellRing, Boxes, ClipboardList, RefreshCw, Scale, Settings2, Warehouse } from 'lucide-react';
import { getProduct } from '../../api/resources/catalog/actions/getProduct';
import { listStockLocations } from '../../api/resources/inventory/actions/listStockLocations';
import { listStockBalances } from '../../api/resources/inventory/actions/listStockBalances';
import { listSuppliers } from '../../api/resources/inventory/actions/listSuppliers';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import { PageError, PageLoading } from '../../components/ui/PageState';
import { BalancesPanel } from './BalancesPanel';
import { LedgerPanel } from './LedgerPanel';
import { AdjustmentPanel } from './AdjustmentPanel';
import { ReceiptsPanel } from './ReceiptsPanel';
import { SettingsPanel } from './SettingsPanel';
import { TransfersPanel } from './TransfersPanel';
import { BackInStockPanel } from './BackInStockPanel';
import type { InventoryLookups } from './lookups';
import styles from './InventoryPage.module.css';

type TabId = 'balances' | 'receipts' | 'transfers' | 'waiting' | 'adjust' | 'ledger' | 'setup';

const tabs: Array<{ id: TabId; label: string; icon: typeof Boxes }> = [
  { id: 'balances', label: 'موجودی', icon: Boxes },
  { id: 'receipts', label: 'رسید خرید', icon: ClipboardList },
  { id: 'transfers', label: 'انتقال بین انبارها', icon: ArrowRightLeft },
  { id: 'waiting', label: 'در انتظار موجودی', icon: BellRing },
  { id: 'adjust', label: 'اصلاح سریع', icon: Scale },
  { id: 'ledger', label: 'دفتر انبار', icon: Warehouse },
  { id: 'setup', label: 'محل‌ها و تأمین‌کنندگان', icon: Settings2 }
];

const emptyLookups: InventoryLookups = { locations: [], suppliers: [] };

export function InventoryPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const requestedTab = searchParams.get('tab');
  const tab: TabId = tabs.some((item) => item.id === requestedTab) ? requestedTab as TabId : 'balances';
  const [lookups, setLookups] = useState<InventoryLookups>(emptyLookups);
  const [productNames, setProductNames] = useState<Record<string, string>>({});
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [supplierError, setSupplierError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const [lookupRefreshKey, setLookupRefreshKey] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    setSupplierError(null);
    Promise.all([
      listStockLocations(controller.signal),
      listSuppliers(controller.signal).catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') throw cause;
        setSupplierError(cause instanceof Error && cause.message ? cause.message : 'بارگیری فهرست تأمین‌کنندگان انجام نشد.');
        return [];
      }),
      listProducts({ pageSize: 100 }, controller.signal)
    ])
      .then(([locations, suppliers, products]) => {
        setLookups({ locations, suppliers });
        setProductNames(Object.fromEntries(products.items.map((item) => [item.id, item.name])));
        const catalogIds = new Set(products.items.map((item) => item.id));
        // BalancesPanel owns its display fetch; this companion read discovers IDs needing names.
        void listStockBalances(controller.signal)
          .then(async (balances) => {
            const missingIds = [...new Set(balances.map((balance) => balance.productId))]
              .filter((id) => !catalogIds.has(id));
            const recoveredNames = await Promise.all(missingIds.map(async (id) => {
              try {
                const product = await getProduct(id, controller.signal);
                return product.id === id ? [id, product.name] as const : null;
              } catch (cause) {
                if (cause instanceof DOMException && cause.name === 'AbortError') throw cause;
                return null;
              }
            }));
            if (controller.signal.aborted) return;
            setProductNames((current) => ({
              ...current,
              ...Object.fromEntries(recoveredNames.filter((entry): entry is readonly [string, string] => entry !== null))
            }));
          })
          .catch((cause) => {
            if (cause instanceof DOMException && cause.name === 'AbortError') return;
          });
      })
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری اطلاعات انبار انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [lookupRefreshKey]);

  const refreshPanel = useCallback(() => setRefreshKey((key) => key + 1), []);
  const refreshLookups = useCallback(() => setLookupRefreshKey((key) => key + 1), []);
  const refreshAfterReferenceChange = useCallback(() => {
    refreshPanel();
    refreshLookups();
  }, [refreshLookups, refreshPanel]);
  const selectTab = (tabId: TabId) => {
    const next = new URLSearchParams(searchParams);
    next.set('tab', tabId);
    setSearchParams(next);
  };

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>انبار</h1>
          <p>موجودی، رسید خرید و اصلاح‌های سریع برای نگه‌دارندهٔ انبار.</p>
        </div>
        <button type="button" className="button button-secondary" onClick={refreshPanel}>
          <RefreshCw aria-hidden="true" />
          به‌روزرسانی
        </button>
      </header>

      <div className={styles.tabs} role="tablist" aria-label="بخش‌های انبار">
        {tabs.map((item) => {
          const Icon = item.icon;
          const selected = tab === item.id;
          return (
            <button
              key={item.id}
              type="button"
              role="tab"
              id={`inventory-tab-${item.id}`}
              aria-selected={selected}
              aria-controls="inventory-panel"
              className={`${styles.tab} ${selected ? styles.tabActive : ''}`}
              onClick={() => selectTab(item.id)}
            >
              <Icon aria-hidden="true" />
              {item.label}
            </button>
          );
        })}
      </div>

      <div id="inventory-panel" role="tabpanel" aria-labelledby={`inventory-tab-${tab}`}>
        {!loading && supplierError && (
          <div>
            <p role="alert">{supplierError}</p>
            <button type="button" className="button button-secondary" onClick={refreshLookups}>تلاش دوباره</button>
          </div>
        )}
        {loading ? (
          <PageLoading label="در حال بارگذاری اطلاعات انبار…" />
        ) : error ? (
          <PageError message={error} onRetry={refreshLookups} />
        ) : tab === 'balances' ? (
          <BalancesPanel lookups={lookups} productNames={productNames} refreshKey={refreshKey} />
        ) : tab === 'receipts' ? (
          <ReceiptsPanel lookups={lookups} refreshKey={refreshKey} onChanged={refreshPanel} />
        ) : tab === 'transfers' ? (
          <TransfersPanel lookups={lookups} productNames={productNames} refreshKey={refreshKey} onChanged={refreshPanel} />
        ) : tab === 'waiting' ? (
          <BackInStockPanel productNames={productNames} refreshKey={refreshKey} onChanged={refreshPanel} />
        ) : tab === 'adjust' ? (
          <AdjustmentPanel lookups={lookups} productNames={productNames} refreshKey={refreshKey} onChanged={refreshPanel} />
        ) : tab === 'ledger' ? (
          <LedgerPanel lookups={lookups} productNames={productNames} refreshKey={refreshKey} />
        ) : (
          <SettingsPanel lookups={lookups} onChanged={refreshAfterReferenceChange} />
        )}
      </div>
    </div>
  );
}
