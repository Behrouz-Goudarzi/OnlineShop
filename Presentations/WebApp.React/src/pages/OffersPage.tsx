import { Link } from 'react-router-dom';
import { listProducts } from '../api/resources/catalog/actions/listProducts';
import { Breadcrumbs } from '../components/ui/Breadcrumbs';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { ProductGrid } from '../components/product/ProductGrid';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { breadcrumbSchema, collectionPageSchema, itemListSchema } from '../lib/schema';

const crumbs = [
  { name: 'خانه', path: '/' },
  { name: 'پیشنهادهای ویژه', path: '/offers' }
];

/** Offers are products whose list price is above the current price. */
export function OffersPage() {
  const products = useAsync((signal) => listProducts({ pageSize: 60, sort: 'price-asc' }, signal), []);
  const discounted = (products.data?.items ?? []).filter(
    (product) => product.originalPrice !== null && product.originalPrice !== undefined && product.originalPrice > product.price
  );

  return (
    <>
      <Seo
        title="پیشنهادهای ویژه | محصولات دارای تخفیف"
        description="کالاهایی که قیمت فعلی‌شان از قیمت پیشین کمتر است؛ با قیمت هر کیلوگرم و موجودی به‌روز."
        canonicalPath="/offers"
        jsonLd={[
          collectionPageSchema({ name: 'پیشنهادهای ویژه', description: 'محصولات دارای تخفیف فروشگاه.', path: '/offers' }),
          breadcrumbSchema(crumbs),
          ...(discounted.length > 0 ? [itemListSchema(discounted, { name: 'پیشنهادهای ویژه', path: '/offers' })] : [])
        ]}
      />
      <Breadcrumbs items={crumbs} />
      <header className="page-heading">
        <p className="eyebrow">فرصت محدود</p>
        <h1>پیشنهادهای ویژه</h1>
        <p>محصولاتی که قیمت فعلی‌شان از قیمت پیشین کمتر است.</p>
      </header>

      {products.loading ? <PageSkeleton rows={3} /> : null}
      {products.error ? <ErrorState message={products.error} onRetry={products.reload} /> : null}
      {products.data && discounted.length === 0 ? (
        <>
          <EmptyState title="در میان کالاهای بررسی‌شده، پیشنهاد ویژه‌ای پیدا نشد" description="به‌زودی تخفیف‌های تازه اضافه می‌شود." />
          <div className="hero-actions">
            <Link className="button button-primary" to="/search">مرور محصولات</Link>
          </div>
        </>
      ) : null}
      {discounted.length > 0 ? <ProductGrid products={discounted} /> : null}
    </>
  );
}
