import { Link, useParams, useSearchParams } from 'react-router-dom';
import { listCategories } from '../api/resources/catalog/actions/listCategories';
import { listProducts } from '../api/resources/catalog/actions/listProducts';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Pagination } from '../components/ui/Pagination';
import { ProductGrid } from '../components/product/ProductGrid';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';

const PAGE_SIZE = 12;

export function CategoryProductsPage() {
  const { categoryId = '' } = useParams();
  const [params, setParams] = useSearchParams();
  const page = Math.max(1, Number(params.get('page') ?? '1') || 1);
  const sort = params.get('sort') ?? 'name';

  const categories = useAsync((signal) => listCategories(signal), []);
  const products = useAsync(
    (signal) => listProducts({ categoryId, sort, page, pageSize: PAGE_SIZE }, signal),
    [categoryId, sort, page]
  );

  const category = categories.data?.find((item) => item.id === categoryId);

  return (
    <>
      <Seo
        title={`${category?.name ?? 'دسته‌بندی'} | فروشگاه`}
        description={category ? `خرید ${category.name} تازه از فروشگاه.` : 'محصولات دسته‌بندی.'}
      />
      <nav className="breadcrumbs" aria-label="مسیر">
        <Link to="/categories">دسته‌بندی‌ها</Link>
        <span aria-hidden="true">/</span>
        <span>{category?.name ?? 'محصولات'}</span>
      </nav>
      <header className="page-heading">
        <h1>{category?.name ?? 'محصولات دسته'}</h1>
      </header>

      <div className="filter-bar">
        <label>
          <span>ترتیب</span>
          <select
            value={sort}
            onChange={(event) => {
              const next = new URLSearchParams(params);
              next.set('sort', event.target.value);
              next.delete('page');
              setParams(next, { replace: true });
            }}
          >
            <option value="name">نام</option>
            <option value="price-asc">ارزان‌ترین</option>
            <option value="price-desc">گران‌ترین</option>
          </select>
        </label>
      </div>

      {products.loading ? <PageSkeleton rows={3} /> : null}
      {products.error ? <ErrorState message={products.error} onRetry={products.reload} /> : null}
      {products.data && products.data.items.length === 0 ? <EmptyState title="در این دسته محصولی موجود نیست." /> : null}
      {products.data && products.data.items.length > 0 ? (
        <>
          <ProductGrid products={products.data.items} />
          <Pagination
            page={page}
            pageSize={PAGE_SIZE}
            totalCount={products.data.totalCount}
            onChange={(next) => {
              const updated = new URLSearchParams(params);
              updated.set('page', String(next));
              setParams(updated, { replace: true });
            }}
          />
        </>
      ) : null}
    </>
  );
}
