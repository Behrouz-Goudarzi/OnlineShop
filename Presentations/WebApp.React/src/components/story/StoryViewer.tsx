import { useCallback, useEffect, useRef, useState, type PointerEvent as ReactPointerEvent } from 'react';
import { Link } from 'react-router-dom';
import { getProduct } from '../../api/resources/catalog/actions/getProduct';
import { getStory } from '../../api/resources/stories/actions/getStory';
import type { Product, StorySummary } from '../../api/types';
import { useAsync } from '../../hooks/useAsync';
import { Icon } from '../../icons/Icon';
import { formatNumber, formatQuantity } from '../../lib/quantity';
import { productDetailPath } from '../../lib/productUrl';
import { absoluteUrl, mediaUrl } from '../../lib/site';
import { useCart } from '../../state/CartProvider';
import { Button } from '../ui/Button';
import { Price } from '../ui/Price';

export interface StoryViewerProps {
  slug: string;
  list: StorySummary[];
  onClose: () => void;
  onOpenStory: (slug: string) => void;
}

/** Weight products are priced per kilogram, so the package line shows the price of the default portion. */
function lineTotal(product: Product): number {
  const policy = product.quantityPolicy;
  if (!policy?.byWeight) return product.price;
  return Math.round(product.price * (policy.minimumQuantity / 1000) * 100) / 100;
}

function mediaFile(source: string, name: string): Promise<File | null> {
  return fetch(source)
    .then((response) => (response.ok ? response.blob() : null))
    .then((blob) => {
      if (!blob || !blob.type.startsWith('image/')) return null;
      const extension = blob.type.split('/')[1] ?? 'jpg';
      return new File([blob], `${name}.${extension}`, { type: blob.type });
    })
    .catch(() => null);
}

/**
 * Full-screen story player: one vertical 9:16 stage over the current page, tap or swipe
 * to move, hold to pause, auto-advance by frame duration, background music, caption over
 * the media, and a closing shopping frame with the recipe package.
 */
export function StoryViewer({ slug, list, onClose, onOpenStory }: StoryViewerProps) {
  const story = useAsync((signal) => getStory(slug, signal), [slug]);
  const cart = useCart();

  const [index, setIndex] = useState(0);
  const [paused, setPaused] = useState(false);
  const [muted, setMuted] = useState(true);
  const [products, setProducts] = useState<Product[]>([]);
  const [note, setNote] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);

  const stageRef = useRef<HTMLDivElement | null>(null);
  const audioRef = useRef<HTMLAudioElement | null>(null);
  const videoRef = useRef<HTMLVideoElement | null>(null);
  const barRef = useRef<HTMLElement | null>(null);
  const pausedRef = useRef(false);
  const pressRef = useRef<{ x: number; y: number; at: number } | null>(null);
  const holdTimerRef = useRef<number | null>(null);

  pausedRef.current = paused;

  const slides = story.data?.slides ?? [];
  const atPackage = index >= slides.length;
  const slide = atPackage ? undefined : slides[index];
  const musicUrl = story.data?.musicUrl?.trim() || null;

  const advance = useCallback(
    (delta: number) => {
      setIndex((current) => Math.min(Math.max(current + delta, 0), slides.length));
    },
    [slides.length]
  );

  const goNext = useCallback(() => advance(1), [advance]);
  const goPrevious = useCallback(() => advance(-1), [advance]);

  const nextStory = list.findIndex((item) => item.slug === slug);
  const upcoming = nextStory >= 0 ? list[nextStory + 1] : undefined;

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

  // Still frames advance on their own duration; the bar is written straight to the DOM
  // so a 60fps timer never re-renders the player.
  useEffect(() => {
    if (!slide || slide.kind === 'Video') return;
    const duration = Math.max(2, slide.durationSeconds) * 1000;
    let frame = 0;
    let last = performance.now();
    let elapsed = 0;
    if (barRef.current) barRef.current.style.transform = 'scaleX(0)';
    const step = (now: number) => {
      const delta = now - last;
      last = now;
      if (!pausedRef.current) {
        elapsed += delta;
        const ratio = Math.min(1, elapsed / duration);
        if (barRef.current) barRef.current.style.transform = `scaleX(${ratio})`;
        if (ratio >= 1) {
          goNext();
          return;
        }
      }
      frame = requestAnimationFrame(step);
    };
    frame = requestAnimationFrame(step);
    return () => cancelAnimationFrame(frame);
  }, [slide, goNext]);

  // Background music follows the player: silent while paused and on the closing frame.
  useEffect(() => {
    const audio = audioRef.current;
    if (!audio || !musicUrl) return;
    if (paused || atPackage) {
      audio.pause();
      return;
    }
    void audio.play().catch(() => undefined);
  }, [paused, atPackage, musicUrl]);

  // A held frame freezes its clip as well.
  useEffect(() => {
    const video = videoRef.current;
    if (!video) return;
    if (paused) video.pause();
    else void video.play().catch(() => undefined);
  }, [paused, slide?.id]);

  // Lock the page behind the player and keep focus inside it.
  useEffect(() => {
    const previous = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    stageRef.current?.focus();
    return () => {
      document.body.style.overflow = previousOverflow;
      previous?.focus();
    };
  }, []);

  useEffect(() => {
    function onKey(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        event.preventDefault();
        onClose();
      } else if (event.key === 'ArrowLeft' || event.key === 'ArrowDown' || event.key === ' ') {
        event.preventDefault();
        goNext();
      } else if (event.key === 'ArrowRight' || event.key === 'ArrowUp') {
        event.preventDefault();
        goPrevious();
      }
    }
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [goNext, goPrevious, onClose]);

  function toggleSound() {
    const audio = audioRef.current;
    const next = !muted;
    setMuted(next);
    if (!audio) return;
    audio.muted = next;
    if (!next) {
      void audio.play().catch(() => setNote('پخش موسیقی در این مرورگر مجاز نشد.'));
    }
  }

  async function shareStory() {
    const data = story.data;
    if (!data) return;
    const url = absoluteUrl(`/stories/${encodeURIComponent(data.slug)}`);
    const payload: ShareData = {
      title: data.title,
      text: data.summary ?? `${data.title} — دستور پخت گام‌به‌گام همراه با پکیج مواد اولیه.`,
      url
    };
    const image = slide?.kind === 'Image' ? await mediaFile(mediaUrl(slide.mediaUrl) ?? slide.mediaUrl, data.slug) : null;
    if (image && navigator.canShare?.({ files: [image] })) payload.files = [image];
    try {
      if (navigator.share) {
        await navigator.share(payload);
        return;
      }
    } catch (failure) {
      if (failure instanceof DOMException && failure.name === 'AbortError') return;
    }
    try {
      await navigator.clipboard.writeText(url);
      setNote('نشانی استوری کپی شد؛ در اینستاگرام یا تلگرام بچسبانید.');
    } catch {
      setNote('اشتراک‌گذاری انجام نشد؛ نشانی صفحه را از نوار مرورگر کپی کنید.');
    }
  }

  async function addPackage() {
    if (products.length === 0) return;
    setAdding(true);
    setNote(null);
    try {
      const results = await Promise.all(products.map((product) => cart.add(product)));
      if (results.some((result) => result === false)) {
        setNote('افزودن همهٔ اقلام این پکیج انجام نشد.');
      } else if (results.some((result) => result === 'queued')) {
        setNote('اقلام پکیج پس از اتصال به سبد افزوده می‌شوند.');
      } else {
        setNote('همهٔ اقلام این پکیج به سبد خرید اضافه شد.');
      }
    } finally {
      setAdding(false);
    }
  }

  /** Header buttons, the closing frame and links must never count as a tap on the media. */
  function isControl(target: EventTarget | null): boolean {
    return target instanceof Element && target.closest('button, a, input, audio, .story-package') !== null;
  }

  function onPointerDown(event: ReactPointerEvent<HTMLDivElement>) {
    if (isControl(event.target)) return;
    pressRef.current = { x: event.clientX, y: event.clientY, at: performance.now() };
    // A short tap must not stutter the music; only a real hold pauses playback.
    holdTimerRef.current = window.setTimeout(() => setPaused(true), 180);
  }

  function onPointerUp(event: ReactPointerEvent<HTMLDivElement>) {
    if (holdTimerRef.current !== null) {
      window.clearTimeout(holdTimerRef.current);
      holdTimerRef.current = null;
    }
    const press = pressRef.current;
    pressRef.current = null;
    setPaused(false);
    if (!press) return;
    const dx = event.clientX - press.x;
    const dy = event.clientY - press.y;
    const held = performance.now() - press.at;
    if (Math.abs(dx) > 48 && Math.abs(dx) > Math.abs(dy)) {
      advance(dx > 0 ? -1 : 1);
      return;
    }
    if (dy > 90 && Math.abs(dy) > Math.abs(dx)) {
      onClose();
      return;
    }
    if (held > 320) return;
    // The document is right-to-left: the left half moves forward, like Instagram in Persian.
    const box = event.currentTarget.getBoundingClientRect();
    advance(event.clientX - box.left < box.width / 2 ? 1 : -1);
  }

  const total = products.reduce((sum, product) => sum + lineTotal(product), 0);

  return (
    <div className="story-overlay" role="dialog" aria-modal="true" aria-label={story.data?.title ?? 'استوری'}>
      <button type="button" className="story-overlay-backdrop" onClick={onClose} aria-label="بستن استوری" tabIndex={-1} />
      <div
        className="story-stage"
        ref={stageRef}
        tabIndex={-1}
        onPointerDown={onPointerDown}
        onPointerUp={onPointerUp}
        onPointerCancel={() => {
          pressRef.current = null;
          if (holdTimerRef.current !== null) {
            window.clearTimeout(holdTimerRef.current);
            holdTimerRef.current = null;
          }
          setPaused(false);
        }}
      >
        <div className="story-progress" aria-hidden="true">
          {[...slides, null].map((item, position) => (
            <span key={item?.id ?? 'package'} className={position < index ? 'done' : position === index ? 'active' : ''}>
              <i ref={position === index ? barRef : undefined} />
            </span>
          ))}
        </div>

        <header className="story-head">
          <div className="story-head-title">
            {story.data?.coverImageUrl ? (
              <img src={mediaUrl(story.data.coverImageUrl)} alt="" width={36} height={36} decoding="async" />
            ) : null}
            <div>
              <strong>{story.data?.title ?? 'در حال بارگذاری…'}</strong>
              <small>{atPackage ? 'پکیج پیشنهادی' : `گام ${index + 1} از ${slides.length}`}</small>
            </div>
          </div>
          <div className="story-head-actions">
            {musicUrl ? (
              <button
                type="button"
                className="story-icon-button"
                onClick={toggleSound}
                aria-pressed={!muted}
                aria-label={muted ? 'پخش موسیقی پس‌زمینه' : 'قطع موسیقی پس‌زمینه'}
                title={muted ? 'پخش موسیقی' : 'قطع موسیقی'}
              >
                <Icon name={muted ? 'Mute' : 'Music'} size={20} />
              </button>
            ) : null}
            <button type="button" className="story-icon-button" onClick={shareStory} aria-label="اشتراک‌گذاری استوری">
              <Icon name="Open" size={20} />
            </button>
            <button type="button" className="story-icon-button" onClick={onClose} aria-label="بستن استوری">
              <Icon name="Close" size={20} />
            </button>
          </div>
        </header>

        {story.loading ? <p className="story-status">در حال آماده‌سازی استوری…</p> : null}
        {story.error ? (
          <div className="story-status" role="alert">
            <p>{story.error}</p>
            <Button variant="secondary" onClick={story.reload}>
              تلاش دوباره
            </Button>
          </div>
        ) : null}

        {atPackage && story.data ? (
          <section className="story-package" aria-label="پکیج پیشنهادی این دستور">
            <h2>پکیج کامل این دستور</h2>
            <p className="muted">همهٔ موادی که برای این غذا لازم دارید، یک‌جا در سبد خرید.</p>
            <ul className="story-package-list">
              {products.map((product) => (
                <li key={product.id}>
                  {product.imageUrl ? (
                    <img src={mediaUrl(product.imageUrl)} alt={product.name} loading="lazy" decoding="async" width={48} height={48} />
                  ) : (
                    <span className="product-media-fallback" aria-hidden="true"><Icon name="Wheat" size={20} /></span>
                  )}
                  <div>
                    <Link to={productDetailPath(product)}>{product.name}</Link>
                    <small className="muted">
                      {formatQuantity(
                        product.quantityPolicy?.byWeight ? product.quantityPolicy.minimumQuantity : 1,
                        product.quantityPolicy,
                        product.unit
                      )}
                      {product.quantityPolicy?.byWeight ? ` · هر کیلوگرم ${formatNumber(product.price)}` : ''}
                    </small>
                  </div>
                  <Price amount={lineTotal(product)} currency={product.currency} />
                </li>
              ))}
            </ul>
            {products.length > 0 ? (
              <p className="story-package-total">
                جمع تقریبی: <Price amount={total} currency={products[0]?.currency} />
              </p>
            ) : (
              <p className="muted">اطلاعات محصولات این پکیج در دسترس نیست.</p>
            )}
            <div className="story-package-actions">
              <Button onClick={addPackage} loading={adding} disabled={products.length === 0 || cart.busy} block>
                افزودن پکیج به سبد خرید
              </Button>
              <Button variant="secondary" onClick={shareStory} block>
                اشتراک‌گذاری این دستور
              </Button>
              {upcoming ? (
                <Button variant="ghost" onClick={() => onOpenStory(upcoming.slug)} block>
                  استوری بعدی: {upcoming.title}
                </Button>
              ) : null}
            </div>
            {note ? <p className="inline-note" role="status">{note}</p> : null}
            {note?.includes('سبد') ? (
              <Link className="text-link" to="/cart">
                مشاهدهٔ سبد خرید
              </Link>
            ) : null}
          </section>
        ) : null}

        {!atPackage && slide ? (
          <>
            <div className="story-media">
              {slide.kind === 'Video' ? (
                <video
                  key={slide.id}
                  ref={videoRef}
                  src={mediaUrl(slide.mediaUrl)}
                  autoPlay
                  muted
                  playsInline
                  preload="metadata"
                  onTimeUpdate={(event) => {
                    const video = event.currentTarget;
                    if (video.duration > 0 && barRef.current) {
                      barRef.current.style.transform = `scaleX(${Math.min(1, video.currentTime / video.duration)})`;
                    }
                  }}
                  onEnded={goNext}
                />
              ) : (
                <img key={slide.id} src={mediaUrl(slide.mediaUrl)} alt={slide.caption ?? story.data?.title ?? ''} decoding="async" />
              )}
            </div>
            <div className="story-scrim" aria-hidden="true" />
            {slide.caption?.trim() ? <p className="story-caption">{slide.caption}</p> : null}
          </>
        ) : null}

        {!atPackage ? (
          <div className="story-controls">
            {/* D3: previous points right, next points left, on every surface in RTL. */}
            <button type="button" className="story-icon-button" onClick={goPrevious} aria-label="گام قبلی">
              <Icon name="ChevronPrev" size={20} />
            </button>
            <button
              type="button"
              className="story-icon-button"
              onClick={() => setPaused((value) => !value)}
              aria-pressed={paused}
              aria-label={paused ? 'ادامهٔ پخش' : 'توقف پخش'}
            >
              <Icon name={paused ? 'Play' : 'Pause'} size={20} />
            </button>
            <button type="button" className="story-icon-button" onClick={goNext} aria-label="گام بعدی">
              <Icon name="ChevronNext" size={20} />
            </button>
          </div>
        ) : null}

        {note && !atPackage ? <p className="story-note" role="status">{note}</p> : null}
        {musicUrl ? <audio ref={audioRef} src={musicUrl} loop muted preload="none" /> : null}
      </div>
    </div>
  );
}
