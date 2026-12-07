// skill: gallery + glass-neumorphism
// Product gallery: cross-fading viewer, thumbnail strip with a sliding indicator, glass
// arrows and dots, swipe, cursor-following zoom, pinch/double-tap zoom, and a full-screen
// lightbox with a focus trap. ArrowLeft advances in RTL, ArrowRight goes back.
// No srcset: the API returns one URL per image, so no variants are invented.
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import type { ProductImage } from '../../api/types';
import { Icon } from '../../icons/Icon';
import { mediaUrl } from '../../lib/site';
import styles from './ImageGallery.module.css';

interface GalleryItem {
  id: string;
  url: string;
  alt: string;
}

export interface ImageGalleryProps {
  /** Gallery images from GetProductResponse. */
  images?: ProductImage[] | null;
  /** Used when the product has no gallery images. */
  fallbackUrl?: string | null;
  /** Accessible name for the gallery and the alt text fallback. */
  alt: string;
  ratio?: 'square' | 'four-three';
}

const SWIPE_THRESHOLD = 40;
const MAX_ZOOM = 3;

function clamp(value: number, min: number, max: number): number {
  return Math.min(max, Math.max(min, value));
}

export function ImageGallery({ images, fallbackUrl, alt, ratio = 'four-three' }: ImageGalleryProps) {
  const items = useMemo<GalleryItem[]>(() => {
    const fromApi = (images ?? [])
      .filter((image) => Boolean(image?.url))
      .slice()
      .sort((a, b) => (a.displayOrder ?? 0) - (b.displayOrder ?? 0))
      .map((image) => ({
        id: image.id,
        url: image.url,
        alt: image.alternativeText?.trim() || alt,
      }));

    if (fromApi.length > 0) return fromApi;
    return fallbackUrl ? [{ id: 'fallback', url: fallbackUrl, alt }] : [];
  }, [images, fallbackUrl, alt]);

  const count = items.length;
  const [index, setIndex] = useState(0);
  const [open, setOpen] = useState(false);
  const [zoom, setZoom] = useState(1);
  const [origin, setOrigin] = useState({ x: 50, y: 50 });
  const [hoverZoom, setHoverZoom] = useState(false);

  const frameRef = useRef<HTMLDivElement | null>(null);
  const dialogRef = useRef<HTMLDivElement | null>(null);
  const pointers = useRef(new Map<number, { x: number; y: number }>());
  const pinchStart = useRef<{ distance: number; scale: number } | null>(null);
  const dragStart = useRef<{ x: number; y: number } | null>(null);
  const lastTap = useRef<{ time: number; x: number; y: number } | null>(null);

  const go = useCallback(
    (delta: number) => {
      if (count < 2) return;
      setIndex((current) => (current + delta + count) % count);
      setZoom(1);
    },
    [count],
  );

  const select = useCallback((next: number) => {
    setIndex(next);
    setZoom(1);
  }, []);

  // Keep the index valid if the product changes underneath the gallery.
  useEffect(() => {
    if (index >= count) setIndex(0);
  }, [index, count]);

  // Lightbox: focus trap, RTL arrow keys, Escape, scroll lock.
  useEffect(() => {
    if (!open) return;
    const previous = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    dialogRef.current?.focus();

    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        setOpen(false);
        return;
      }
      if (event.key === 'ArrowLeft') {
        event.preventDefault();
        go(1); // RTL: left advances
        return;
      }
      if (event.key === 'ArrowRight') {
        event.preventDefault();
        go(-1);
        return;
      }
      if (event.key !== 'Tab' || !dialogRef.current) return;

      const focusable = Array.from(
        dialogRef.current.querySelectorAll<HTMLElement>('button, [href], input, [tabindex]:not([tabindex="-1"])'),
      ).filter((element) => !element.hasAttribute('disabled'));
      if (focusable.length === 0) return;

      const first = focusable[0];
      const last = focusable[focusable.length - 1];
      if (!first || !last) return;
      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    };

    document.addEventListener('keydown', onKeyDown);
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    return () => {
      document.removeEventListener('keydown', onKeyDown);
      document.body.style.overflow = previousOverflow;
      previous?.focus();
    };
  }, [open, go]);

  function pointerDistance(): number {
    const [a, b] = Array.from(pointers.current.values());
    if (!a || !b) return 0;
    return Math.hypot(a.x - b.x, a.y - b.y);
  }

  function handlePointerDown(event: React.PointerEvent<HTMLDivElement>) {
    pointers.current.set(event.pointerId, { x: event.clientX, y: event.clientY });
    if (pointers.current.size === 2) {
      pinchStart.current = { distance: pointerDistance(), scale: zoom };
      return;
    }
    dragStart.current = { x: event.clientX, y: event.clientY };
  }

  function handlePointerMove(event: React.PointerEvent<HTMLDivElement>) {
    if (pointers.current.has(event.pointerId)) {
      pointers.current.set(event.pointerId, { x: event.clientX, y: event.clientY });
    }

    if (pointers.current.size === 2 && pinchStart.current) {
      const distance = pointerDistance();
      if (pinchStart.current.distance > 0) {
        setZoom(clamp((distance / pinchStart.current.distance) * pinchStart.current.scale, 1, MAX_ZOOM));
      }
      return;
    }

    // Cursor-following zoom: only for fine pointers, only while not dragging.
    const rect = event.currentTarget.getBoundingClientRect();
    if (rect.width === 0 || rect.height === 0) return;
    setOrigin({
      x: clamp(((event.clientX - rect.left) / rect.width) * 100, 0, 100),
      y: clamp(((event.clientY - rect.top) / rect.height) * 100, 0, 100),
    });
    if (window.matchMedia('(hover: hover) and (pointer: fine)').matches) setHoverZoom(true);
  }

  function handlePointerUp(event: React.PointerEvent<HTMLDivElement>) {
    const start = dragStart.current;
    pointers.current.delete(event.pointerId);
    if (pointers.current.size < 2) pinchStart.current = null;
    dragStart.current = null;

    if (start && pointers.current.size === 0) {
      const dx = event.clientX - start.x;
      const dy = event.clientY - start.y;
      if (Math.abs(dx) > SWIPE_THRESHOLD && Math.abs(dx) > Math.abs(dy)) {
        go(dx < 0 ? 1 : -1); // swipe towards the inline end advances
        return;
      }
    }

    // Double tap / double click toggles zoom at the tapped point.
    const now = Date.now();
    const previousTap = lastTap.current;
    if (previousTap && now - previousTap.time < 320 && Math.hypot(event.clientX - previousTap.x, event.clientY - previousTap.y) < 24) {
      setZoom((current) => (current > 1 ? 1 : 2));
      lastTap.current = null;
      return;
    }
    lastTap.current = { time: now, x: event.clientX, y: event.clientY };
  }

  function handleKeyDown(event: React.KeyboardEvent<HTMLDivElement>) {
    if (event.key === 'ArrowLeft') {
      event.preventDefault();
      go(1);
    } else if (event.key === 'ArrowRight') {
      event.preventDefault();
      go(-1);
    } else if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault();
      setOpen(true);
    }
  }

  function handleThumbnailKeyDown(event: React.KeyboardEvent<HTMLDivElement>) {
    const target = event.target;
    if (!(target instanceof HTMLButtonElement)) return;
    const current = Number(target.dataset.galleryIndex);
    if (!Number.isInteger(current)) return;

    const rtl = getComputedStyle(event.currentTarget).direction === 'rtl';
    let next = current;
    if (event.key === 'ArrowLeft') next = current + (rtl ? 1 : -1);
    else if (event.key === 'ArrowRight') next = current + (rtl ? -1 : 1);
    else if (event.key === 'Home') next = 0;
    else if (event.key === 'End') next = count - 1;
    else return;

    event.preventDefault();
    const bounded = clamp(next, 0, count - 1);
    select(bounded);
    event.currentTarget.querySelector<HTMLButtonElement>(`button[data-gallery-index="${bounded}"]`)?.focus();
  }

  if (count === 0) {
    return (
      <div className={`${styles.frame} ${ratio === 'square' ? styles.square : styles.fourThree}`}>
        <span className={styles.fallback} aria-hidden="true">
          <Icon name="Wheat" size={24} />
        </span>
      </div>
    );
  }

  const active = items[index] ?? items[0];
  const activeScale = zoom > 1 ? zoom : hoverZoom ? 1.8 : 1;

  return (
    <div className={styles.root}>
      <div
        ref={frameRef}
        className={`${styles.frame} ${ratio === 'square' ? styles.square : styles.fourThree}`}
        role="group"
        aria-roledescription="carousel"
        aria-label={`تصاویر ${alt}`}
        tabIndex={0}
        onKeyDown={handleKeyDown}
        onPointerDown={handlePointerDown}
        onPointerMove={handlePointerMove}
        onPointerUp={handlePointerUp}
        onPointerCancel={handlePointerUp}
        onPointerLeave={() => {
          setHoverZoom(false);
          pointers.current.clear();
          pinchStart.current = null;
          dragStart.current = null;
        }}
      >
        {items.map((item, itemIndex) => (
          <img
            key={item.id}
            className={`${styles.slide} ${itemIndex === index ? styles.slideActive : ''}`.trim()}
            src={mediaUrl(item.url)}
            alt={item.alt}
            loading="lazy"
            decoding="async"
            draggable={false}
            style={
              itemIndex === index
                ? { transformOrigin: `${origin.x}% ${origin.y}%`, transform: `scale(${activeScale})` }
                : undefined
            }
          />
        ))}

        <button type="button" className={styles.zoomButton} aria-label="نمایش تصویر بزرگ" onClick={() => setOpen(true)}>
          <Icon name="Show" size={20} />
        </button>

        {count > 1 ? (
          <>
            <button type="button" className={`${styles.arrow} ${styles.arrowPrev}`} aria-label="تصویر قبلی" onClick={() => go(-1)}>
              <Icon name="ChevronPrev" size={20} />
            </button>
            <button type="button" className={`${styles.arrow} ${styles.arrowNext}`} aria-label="تصویر بعدی" onClick={() => go(1)}>
              <Icon name="ChevronNext" size={20} />
            </button>
            <div className={styles.dots}>
              {items.map((item, itemIndex) => (
                <button
                  key={item.id}
                  type="button"
                  className={`${styles.dot} ${itemIndex === index ? styles.dotActive : ''}`.trim()}
                  aria-label={`تصویر ${itemIndex + 1} از ${count}`}
                  aria-current={itemIndex === index}
                  onClick={() => select(itemIndex)}
                />
              ))}
            </div>
          </>
        ) : null}
      </div>

      {count > 1 ? (
        <div className={styles.thumbs} role="group" aria-label="انتخاب تصویر محصول" onKeyDown={handleThumbnailKeyDown}>
          {items.map((item, itemIndex) => (
            <button
              key={item.id}
              type="button"
              className={`${styles.thumb} ${itemIndex === index ? styles.thumbActive : ''}`.trim()}
              aria-label={`نمایش تصویر ${itemIndex + 1}: ${item.alt}`}
              aria-current={itemIndex === index}
              data-gallery-index={itemIndex}
              onClick={() => select(itemIndex)}
            >
              <img src={mediaUrl(item.url)} alt="" loading="lazy" decoding="async" />
            </button>
          ))}
        </div>
      ) : null}

      <p className={styles.live} aria-live="polite">
        {`تصویر ${index + 1} از ${count}`}
      </p>

      {open && active
        ? createPortal(
            <div
              ref={dialogRef}
              className={styles.lightbox}
              role="dialog"
              aria-modal="true"
              aria-label={`تصویر بزرگ ${alt}`}
              tabIndex={-1}
            >
              <div className={styles.lightboxBar}>
                <span className={styles.counter}>
                  {index + 1} / {count}
                </span>
                <button
                  type="button"
                  className={styles.lightboxClose}
                  aria-label="بستن تصویر"
                  onClick={() => setOpen(false)}
                >
                  <Icon name="Close" size={20} />
                </button>
              </div>

              <div className={styles.lightboxStage}>
                {count > 1 ? (
                  <button
                    type="button"
                    className={`${styles.arrow} ${styles.arrowPrev}`}
                    aria-label="تصویر قبلی"
                    onClick={() => go(-1)}
                  >
                    <Icon name="ChevronPrev" size={20} />
                  </button>
                ) : null}
                <img className={styles.lightboxImage} src={mediaUrl(active.url)} alt={active.alt} decoding="async" />
                {count > 1 ? (
                  <button
                    type="button"
                    className={`${styles.arrow} ${styles.arrowNext}`}
                    aria-label="تصویر بعدی"
                    onClick={() => go(1)}
                  >
                    <Icon name="ChevronNext" size={20} />
                  </button>
                ) : null}
              </div>

              {count > 1 ? (
                <div className={`${styles.dots} ${styles.lightboxDots}`}>
                  {items.map((item, itemIndex) => (
                    <button
                      key={item.id}
                      type="button"
                      className={`${styles.dot} ${itemIndex === index ? styles.dotActive : ''}`.trim()}
                      aria-label={`تصویر ${itemIndex + 1} از ${count}`}
                      aria-current={itemIndex === index}
                      onClick={() => select(itemIndex)}
                    />
                  ))}
                </div>
              ) : null}
            </div>,
            document.body,
          )
        : null}
    </div>
  );
}
