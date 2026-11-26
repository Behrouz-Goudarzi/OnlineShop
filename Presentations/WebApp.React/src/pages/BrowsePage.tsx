import { useSearchParams } from 'react-router-dom';
import { listCategories } from '../api/resources/catalog/actions/listCategories';
import { listProducts } from '../api/resources/catalog/actions/listProducts';
import { Breadcrumbs } from '../components/ui/Breadcrumbs';
import { SearchSuggest } from '../components/search/SearchSuggest';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Pagination } from '../components/ui/Pagination';
import { ProductGrid } from '../components/product/ProductGrid';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { breadcrumbSchema, collectionPageSchema } from '../lib/schema';

const PAGE_SIZE = 12;

export function BrowsePage() {
  const [params, setParams] = useSearchParams();
  const search = params.get('q') ?? '';
  const categoryId = params.get('category') ?? '';
  const sort = params.get('sort') ?? 'name';
  const page = Math.max(1, Number(params.get('page') ?? '1') || 1);

  const categories = useAsync((signal) => listCategories(signal), []);
  const products = useAsync(
    (signal) => listProducts({ search, categoryId, sort, page, pageSize: PAGE_SIZE }, signal),
    [search, categoryId, sort, page]
  );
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

      <div className="filter-bar">
        <div>
          <span className="filter-label">جست‌وجو</span>
          <SearchSuggest variant="page" initialValue={search} onSearch={(term) => update({ q: term })} />
        </div>
        <label>
          <span>دسته</span>
          <select value={categoryId} onChange={(event) => update({ category: event.target.value })}>
            <option value="">همه دسته‌ها</option>
            {(categories.data ?? []).map((category) => (
              <option key={category.id} value={category.id}>{category.name}</option>
            ))}
          </select>
        </label>
        <label>
          <span>ترتیب</span>
          <select value={sort} onChange={(event) => update({ sort: event.target.value })}>
            <option value="name">نام</option>
            <option value="price-asc">ارزان‌ترین</option>
            <option value="price-desc">گران‌ترین</option>
          </select>
        </label>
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
