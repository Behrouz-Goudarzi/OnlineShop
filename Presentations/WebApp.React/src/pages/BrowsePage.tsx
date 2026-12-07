import { useEffect, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { listCategories } from '../api/resources/catalog/actions/listCategories';
import { listProducts } from '../api/resources/catalog/actions/listProducts';
import { Breadcrumbs } from '../components/ui/Breadcrumbs';
import { SearchSuggest } from '../components/search/SearchSuggest';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Pagination } from '../components/ui/Pagination';
import { ProductGrid } from '../components/product/ProductGrid';
import { CategoryChips } from '../components/ui/CategoryChips';
import { GlassSelect } from '../components/ui/GlassSelect';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { breadcrumbSchema, collectionPageSchema } from '../lib/schema';

const PAGE_SIZE = 12;

export function BrowsePage() {
  const [params, setParams] = useSearchParams();
  const navigate = useNavigate();
  const search = params.get('q') ?? '';
  const categoryId = params.get('category') ?? '';
  const sort = params.get('sort') ?? 'name';
  const requestedPage = Number(params.get('page') ?? '1');
  const page = Number.isSafeInteger(requestedPage) && requestedPage > 0 ? requestedPage : 1;

  const categories = useAsync((signal) => listCategories(signal), []);
  const products = useAsync(
    (signal) => listProducts({ search, categoryId, sort, page, pageSize: PAGE_SIZE }, signal),
    [search, categoryId, sort, page]
  );
  const productQueryKey = JSON.stringify([search, categoryId, sort, page]);
  const [announcedResult, setAnnouncedResult] = useState<{ queryKey: string; totalCount: number } | null>(null);

  useEffect(() => {
    if (products.data && !products.loading && !products.error) {
      setAnnouncedResult({ queryKey: productQueryKey, totalCount: products.data.totalCount });
    }
  }, [productQueryKey, products.data, products.error, products.loading]);

  const crumbs = [{ name: 'خانه', path: '/' }, { name: 'جست‌وجو', path: '/search' }];

  function update(next: Record<string, string>) {
    const merged = new URLSearchParams(params);
    for (const [key, value] of Object.entries(next)) {
      if (value) merged.set(key, value);
      else merged.delete(key);
    }
    if (!('page' in next)) merged.delete('page');
    setParams(merged, { replace: true });
  }

  return (
    <>
      <Seo
        title={search ? `جست‌وجوی «${search}»` : 'فروشگاه | همه محصولات'}
        description="جست‌وجو و خرید حبوبات، خشکبار، ادویه‌جات و خواربار؛ فیلتر بر اساس دسته و ترتیب قیمت."
        canonicalPath="/search"
        noIndex={Boolean(search)}
        jsonLd={[collectionPageSchema({ name: 'فروشگاه', description: 'همهٔ محصولات فروشگاه.', path: '/search' }), breadcrumbSchema(crumbs)]}
      />
      <Breadcrumbs items={crumbs} />
      <header className="page-heading">
        <p className="eyebrow">فروشگاه</p>
        <h1>{search ? `نتیجه جست‌وجو برای «${search}»` : 'همه محصولات'}</h1>
      </header>

      {/* skill: category-chips - the row snaps, hides its scrollbar and offers "بیشتر" on overflow. */}
      <CategoryChips
        items={(categories.data ?? []).map((category) => ({ id: category.id, label: category.name }))}
        selectedId={categoryId}
        onSelect={(id) => update({ category: id })}
        onMore={() => navigate('/categories')}
      />

      <div className="filter-bar">
        <div>
          <span className="filter-label">جست‌وجو</span>
          <SearchSuggest variant="page" initialValue={search} onSearch={(term) => update({ q: term })} />
        </div>
        {/* skill: glass-select - no native select in the visible UI; keyboard and type-ahead kept. */}
        <GlassSelect
          label="دسته"
          value={categoryId}
          onChange={(id) => update({ category: id })}
          placeholder="همه دسته‌ها"
          options={[
            { value: '', label: 'همه دسته‌ها' },
            ...(categories.data ?? []).map((category) => ({ value: category.id, label: category.name }))
          ]}
        />
        {categories.error ? (
          <div role="alert" className="text-sm text-danger">
            <p>دسته‌بندی‌ها بارگیری نشدند</p>
            <button type="button" className="button button-secondary" onClick={categories.reload}>
              تلاش دوباره برای دسته‌بندی‌ها
            </button>
          </div>
        ) : null}
        <GlassSelect
          label="ترتیب"
          value={sort}
          onChange={(next) => update({ sort: next })}
          options={[
            { value: 'name', label: 'نام' },
            { value: 'price-asc', label: 'ارزان‌ترین' },
            { value: 'price-desc', label: 'گران‌ترین' }
          ]}
        />
      </div>

      <div role="status" aria-live="polite" aria-atomic="true" className="visually-hidden">
        {announcedResult?.queryKey === productQueryKey && !products.loading && !products.error
          ? `${new Intl.NumberFormat('fa-IR').format(announcedResult.totalCount)} محصول پیدا شد`
          : ''}
      </div>

      {products.loading ? <PageSkeleton rows={3} /> : null}
      {products.error ? <ErrorState message={products.error} onRetry={products.reload} /> : null}
      {products.data && products.data.items.length === 0 ? (
        <EmptyState title="محصولی پیدا نشد." description="عبارت جست‌وجو یا فیلترها را تغییر دهید." />
      ) : null}
      {products.data && products.data.items.length > 0 ? (
        <>
          <ProductGrid products={products.data.items} />
          <Pagination
            page={page}
            pageSize={PAGE_SIZE}
            totalCount={products.data.totalCount}
            onChange={(next) => update({ page: String(next) })}
          />
        </>
      ) : null}
    </>
  );
}
