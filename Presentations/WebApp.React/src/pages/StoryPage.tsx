import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { getProduct } from '../api/resources/catalog/actions/getProduct';
import { getStory } from '../api/resources/stories/actions/getStory';
import type { Product } from '../api/types';
import { Button } from '../components/ui/Button';
import { Breadcrumbs } from '../components/ui/Breadcrumbs';
import { ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Price } from '../components/ui/Price';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { formatNumber, formatQuantity } from '../lib/quantity';
import { useCart } from '../state/CartProvider';
import { breadcrumbSchema, recipeSchema } from '../lib/schema';

function prefersReducedMotion(): boolean {
  return typeof window !== 'undefined' && window.matchMedia?.('(prefers-reduced-motion: reduce)').matches === true;
}

/** Weight products are priced per kilogram, so the package line shows the price of the default portion. */
function lineTotal(product: Product): number {
  const policy = product.quantityPolicy;
  if (!policy?.byWeight) return product.price;
  return Math.round(product.price * (policy.minimumQuantity / 1000) * 100) / 100;
}

export function StoryPage() {
  const { slug = '' } = useParams();
  const story = useAsync((signal) => getStory(slug, signal), [slug]);
  const cart = useCart();

  const [index, setIndex] = useState(0);
  const [progress, setProgress] = useState(0);
  const [paused, setPaused] = useState(false);
  const [products, setProducts] = useState<Product[]>([]);
  const [note, setNote] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const reducedMotion = useMemo(prefersReducedMotion, []);

  const slides = story.data?.slides ?? [];
  const atPackage = index >= slides.length;
  const slide = atPackage ? null : slides[index];

  const goTo = useCallback((next: number) => {
    setProgress(0);
    setIndex((current) => {
      const target = Math.min(Math.max(next, 0), slides.length);
      return target === current ? current : target;
    });
  }, [slides.length]);

  const goNext = useCallback(() => {
    setProgress(0);
    setIndex((current) => Math.min(current + 1, slides.length));
  }, [slides.length]);

  const goPrevious = useCallback(() => {
    setProgress(0);
    setIndex((current) => Math.max(current - 1, 0));
  }, []);

  // The recommended products turn the story into a shopping list.
  useEffect(() => {
    const ids = story.data?.productIds ?? [];
    if (ids.length === 0) {
      setProducts([]);
      return;
    }
    let cancelled = false;
    void Promise.allSettled(ids.map((id) => getProduct(id))).then((results) => {
      if (cancelled) return;
      setProducts(results.flatMap((result) => (result.status === 'fulfilled' ? [result.value] : [])));
    });
    return () => {
      cancelled = true;
    };
  }, [story.data]);

  // Still frames advance on their own duration; videos advance when they end.
  useEffect(() => {
    if (!slide || slide.kind === 'Video' || paused || reducedMotion) return;
    const duration = Math.max(2, slide.durationSeconds) * 1000;
    const started = Date.now();
    setProgress(0);
    const timer = window.setInterval(() => {
      const next = Math.min(1, (Date.now() - started) / duration);
      setProgress(next);
      if (next >= 1) {
        window.clearInterval(timer);
        goNext();
      }
    }, 100);
    return () => window.clearInterval(timer);
  }, [slide, paused, reducedMotion, goNext]);

  useEffect(() => {
    function onKey(event: KeyboardEvent) {
      if (event.key === 'ArrowRight' || event.key === ' ') {
        event.preventDefault();
        goNext();
      } else if (event.key === 'ArrowLeft') {
        event.preventDefault();
        goPrevious();
      } else if (event.key === 'Escape') {
        setPaused(true);
      }
    }
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [goNext, goPrevious]);

  async function share() {
    const url = window.location.href;
    const title = story.data?.title ?? 'داستان آشپزی';
    try {
      if (navigator.share) {
        await navigator.share({ title, text: story.data?.summary ?? title, url });
        return;
      }
      await navigator.clipboard.writeText(url);
      setNote('نشانی استوری کپی شد.');
    } catch {
      setNote('اشتراک‌گذاری انجام نشد؛ نشانی صفحه را از نوار مرورگر کپی کنید.');
    }
  }

  async function addPackage() {
    if (products.length === 0) return;
    setAdding(true);
    setNote(null);
    try {
      for (const product of products) await cart.add(product);
      setNote('همهٔ اقلام این پکیج به سبد خرید اضافه شد.');
    } finally {
      setAdding(false);
    }
  }

  if (story.loading) return <PageSkeleton rows={4} />;
  if (story.error) return <ErrorState message={story.error} onRetry={story.reload} />;
  if (!story.data) return null;

  const data = story.data;
  const total = products.reduce((sum, product) => sum + lineTotal(product), 0);
  const storyPath = `/stories/${encodeURIComponent(data.slug)}`;
  const crumbs = useMemo(
    () => [
      { name: 'خانه', path: '/' },
      { name: 'دستور پخت‌ها', path: '/stories' },
      { name: data.title, path: storyPath }
    ],
    [data.title, storyPath]
  );
  // The player re-renders on every progress tick, so the graph must stay referentially stable.
  const jsonLd = useMemo(() => [recipeSchema(data, products), breadcrumbSchema(crumbs)], [data, products, crumbs]);

  return (
    <>
      <Seo
        title={`دستور پخت ${data.title} | داستان آشپزی`}
        description={data.summary ?? `${data.title} — دستور پخت گام‌به‌گام همراه با پکیج مواد اولیه.`}
        image={data.coverImageUrl ?? null}
        type="article"
        jsonLd={jsonLd}
        canonicalPath={storyPath}
        keywords={[data.title, 'دستور پخت', 'آشپزی ایرانی', ...products.slice(0, 5).map((product) => product.name)]}
      />

      <Breadcrumbs items={crumbs} />

      <section className="section" aria-labelledby="story-glance">
        <h1 id="story-glance">{data.title}</h1>
        <p className="answer-summary">
          {data.summary ??
            `${data.title} در ${slides.length} گام آماده می‌شود؛ مواد اولیهٔ همین دستور در پایان استوری به‌صورت یک پکیج قابل افزودن به سبد خرید ارائه می‌شود.`}
        </p>
        {products.length > 0 ? (
          <p className="muted">
            مواد لازم: {products.map((product) => product.name).join('، ')}
          </p>
        ) : null}
      </section>

      <div className="story-viewer">
        <div className="story-stage" aria-live="polite">
          <div className="story-progress" role="progressbar" aria-valuemin={0} aria-valuemax={slides.length + 1} aria-valuenow={index + 1} aria-label="پیشرفت استوری">
            {[...slides, null].map((item, position) => (
              <span key={item?.id ?? 'package'} className={position < index ? 'done' : position === index ? 'active' : ''}>
                <i style={position === index ? { transform: `scaleX(${progress})` } : undefined} />
              </span>
            ))}
          </div>

          <header className="story-head">
            <div>
              <strong>{data.title}</strong>
              <small>{atPackage ? 'پکیج پیشنهادی' : `گام ${index + 1} از ${slides.length}`}</small>
            </div>
            <div className="story-head-actions">
              <button type="button" className="story-icon-button" onClick={() => setPaused((value) => !value)} aria-pressed={paused} aria-label={paused ? 'ادامهٔ پخش' : 'توقف پخش'}>
                {paused ? '▶' : '❚❚'}
              </button>
              <button type="button" className="story-icon-button" onClick={share} aria-label="اشتراک‌گذاری استوری">↗</button>
              <Link className="story-icon-button" to="/" aria-label="بستن استوری">✕</Link>
            </div>
          </header>

          {atPackage ? (
            <section className="story-package">
              <h2>پکیج کامل این دستور</h2>
              <p className="muted">همهٔ موادی که برای این غذا لازم دارید، یک‌جا در سبد خرید.</p>
              <ul className="story-package-list">
                {products.map((product) => (
                  <li key={product.id}>
                    {product.imageUrl ? (
                      <img src={product.imageUrl} alt={product.name} loading="lazy" decoding="async" width={56} height={56} />
                    ) : (
                      <span className="product-media-fallback" aria-hidden="true">🌾</span>
                    )}
                    <div>
                      <Link to={`/products/${encodeURIComponent(product.id)}`}>{product.name}</Link>
                      <small className="muted">
                        {formatQuantity(product.quantityPolicy?.byWeight ? product.quantityPolicy.minimumQuantity : 1, product.quantityPolicy, product.unit)}
                        {product.quantityPolicy?.byWeight ? ` · هر کیلوگرم ${formatNumber(product.price)}` : ''}
                      </small>
                    </div>
                    <Price amount={lineTotal(product)} currency={product.currency} />
                  </li>
                ))}
              </ul>
              {products.length > 0 ? (
                <p className="story-package-total">جمع تقریبی: <Price amount={total} currency={products[0]?.currency} /></p>
              ) : (
                <p className="muted">اطلاعات محصولات این پکیج در دسترس نیست.</p>
              )}
              <div className="story-package-actions">
                <Button onClick={addPackage} loading={adding} disabled={products.length === 0 || cart.busy}>
                  افزودن پکیج به سبد خرید
                </Button>
                <Button variant="secondary" onClick={share}>اشتراک‌گذاری این دستور</Button>
              </div>
              {note ? <p className="inline-note" role="status">{note}</p> : null}
              {note?.includes('سبد') ? <Link className="text-link" to="/cart">مشاهدهٔ سبد خرید</Link> : null}
            </section>
          ) : (
            <>
              <div className="story-media">
                {slide?.kind === 'Video' ? (
                  <>
                    <video
                      key={slide.id}
                      src={slide.mediaUrl}
                      autoPlay={!reducedMotion}
                      muted
                      playsInline
                      controls
                      preload="metadata"
                      onTimeUpdate={(event) => {
                        const video = event.currentTarget;
                        if (video.duration > 0) setProgress(Math.min(1, video.currentTime / video.duration));
                      }}
                      onEnded={goNext}
                    />
                    <p className="story-media-hint">صدا بسته است؛ برای شنیدن، روی ویدئو بزنید.</p>
                  </>
                ) : (
                  <img key={slide?.id} src={slide?.mediaUrl} alt={slide?.caption ?? data.title} loading="eager" decoding="async" />
                )}
              </div>
              <button type="button" className="story-tap previous" onClick={goPrevious} aria-label="گام قبلی" />
              <button type="button" className="story-tap next" onClick={goNext} aria-label="گام بعدی" />
              {slide?.caption ? <p className="story-caption">{slide.caption}</p> : null}
            </>
          )}
        </div>
      </div>

      <div className="story-footer-links">
        <button type="button" className="text-button" onClick={goPrevious} disabled={index === 0}>گام قبلی</button>
        <button type="button" className="text-button" onClick={() => goTo(slides.length)}>پکیج پیشنهادی</button>
        <button type="button" className="text-button" onClick={goNext} disabled={atPackage}>گام بعدی</button>
      </div>

      {slides.some((item) => item.caption?.trim()) ? (
        <section className="section" aria-labelledby="story-steps">
          <h2 id="story-steps">مراحل دستور پخت</h2>
          <ol className="story-steps">
            {slides.map((item, position) => (
              <li key={item.id}>
                <button type="button" className="story-step-link" onClick={() => goTo(position)}>
                  <span className="story-step-number">{position + 1}</span>
                  <span>{item.caption?.trim() || `گام ${position + 1}`}</span>
                </button>
              </li>
            ))}
          </ol>
        </section>
      ) : null}
    </>
  );
}
