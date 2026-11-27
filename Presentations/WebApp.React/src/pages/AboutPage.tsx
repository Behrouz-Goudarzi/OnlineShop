import { Link } from 'react-router-dom';
import { getPlacement } from '../api/resources/content/actions/getPlacement';
import { Breadcrumbs } from '../components/ui/Breadcrumbs';
import { ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { Icon, resolveIcon } from '../icons/Icon';
import { absoluteUrl, mediaUrl } from '../lib/site';
import { sanitizeHtml } from '../lib/sanitizeHtml';
import { breadcrumbSchema } from '../lib/schema';
import { APP_NAME } from '../api/config';
import { useSite } from '../state/SiteProvider';

const crumbs = [
  { name: 'خانه', path: '/' },
  { name: 'درباره ما', path: '/about' }
];

interface Highlight {
  icon: string;
  title: string;
  text: string;
}

/** Each line of the admin field is `icon|title|text`. */
function parseHighlights(raw?: string | null): Highlight[] {
  return (raw ?? '')
    .split('\n')
    .map((line) => line.split('|').map((part) => part.trim()))
    .filter((parts) => parts.length >= 2 && parts[1])
    .map((parts) => ({ icon: parts[0] || '•', title: parts[1] ?? '', text: parts[2] ?? '' }));
}

const fallbackHighlights: Highlight[] = [
  { icon: 'Wheat', title: 'انتخاب از منبع', text: 'حبوبات و خشکبار از کشاورز و عمده‌فروش معتبر، با بررسی نمونه پیش از بسته‌بندی.' },
  { icon: 'Compare', title: 'فروش گرمی و کیلویی', text: 'هر مقدار که لازم دارید؛ قیمت بر پایهٔ هر کیلو و وزن دقیق محاسبه می‌شود.' },
  { icon: 'Truck', title: 'ارسال محافظت‌شده', text: 'بسته‌بندی مقاوم و ارسال به سراسر ایران.' },
  { icon: 'Search', title: 'قیمت شفاف', text: 'قیمت هر کیلو، وزن و جمع سبد پیش از پرداخت کامل مشخص است.' }
];

const fallbackBody = `
<p>فروشگاه ما از یک ایدهٔ ساده شروع شد: خرید حبوبات، خشکبار و ادویه نباید حدس و گمان داشته باشد. هر کیلو باید همان چیزی باشد که می‌بینید، با قیمتی که از قبل می‌دانید.</p>
<h2>از منبع تا بسته‌بندی</h2>
<p>حبوبات و خشکبار را از کشاورزان و عمده‌فروش‌های شناخته‌شده تهیه می‌کنیم، پیش از بسته‌بندی نمونه‌ها را از نظر بو، رنگ، اندازهٔ دانه و میزان ناخالصی بررسی می‌کنیم و بسته‌ها را در بسته‌بندی محافظ و قابل بستن می‌فرستیم.</p>
<h2>چرا گرمی می‌فروشیم؟</h2>
<p>چون هر آشپزخانه اندازهٔ خودش را دارد. می‌توانید ۲۵۰ گرم زعفران‌دار یا ۵ کیلو عدس سفارش دهید؛ قیمت بر پایهٔ هر کیلو محاسبه می‌شود و جمع سبد پیش از پرداخت کامل مشخص است.</p>
`;

/** The about landing page: hero, highlights, story and the content blocks placed for About. */
export function AboutPage() {
  const { settings } = useSite();
  const sections = useAsync((signal) => getPlacement('About', undefined, signal), []);

  const title = settings?.aboutTitle?.trim() || 'دربارهٔ ما';
  const subtitle =
    settings?.aboutSubtitle?.trim() ||
    'حبوبات، خشکبار و ادویه‌های تازه را با وزن دقیق و قیمت شفاف به آشپزخانهٔ شما می‌رسانیم.';
  const highlights = parseHighlights(settings?.aboutHighlights);
  const body = settings?.aboutBody?.trim() || fallbackBody;
  const siteName = settings?.siteName || APP_NAME;
  const placed = (sections.data?.items ?? []).filter((page) => page.status === 2);

  const jsonLd = [
    {
      '@context': 'https://schema.org',
      '@type': 'AboutPage',
      name: title,
      description: subtitle,
      url: absoluteUrl('/about'),
      mainEntity: {
        '@type': 'Organization',
        name: siteName,
        description: settings?.siteDescription || subtitle,
        ...(settings?.supportPhone ? { telephone: settings.supportPhone } : {}),
        ...(settings?.supportEmail ? { email: settings.supportEmail } : {}),
        ...(settings?.address ? { address: { '@type': 'PostalAddress', streetAddress: settings.address, addressCountry: 'IR' } } : {})
      }
    },
    breadcrumbSchema(crumbs)
  ];

  return (
    <>
      <Seo
        title={`${title} | ${siteName}`}
        description={subtitle}
        image={settings?.aboutHeroImageUrl ?? null}
        canonicalPath="/about"
        jsonLd={jsonLd}
        keywords={[title, siteName, 'حبوبات', 'خشکبار', 'ادویه', 'خوار و بار']}
      />

      <Breadcrumbs items={crumbs} />

      <section className="about-hero">
        <div className="about-hero-copy">
          <p className="eyebrow">داستان فروشگاه</p>
          <h1>{title}</h1>
          <p className="answer-summary">{subtitle}</p>
          <div className="about-hero-actions">
            <Link className="button button-primary" to="/categories">
              دیدن دسته‌بندی‌ها
            </Link>
            <Link className="button button-secondary" to="/contact">
              ارتباط با ما
            </Link>
          </div>
        </div>
        <div className="about-hero-media">
          {settings?.aboutHeroImageUrl ? (
            <img src={mediaUrl(settings.aboutHeroImageUrl)} alt={title} width={640} height={480} decoding="async" />
          ) : (
            <div className="about-hero-fallback" aria-hidden="true">
              <span><Icon name="Wheat" /></span><span><Icon name="Nut" /></span><span><Icon name="Flame" /></span>
            </div>
          )}
        </div>
      </section>

      <section className="section" aria-labelledby="about-highlights">
        <div className="section-heading">
          <h2 id="about-highlights">چرا از ما می‌خرید؟</h2>
        </div>
        <ul className="about-highlights">
          {(highlights.length > 0 ? highlights : fallbackHighlights).map((item) => (
            <li key={item.title}>
              <span className="about-highlight-icon" aria-hidden="true"><Icon name={resolveIcon(item.icon)} /></span>
              <strong>{item.title}</strong>
              {item.text ? <p>{item.text}</p> : null}
            </li>
          ))}
        </ul>
      </section>

      <section className="section about-story" aria-labelledby="about-story-title">
        <div>
          <h2 id="about-story-title">چگونه کار می‌کنیم</h2>
          <div className="prose" dangerouslySetInnerHTML={{ __html: sanitizeHtml(body) }} />
        </div>
        <aside className="about-facts" aria-label="اطلاعات فروشگاه">
          <h2>در یک نگاه</h2>
          <dl className="fact-list">
            <div><dt>نام فروشگاه</dt><dd>{siteName}</dd></div>
            {settings?.supportPhone ? <div><dt>تلفن</dt><dd dir="ltr">{settings.supportPhone}</dd></div> : null}
            {settings?.supportEmail ? <div><dt>ایمیل</dt><dd dir="ltr">{settings.supportEmail}</dd></div> : null}
            {settings?.address ? <div><dt>نشانی</dt><dd>{settings.address}</dd></div> : null}
          </dl>
          <div className="about-facts-links">
            {settings?.telegramUrl ? <a href={settings.telegramUrl} target="_blank" rel="noreferrer">تلگرام</a> : null}
            {settings?.instagramUrl ? <a href={settings.instagramUrl} target="_blank" rel="noreferrer">اینستاگرام</a> : null}
            <Link to="/pages/rules">قوانین خرید</Link>
          </div>
        </aside>
      </section>

      {sections.loading ? <PageSkeleton rows={2} /> : null}
      {sections.error ? <ErrorState message={sections.error} onRetry={sections.reload} /> : null}
      {placed.length > 0 ? (
        <section className="section" aria-labelledby="about-sections">
          <div className="section-heading">
            <h2 id="about-sections">بیشتر بدانید</h2>
          </div>
          <ul className="about-sections">
            {placed.map((page) => (
              <li key={page.id}>
                <Link to={`/pages/${encodeURIComponent(page.slug)}`}>
                  {page.coverImageUrl ? (
                    <img src={mediaUrl(page.coverImageUrl)} alt="" loading="lazy" decoding="async" width={320} height={200} />
                  ) : null}
                  <strong>{page.title}</strong>
                  {page.summary ? <p>{page.summary}</p> : null}
                </Link>
              </li>
            ))}
          </ul>
        </section>
      ) : null}

      <section className="about-cta" aria-labelledby="about-cta-title">
        <div>
          <h2 id="about-cta-title">سبد خریدتان را با خیال راحت پر کنید</h2>
          <p>قیمت هر کیلو مشخص است، وزن را خودتان انتخاب می‌کنید و پیش از پرداخت همه‌چیز را می‌بینید.</p>
        </div>
        <div className="about-cta-actions">
          <Link className="button button-primary" to="/search">شروع خرید</Link>
          <Link className="button button-secondary" to="/stories">دستور پخت‌ها</Link>
        </div>
      </section>
    </>
  );
}
