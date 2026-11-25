import { Link } from 'react-router-dom';
import { listCategories } from '../api/resources/catalog/actions/listCategories';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';

export function CategoriesPage() {
  const categories = useAsync((signal) => listCategories(signal), []);

  return (
    <>
      <Seo title="دسته‌بندی محصولات | حبوبات و خواربار" description="همه دسته‌های حبوبات، خشکبار، ادویه‌جات و خواربار." />
      <header className="page-heading">
        <p className="eyebrow">فروشگاه</p>
        <h1>دسته‌بندی‌ها</h1>
        <p>دسته مورد نظر را انتخاب کنید تا محصولات همان گروه را ببینید.</p>
      </header>

      {categories.loading ? <PageSkeleton rows={3} /> : null}
      {categories.error ? <ErrorState message={categories.error} onRetry={categories.reload} /> : null}
      {categories.data && categories.data.length === 0 ? <EmptyState title="دسته‌ای ثبت نشده است." /> : null}
      {categories.data && categories.data.length > 0 ? (
        <div className="category-grid">
          {categories.data.map((category) => (
            <Link key={category.id} to={`/categories/${encodeURIComponent(category.id)}`} className="category-card">
              {category.imageUrl ? (
                <img src={category.imageUrl} alt={category.imageAlternativeText || category.name} loading="lazy" decoding="async" width={96} height={96} />
              ) : (
                <span className="category-card-icon" aria-hidden="true">🌰</span>
              )}
              <h2>{category.name}</h2>
              <span className="text-link">مشاهده محصولات</span>
            </Link>
          ))}
        </div>
      ) : null}
    </>
  );
}
