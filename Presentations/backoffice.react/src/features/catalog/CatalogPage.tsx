import { useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { Archive, Edit, LoaderCircle, Plus, Search, Send } from 'lucide-react';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import { listCategories } from '../../api/resources/catalog/actions/listCategories';
import { publishProduct } from '../../api/resources/catalog/actions/publishProduct';
import { archiveProduct } from '../../api/resources/catalog/actions/archiveProduct';
import type { CatalogCategory, CatalogProductListItem } from '../../api/resources/catalog/types';
import { ApiError } from '../../api/errors';
import { PageError, PageLoading, EmptyState } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import { formatMoney, formatNumber } from '../../lib/format';
import { mediaUrl } from '../../lib/mediaUrl';
import styles from './CatalogPage.module.css';

const PAGE_SIZE = 20;
const listStateKey = 'onlineshop.backoffice.catalog.listState';

interface CatalogListState {
  page: number;
  search: string;
  status: string;
}

function readCatalogListState(): CatalogListState | null {
  try {
    const saved = sessionStorage.getItem(listStateKey);
    if (!saved) return null;
    const value = JSON.parse(saved) as Partial<CatalogListState>;
    if (!Number.isInteger(value.page) || (value.page ?? 0) < 1 || typeof value.search !== 'string' || typeof value.status !== 'string') return null;
    return { page: value.page!, search: value.search, status: value.status };
  } catch {
    return null;
  }
}

export function CatalogPage() {
  const { notify } = useToast();
  const [restoredListState] = useState(readCatalogListState);
  const [items, setItems] = useState<CatalogProductListItem[]>([]);
  const [categories, setCategories] = useState<CatalogCategory[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(restoredListState?.page ?? 1);
  const [search, setSearch] = useState(restoredListState?.search ?? '');
  const [committedSearch, setCommittedSearch] = useState(restoredListState?.search ?? '');
  const [status, setStatus] = useState(restoredListState?.status ?? '');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [busyId, setBusyId] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    sessionStorage.removeItem(listStateKey);
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    listCategories(controller.signal).then(setCategories).catch(() => undefined);
    return () => controller.abort();
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    listProducts({
      page,
      pageSize: PAGE_SIZE,
      search: committedSearch || undefined,
      status: status || undefined
    }, controller.signal)
      .then((result) => {
        setItems(result.items);
        setTotal(result.totalCount);
      })
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error ? cause.message : 'بارگذاری محصولات انجام نشد.');
      })
      .finally(() => setLoading(false));
    return () => controller.abort();
  }, [committedSearch, page, refreshKey, status]);

  const categoryName = (id: string) => categories.find((category) => category.id === id)?.name ?? 'بدون دسته';
  const pageCount = Math.max(1, Math.ceil(total / PAGE_SIZE));

  const submitSearch = (event: FormEvent) => {
    event.preventDefault();
    setPage(1);
    setCommittedSearch(search.trim());
  };

  const runStatusCommand = async (product: CatalogProductListItem, command: 'publish' | 'archive') => {
    const label = command === 'publish' ? 'انتشار' : 'آرشیو';
    if (!window.confirm(`${label} «${product.name}» انجام شود؟`)) return;
    setBusyId(product.id);
    try {
      if (command === 'publish') await publishProduct(product.id);
      else await archiveProduct(product.id);
      notify(`${product.name} ${command === 'publish' ? 'منتشر' : 'آرشیو'} شد.`, 'success');
      setRefreshKey((key) => key + 1);
    } catch (cause) {
      notify(cause instanceof ApiError ? cause.message : `عملیات ${label} انجام نشد.`, 'error');
    } finally {
      setBusyId(null);
    }
  };

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>محصولات</h1>
          <p>{formatNumber(total)} محصول ثبت شده است.</p>
        </div>
        <div className={styles.headerActions}>
          <Link className="button button-secondary" to="/catalog/categories">دسته‌بندی‌ها</Link>
          <Link className="button" to="/catalog/new"><Plus aria-hidden="true" /> محصول تازه</Link>
        </div>
      </header>

      <form className={styles.filters} onSubmit={submitSearch}>
        <label className={styles.search}>
          <Search aria-hidden="true" />
          <span className="visually-hidden">جست‌وجوی محصول</span>
          <input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="نام یا توضیح محصول" />
        </label>
        <select value={status} onChange={(event) => { setStatus(event.target.value); setPage(1); }} aria-label="وضعیت محصول">
          <option value="">همهٔ وضعیت‌ها</option>
          <option value="Draft">پیش‌نویس</option>
          <option value="Published">منتشرشده</option>
          <option value="Archived">آرشیو</option>
        </select>
        <button className="button" type="submit">جست‌وجو</button>
      </form>

      {loading ? (
        <PageLoading label="در حال بارگذاری محصولات…" />
      ) : error ? (
        <PageError message={error} onRetry={() => setRefreshKey((key) => key + 1)} />
      ) : items.length === 0 ? (
        <EmptyState title="محصولی پیدا نشد">فیلترها را تغییر دهید یا نخستین محصول را بسازید.</EmptyState>
      ) : (
        <>
          <div className={styles.tableWrap}>
            <table className={styles.table}>
              <thead>
                <tr>
                  <th>محصول</th>
                  <th>دسته</th>
                  <th>قیمت</th>
                  <th>موجودی</th>
                  <th>وضعیت</th>
                  <th><span className="visually-hidden">عملیات</span></th>
                </tr>
              </thead>
              <tbody>
                {items.map((product) => (
                  <tr key={product.id}>
                    <td data-label="محصول">
                      <div className={styles.productCell}>
                        {product.defaultImageUrl || product.imageUrl ? (
                          <img src={mediaUrl(product.defaultImageUrl || product.imageUrl)} alt="" loading="lazy" />
                        ) : (
                          <span className={styles.imageFallback} aria-hidden="true" />
                        )}
                        <div>
                          <strong>{product.name}</strong>
                          <small>{product.salesUnitTitle}</small>
                        </div>
                      </div>
                    </td>
                    <td data-label="دسته">{categoryName(product.categoryId)}</td>
                    <td data-label="قیمت">{formatMoney(product.price, product.currency)}</td>
                    <td data-label="موجودی">{formatNumber(product.stockQuantity)}</td>
                    <td data-label="وضعیت"><span className={`${styles.badge} ${styles[product.status.toLowerCase()] ?? ''}`}>{product.statusTitle}</span></td>
                    <td data-label="عملیات">
                      <div className={styles.rowActions}>
                        <Link
                          className="button button-secondary button-icon"
                          to={`/catalog/${product.id}`}
                          onClick={() => sessionStorage.setItem(listStateKey, JSON.stringify({ page, search: committedSearch, status }))}
                          aria-label={`ویرایش ${product.name}`}
                          title="ویرایش"
                        >
                          <Edit aria-hidden="true" />
                        </Link>
                        {product.status !== 'Published' && (
                          <button type="button" className={`button button-secondary button-icon`} onClick={() => runStatusCommand(product, 'publish')} disabled={busyId === product.id} aria-label={`انتشار ${product.name}`} title="انتشار">
                            {busyId === product.id ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Send aria-hidden="true" />}
                          </button>
                        )}
                        {product.status !== 'Archived' && (
                          <button type="button" className={`button button-secondary button-icon`} onClick={() => runStatusCommand(product, 'archive')} disabled={busyId === product.id} aria-label={`آرشیو ${product.name}`} title="آرشیو">
                            {busyId === product.id ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Archive aria-hidden="true" />}
                          </button>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <nav className={styles.pagination} aria-label="صفحه‌بندی محصولات">
            <button type="button" className="button button-secondary" onClick={() => setPage((current) => Math.max(1, current - 1))} disabled={page <= 1}>قبلی</button>
            <span>صفحهٔ {formatNumber(page)} از {formatNumber(pageCount)}</span>
            <button type="button" className="button button-secondary" onClick={() => setPage((current) => Math.min(pageCount, current + 1))} disabled={page >= pageCount}>بعدی</button>
          </nav>
        </>
      )}
    </div>
  );
}
