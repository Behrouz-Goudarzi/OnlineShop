import { Link } from 'react-router-dom';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { ProductGrid } from '../components/product/ProductGrid';
import { Seo } from '../components/ui/Seo';
import { useWishlist } from '../state/WishlistProvider';

export function WishlistPage() {
  const { ids, products, loading, error, reload } = useWishlist();

  return (
    <>
      <Seo title="ذخیره‌شده‌ها | فروشگاه" noIndex />
      <header className="page-heading">
        <p className="eyebrow">لیست من</p>
        <h1>ذخیره‌شده‌ها</h1>
        <p>محصولاتی که برای خرید بعدی نشان کرده‌اید.</p>
      </header>

      {loading ? <PageSkeleton rows={3} /> : null}
      {error ? <ErrorState message={error} onRetry={() => void reload()} /> : null}
      {!loading && !error && products.length === 0 ? (
        ids.size === 0 ? (
          <EmptyState
            title="لیست ذخیره‌شده‌ها خالی است."
            description="روی قلب کنار هر محصول بزنید تا اینجا ذخیره شود."
          />
        ) : (
          <p>کالایی در فهرست شما ذخیره شده است، اما جزئیات آن برای نمایش در دسترس نیست.</p>
        )
      ) : null}
      {products.length > 0 ? <ProductGrid products={products} /> : null}
      <p className="muted">
        <Link className="text-link" to="/search">بازگشت به فروشگاه</Link>
      </p>
    </>
  );
}
