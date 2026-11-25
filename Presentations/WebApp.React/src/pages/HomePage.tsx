import { Link } from 'react-router-dom';
import { listCategories } from '../api/resources/catalog/actions/listCategories';
import { listProducts } from '../api/resources/catalog/actions/listProducts';
import { listPromotions } from '../api/resources/promotions/actions/listPromotions';
import { AdBanner } from '../components/ui/AdBanner';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { ProductGrid } from '../components/product/ProductGrid';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';

export function HomePage() {
  const categories = useAsync((signal) => listCategories(signal), []);
  const products = useAsync((signal) => listProducts({ pageSize: 8 }, signal), []);
  const promotions = useAsync((signal) => listPromotions(signal), []);

  return (
    <>
      <Seo title="حبوبات و خواربار تازه | خرید آنلاین" description="حبوبات، خشکبار، ادویه‌جات و خواربار تازه با ارسال سریع." />

      <section className="hero">
        <div className="hero-copy">
          <p className="eyebrow">تازه، سالم، خانگی</p>
          <h1>خوبی‌های هر روز را از ما بگیرید</h1>
          <p>حبوبات و خشکبار تازه، ادویه‌جات خوش‌عطر و خواربار روزانه؛ با قیمت منصفانه و ارسال به موقع.</p>
          <div className="hero-actions">
            <Link className="button button-primary" to="/search">شروع خرید</Link>
            <Link className="button button-secondary" to="/offers">پیشنهادهای ویژه</Link>
          </div>
        </div>
        <div className="hero-art" aria-hidden="true">🧺</div>
      </section>

      <AdBanner placement={1} />

      <section className="section">
        <div className="section-heading">
          <h2>دسته‌بندی‌ها</h2>
          <Link className="text-link" to="/categories">همه دسته‌ها</Link>
        </div>
        {categories.loading ? <PageSkeleton rows={2} /> : null}
        {categories.error ? <ErrorState message={categories.error} onRetry={categories.reload} /> : null}
        {categories.data ? (
          <div className="category-strip">
            {categories.data.map((category) => (
              <Link key={category.id} to={`/categories/${encodeURIComponent(category.id)}`} className="category-chip">
                {category.imageUrl ? (
                  <img src={category.imageUrl} alt={category.imageAlternativeText || category.name} loading="lazy" decoding="async" width={56} height={56} />
                ) : (
                  <span aria-hidden="true">🌰</span>
                )}
                <span>{category.name}</span>
              </Link>
            ))}
          </div>
        ) : null}
      </section>

      {promotions.data && promotions.data.length > 0 ? (
        <section className="section">
          <h2>کمپین‌های این هفته</h2>
          <div className="promotion-grid">
            {promotions.data.map((promotion) => (
              <article key={promotion.id} className="promotion-card">
                <h3>{promotion.title}</h3>
                <p>{promotion.description}</p>
                {promotion.categoryId ? (
                  <Link className="text-link" to={`/categories/${encodeURIComponent(promotion.categoryId)}`}>دیدن محصولات</Link>
                ) : null}
              </article>
            ))}
          </div>
        </section>
      ) : null}

      <section className="section">
        <div className="section-heading">
          <h2>تازه‌های فروشگاه</h2>
          <Link className="text-link" to="/search">همه محصولات</Link>
        </div>
        {products.loading ? <PageSkeleton rows={3} /> : null}
        {products.error ? <ErrorState message={products.error} onRetry={products.reload} /> : null}
        {products.data && products.data.items.length === 0 ? <EmptyState title="هنوز محصولی منتشر نشده است." /> : null}
        {products.data && products.data.items.length > 0 ? <ProductGrid products={products.data.items} /> : null}
      </section>
    </>
  );
}
