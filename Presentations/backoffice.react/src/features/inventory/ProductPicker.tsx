import { useCallback, useEffect, useState } from 'react';
import { LoaderCircle, Search } from 'lucide-react';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import type { CatalogProductListItem } from '../../api/resources/catalog/types';
import styles from './InventoryPage.module.css';

interface ProductPickerProps {
  id: string;
  value: string;
  onChange: (productId: string) => void;
  disabled?: boolean;
}

/** Loads real products from the admin catalog list (the API allows the Warehouse policy there). */
export function ProductPicker({ id, value, onChange, disabled = false }: ProductPickerProps) {
  const [term, setTerm] = useState('');
  const [items, setItems] = useState<CatalogProductListItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async (search: string) => {
    setLoading(true);
    setError(null);
    try {
      const result = await listProducts({ pageSize: 50, search: search || undefined });
      setItems(result.items);
      if (!result.items.some((item) => item.id === value)) {
        onChange(result.items[0]?.id ?? '');
      }
    } catch (cause) {
      setError(cause instanceof Error && cause.message ? cause.message : 'دریافت کالاها انجام نشد.');
    } finally {
      setLoading(false);
    }
  }, [onChange, value]);

  useEffect(() => {
    void load('');
    // The first load is enough; later searches are explicit.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  return (
    <div className={styles.picker}>
      <div className={styles.pickerSearch}>
        <input
          value={term}
          onChange={(event) => setTerm(event.target.value)}
          onKeyDown={(event) => {
            if (event.key !== 'Enter') return;
            event.preventDefault();
            void load(term.trim());
          }}
          placeholder="جست‌وجوی کالا"
          aria-label="جست‌وجوی کالا"
          disabled={disabled}
        />
        <button type="button" className="button button-secondary" onClick={() => void load(term.trim())} disabled={disabled || loading}>
          {loading ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Search aria-hidden="true" />}
          جست‌وجو
        </button>
      </div>
      <label className="visually-hidden" htmlFor={id}>کالا</label>
      <select id={id} value={value} onChange={(event) => onChange(event.target.value)} disabled={disabled || loading}>
        {items.length === 0 && <option value="">کالایی پیدا نشد</option>}
        {items.map((item) => (
          <option key={item.id} value={item.id}>{item.name} — {item.salesUnitTitle}</option>
        ))}
      </select>
      {error && <span className="error">{error}</span>}
    </div>
  );
}
