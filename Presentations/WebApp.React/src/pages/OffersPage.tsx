import { listProducts } from '../api/resources/catalog/actions/listProducts';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { ProductGrid } from '../components/product/ProductGrid';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';

/** Offers are products whose list price is above the current price. */
export function OffersPage() {
  const products = useAsync((signal) => listProducts({ pageSize: 60, sort: 'price-asc' }, signal), []);
  const discounted = (products.data?.items ?? []).filter(
    (product) => product.originalPrice !== null && product.originalPrice !== undefined && product.originalPrice > product.price
  );

  return (
    <>
      <Seo title="پیشنهادهای ویژه | فروشگاه" description="محصولات دارای تخفیف فروشگاه." />
      <header className="page-heading">
        <p className="eyebrow">فرصت محدود</p>
        <h1>پیشنهادهای ویژه</h1>
        <p>محصولاتی که قیمت فعلی‌شان از قیمت پیشین کمتر است.</p>
      </header>

      {products.loading ? <PageSkeleton rows={3} /> : null}
      {products.error ? <ErrorState message={products.error} onRetry={products.reload} /> : null}
      {products.data && discounted.length === 0 ? (
        <EmptyState title="در حال حاضر پیشنهاد ویژه‌ای فعال نیست." description="به‌زودی تخفیف‌های تازه اضافه می‌شود." />
      ) : null}
      {discounted.length > 0 ? <ProductGrid products={discounted} /> : null}
    </>
  );
}
