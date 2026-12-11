import { Link } from 'react-router-dom';
import { listCategories } from '../api/resources/catalog/actions/listCategories';
import { categoryPath } from '../lib/publicPaths';
import { Breadcrumbs } from '../components/ui/Breadcrumbs';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { Icon } from '../icons/Icon';
import { breadcrumbSchema, collectionPageSchema } from '../lib/schema';
import { mediaUrl } from '../lib/site';

const crumbs = [
  { name: 'خانه', path: '/' },
  { name: 'دسته‌بندی‌ها', path: '/categories' }
];

export function CategoriesPage() {
  const categories = useAsync((signal) => listCategories(signal), []);

  return (
    <>
      <Seo
        title="دسته‌بندی محصولات | حبوبات، خشکبار و ادویه"
        description="همهٔ دسته‌های فروشگاه: خوار و بار، خشکبار و ادویه‌جات؛ با قیمت هر کیلوگرم و امکان خرید گرمی."
        canonicalPath="/categories"
        jsonLd={[
          collectionPageSchema({ name: 'دسته‌بندی محصولات', description: 'همهٔ دسته‌های فروشگاه.', path: '/categories' }),
          breadcrumbSchema(crumbs)
        ]}
      />
      <Breadcrumbs items={crumbs} />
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
            <Link key={category.id} to={categoryPath(category)} className="category-card">
              {category.imageUrl ? (
                <img src={mediaUrl(category.imageUrl)} alt={category.imageAlternativeText || category.name} loading="lazy" decoding="async" width={96} height={96} />
              ) : (
                <span className="category-card-icon" aria-hidden="true"><Icon name="Nut" /></span>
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
