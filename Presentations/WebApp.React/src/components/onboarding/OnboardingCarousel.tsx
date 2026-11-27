// skill: onboarding (value carousel) + progress-indicators (pager dots)
// Three slides, one idea each, skip always visible, the choice is remembered, and the
// track becomes a static list under prefers-reduced-motion.
import { useEffect, useRef, useState } from 'react';
import { Icon, type IconName } from '../../icons/Icon';

const STORAGE_KEY = 'onlineshop.onboarding.v1';

const slides: { title: string; body: string; icon: IconName }[] = [
  { title: 'خرید ساده', body: 'محصول را انتخاب کنید و در چند ثانیه سفارش را ثبت کنید.', icon: 'Basket' },
  { title: 'ارسال به موقع', body: 'منطقه و بازه تحویل را خودتان انتخاب می‌کنید.', icon: 'Truck' },
  { title: 'پیگیری سفارش', body: 'وضعیت هر سفارش را از حساب کاربری خود ببینید.', icon: 'Box' }
];

export function OnboardingCarousel() {
  const [done, setDone] = useState(() => {
    if (typeof window === 'undefined') return true;
    return window.localStorage.getItem(STORAGE_KEY) === 'done';
  });
  const [index, setIndex] = useState(0);
  const trackRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    const track = trackRef.current;
    if (!track || typeof IntersectionObserver === 'undefined') return;

    const observer = new IntersectionObserver(
      (entries) => {
        const visible = entries.find((entry) => entry.isIntersecting);
        const raw = visible ? (visible.target as HTMLElement).dataset.index : undefined;
        const next = Number(raw);
        if (Number.isFinite(next)) setIndex(next);
      },
      { root: track, threshold: 0.6 }
    );

    track.querySelectorAll('[data-index]').forEach((slide) => observer.observe(slide));
    return () => observer.disconnect();
  }, [done]);

  if (done) return null;

  const finish = () => {
    window.localStorage.setItem(STORAGE_KEY, 'done');
    setDone(true);
  };

  const go = (next: number) => {
    const slide = trackRef.current?.querySelector<HTMLElement>(`[data-index="${next}"]`);
    slide?.scrollIntoView({ behavior: 'smooth', inline: 'center', block: 'nearest' });
  };

  const last = index === slides.length - 1;

  return (
    <section className="onboarding" aria-label="معرفی فروشگاه">
      <div className="onboarding-track" ref={trackRef}>
        {slides.map((slide, position) => (
          <article
            key={slide.title}
            data-index={position}
            className="onboarding-slide"
            aria-hidden={position !== index}
          >
            <span className="onboarding-icon" aria-hidden="true"><Icon name={slide.icon} size={24} /></span>
            <h2>{slide.title}</h2>
            <p>{slide.body}</p>
          </article>
        ))}
      </div>

      <div className="onboarding-dots" role="group" aria-label="اسلایدهای معرفی">
        {slides.map((slide, position) => (
          <button
            key={slide.title}
            type="button"
            aria-current={position === index ? 'true' : undefined}
            aria-label={`اسلاید ${position + 1}: ${slide.title}`}
            className={position === index ? 'is-active' : undefined}
            onClick={() => go(position)}
          />
        ))}
      </div>

      <div className="onboarding-actions">
        <button
          type="button"
          className="button button-primary full-width"
          onClick={() => (last ? finish() : go(index + 1))}
        >
          {last ? 'شروع خرید' : 'بعدی'}
        </button>
        <button type="button" className="button button-ghost full-width" onClick={finish}>
          رد کردن
        </button>
      </div>
    </section>
  );
}
