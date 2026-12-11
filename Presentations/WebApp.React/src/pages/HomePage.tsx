import { Link } from 'react-router-dom';
import { listCategories } from '../api/resources/catalog/actions/listCategories';
import { categoryPath } from '../lib/publicPaths';
import { listProducts } from '../api/resources/catalog/actions/listProducts';
import { listStories } from '../api/resources/stories/actions/listStories';
import { AdBanner } from '../components/ui/AdBanner';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { OnboardingCarousel } from '../components/onboarding/OnboardingCarousel';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { ProductGrid } from '../components/product/ProductGrid';
import { Seo } from '../components/ui/Seo';
import { StoryRail } from '../components/story/StoryRail';
import { RecentlyViewed } from '../components/product/RecentlyViewed';
import { Icon } from '../icons/Icon';
import { PlacedContent } from '../components/content/PlacedContent';
import { useAsync } from '../hooks/useAsync';
import { faqSchema, itemListSchema } from '../lib/schema';
import { mediaUrl } from '../lib/site';
import { useSite } from '../state/SiteProvider';

const homeFaq = [
  {
    question: 'خرید گرمی و کیلویی چطور انجام می‌شود؟',
    answer:
      'هر کالا واحد فروش مشخصی دارد. کالاهای وزنی با گرم و کیلوگرم و بر اساس حداقل مقدار و گام افزایشی که در صفحهٔ همان محصول نوشته شده سفارش داده می‌شوند.'
  },
  {
    question: 'هزینه و روش ارسال چگونه مشخص می‌شود؟',
    answer:
      'پس از انتخاب نشانی در مرحلهٔ تسویه حساب، روش‌های ارسال مجاز برای همان منطقه و هزینهٔ هر روش نمایش داده می‌شود.'
  },
  {
    question: 'برای ثبت سفارش باید حساب کاربری بسازم؟',
    answer: 'بله. برای ثبت سفارش و پیگیری آن باید وارد حساب کاربری شوید یا حساب بسازید.'
  }
];

export function HomePage() {
  const { settings } = useSite();
  const categories = useAsync((signal) => listCategories(signal), []);
  const products = useAsync((signal) => listProducts({ pageSize: 8 }, signal), []);
  const stories = useAsync((signal) => listStories(signal), []);

  // skill: sales-scenario-layouts - a featured row only when the catalogue really has a
  // discount; the section disappears instead of showing an empty shelf.
  const featured = (products.data?.items ?? []).filter(
    (product) => product.originalPrice != null && product.originalPrice > product.price
  );

  const jsonLd = [
    ...(products.data && products.data.items.length > 0
      ? [itemListSchema(products.data.items, { name: 'تازه‌های فروشگاه', path: '/' })]
      : []),
    faqSchema(homeFaq)
  ];

  return (
    <>
      <Seo
        title="حبوبات و خواربار تازه | خرید آنلاین حبوبات، خشکبار و ادویه"
        description="خرید گرمی و کیلویی حبوبات، خشکبار و ادویه‌جات با قیمت شفاف، ارسال به سراسر ایران و دستور پخت‌های گام‌به‌گام."
        canonicalPath="/"
        jsonLd={jsonLd}
      />

      {/* skill: onboarding - first-visit value carousel, skipped forever after one choice. */}
      <OnboardingCarousel />

      <section className="hero">
        <div className="hero-copy">
          <p className="eyebrow">{settings?.heroEyebrow || 'تازه، سالم، خانگی'}</p>
          <h1>{settings?.heroTitle || 'خوبی‌های هر روز را از ما بگیرید'}</h1>
          <p className="answer-summary">
            {settings?.heroSubtitle || 'حبوبات، خشکبار، ادویه‌جات و خواربار روزانه را گرمی یا کیلویی بخرید؛ قیمت هر کیلوگرم، حداقل سفارش و موجودی هر کالا در صفحهٔ همان محصول آمده است.'}
          </p>
        </div>
        <div className="hero-art" aria-hidden="true">
          {settings?.heroImageUrl ? <img src={mediaUrl(settings.heroImageUrl)} alt="" width={640} height={480} fetchPriority="high" decoding="async" /> : <Icon name="Basket" size={24} strokeWidth={1.2} />}
        </div>
      </section>

      <AdBanner placement={1} />

      {/* skill: card-layout-system - recipe stories as a swipeable rail under the hero. */}
      <StoryRail stories={stories.data ?? []} />

      {featured.length > 0 ? (
        <section className="section" aria-labelledby="home-featured">
          <div className="section-heading">
            <h2 id="home-featured">پیشنهادهای ویژه</h2>
            <Link className="text-link" to="/offers">همهٔ تخفیف‌ها</Link>
          </div>
          <ProductGrid products={featured} />
        </section>
      ) : null}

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
              <Link
                key={category.id}
                to={categoryPath(category)}
                className="category-chip"
                title={category.name}
              >
                {category.imageUrl ? (
                  <img src={mediaUrl(category.imageUrl)} alt={category.imageAlternativeText || category.name} loading="lazy" decoding="async" width={56} height={56} />
                ) : (
                  <span aria-hidden="true"><Icon name="Nut" size={20} /></span>
                )}
                <span>{category.name}</span>
              </Link>
            ))}
          </div>
        ) : null}
      </section>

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

      <RecentlyViewed />

      <PlacedContent placement="Home" title="راهنمای خرید و دانستنی‌ها" />

      <section className="section" aria-labelledby="home-faq">
        <h2 id="home-faq">پرسش‌های رایج خرید</h2>
        <ul className="faq-list">
          {homeFaq.map((item) => (
            <li key={item.question}>
              <details>
                <summary>{item.question}</summary>
                <p>{item.answer}</p>
              </details>
            </li>
          ))}
        </ul>
      </section>
    </>
  );
}
