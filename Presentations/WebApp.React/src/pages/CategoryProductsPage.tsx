import { Link, Navigate, useLocation, useParams, useSearchParams } from 'react-router-dom';
import { listCategories } from '../api/resources/catalog/actions/listCategories';
import { listProducts } from '../api/resources/catalog/actions/listProducts';
import { Breadcrumbs } from '../components/ui/Breadcrumbs';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { GlassSelect } from '../components/ui/GlassSelect';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Pagination } from '../components/ui/Pagination';
import { ProductGrid } from '../components/product/ProductGrid';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { breadcrumbSchema, collectionPageSchema, itemListSchema } from '../lib/schema';
import { categoryPath as categoryUrl } from '../lib/publicPaths';

const PAGE_SIZE = 12;

export function CategoryProductsPage() {
  const { categorySlug = '' } = useParams();
  const location = useLocation();
  const [params, setParams] = useSearchParams();
  const page = Math.max(1, Number(params.get('page') ?? '1') || 1);
  const sort = params.get('sort') ?? 'name';

  const categories = useAsync((signal) => listCategories(signal), []);
  const category = categories.data?.find((item) => item.slug === categorySlug)
    ?? categories.data?.find((item) => item.id === categorySlug);
  const legacyCategoryUrl = Boolean(category && category.id === categorySlug && category.slug !== categorySlug);
  const products = useAsync(
    (signal) => category
      ? listProducts({ categoryId: category.id, sort, page, pageSize: PAGE_SIZE }, signal)
      : Promise.resolve({ items: [], totalCount: 0 }),
    [category?.id, sort, page]
  );

  const categoryUnavailable = categories.data !== null && !categories.error && !category;
  const activeCategoryLoaded = categories.data !== null && !categories.error && Boolean(category);
  const categoryPath = category ? categoryUrl(category) : `/categories/${encodeURIComponent(categorySlug)}`;
  const crumbs = [
    { name: 'خانه', path: '/' },
    { name: 'دسته‌بندی‌ها', path: '/categories' },
    { name: category?.name ?? 'محصولات', path: categoryPath }
  ];
  const jsonLd = [
    collectionPageSchema({
      name: category?.name ?? 'محصولات دسته',
      description: category ? `خرید ${category.name} تازه از فروشگاه.` : 'محصولات دسته‌بندی.',
      path: categoryPath
    }),
    breadcrumbSchema(crumbs),
    ...(products.data && products.data.items.length > 0
      ? [itemListSchema(products.data.items, { name: category?.name ?? 'محصولات', path: categoryPath })]
      : [])
  ];

  if (legacyCategoryUrl && category) {
    return <Navigate replace to={`${categoryPath}${location.search}`} />;
  }

  return (
    <>
      <Seo
        title={`خرید ${category?.name ?? 'محصولات دسته'} | قیمت و موجودی`}
        description={category ? `خرید ${category.name} تازه از فروشگاه؛ قیمت هر کیلوگرم، موجودی و امکان سفارش گرمی.` : 'محصولات دسته‌بندی.'}
        canonicalPath={page > 1 ? `${categoryPath}?page=${page}` : categoryPath}
        jsonLd={jsonLd}
        keywords={category ? [category.name, 'خرید آنلاین', 'خواربار'] : undefined}
      />
      <Breadcrumbs items={crumbs} />
      <header className="page-heading">
        <h1>{category?.name ?? 'محصولات دسته'}</h1>
      </header>

      {categories.error ? <ErrorState message="بارگیری فهرست دسته‌بندی‌ها ناموفق بود." onRetry={categories.reload} /> : null}

      {categoryUnavailable ? (
        <div className="state-panel state-panel-empty">
          <h2>این دسته‌بندی در دسترس نیست</h2>
          <Link to="/categories">رفتن به دسته‌بندی‌ها</Link>
        </div>
      ) : null}

      <div className="filter-bar">
        {/* skill: glass-select - no native select in the visible UI. */}
        <GlassSelect
          label="ترتیب"
          value={sort}
          onChange={(next) => {
            const merged = new URLSearchParams(params);
            merged.set('sort', next);
            merged.delete('page');
            setParams(merged, { replace: true });
          }}
          options={[
            { value: 'name', label: 'نام' },
            { value: 'price-asc', label: 'ارزان‌ترین' },
            { value: 'price-desc', label: 'گران‌ترین' }
          ]}
        />
      </div>

      {products.loading ? <PageSkeleton rows={3} /> : null}
      {products.error ? <ErrorState message={products.error} onRetry={products.reload} /> : null}
      {activeCategoryLoaded && products.data && !products.loading && !products.error && products.data.items.length === 0 ? (
        <EmptyState title="در این دسته محصولی موجود نیست." />
      ) : null}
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
