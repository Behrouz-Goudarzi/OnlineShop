# Onboarding

Group: Guidance · Platforms: all · Depends on: button-system, progress-indicators

## Purpose

Eight ways to teach a first-time user without a wall of text. Each one has a
single job; pick the smallest pattern that does it and let the user leave.

## Rules

1. **Every onboarding surface is skippable** and remembers the choice
   (`localStorage` or the user profile). Never show the same intro twice.
2. **One idea per step.** A carousel slide, a coach mark and a wizard step each
   carry one sentence and one action.
3. **Never block the product behind onboarding.** The user can reach the app in
   one tap from any step.
4. **Coach marks point at a real element** and are anchored to it; if the target
   is missing, do not show the mark.
5. **Permission priming comes before the system prompt**, explains the benefit
   in one line, and offers "بعداً". Ask for the OS permission only after the
   user taps the priming button.
6. **Progress is visible** whenever there is more than one step.
7. **Empty states carry exactly one button** that performs the action that fills
   the screen.
8. **No invented numbers or claims.** "ارسال به موقع" only if the shop does it;
   never "۹۸٪ رضایت" without a source.
9. **Respect reduced motion** — carousels become a plain stacked list.

## The eight patterns

| Pattern | Use for | Key detail |
| --- | --- | --- |
| Value carousel | First launch | 3 slides, dots, skip always visible |
| Coach mark | One key action | Anchored bubble + spotlight, dismiss on tap outside |
| Checklist | Setup progress | Persisted per item, shows the next unfinished item first |
| Product tour | Complex dashboard | 4–6 steps max, next/back, ends on the real screen |
| Permission priming | Notifications, location | Benefit line + "اجازه بده" / "بعداً" before the OS prompt |
| Interests picker | Personalising a feed | Multi-select chips, "رد کردن" always available |
| Empty state | Zero data | One sentence + one primary button |
| Setup wizard | Account or shop setup | One question per step, back always works |

## Do / Don't

| Do | Don't |
| --- | --- |
| Skip visible on every slide | Skip hidden until the last slide |
| `localStorage` flag so the intro never repeats | Intro that reappears after every reload |
| Coach mark anchored to the real button | Coach mark floating in the middle of the screen |
| "اجازه اعلان بده" after explaining the benefit | System permission prompt on first paint |
| Empty state with "افزودن اولین محصول" | Empty state with three competing buttons |
| One question per wizard step | Seven fields on the first step |

## Copy-ready snippet

```tsx
// skill: onboarding
import { useEffect, useRef, useState } from 'react';

const STORAGE_KEY = 'onboarding.intro.v1';

const slides = [
  { title: 'خرید ساده', body: 'محصول را انتخاب کنید و در چند ثانیه سفارش دهید.', icon: '🧺' },
  { title: 'ارسال به موقع', body: 'منطقه و بازه تحویل را خودتان انتخاب می‌کنید.', icon: '🚚' },
  { title: 'پیگیری سفارش', body: 'وضعیت هر سفارش را از حساب خود ببینید.', icon: '📦' }
];

export function OnboardingCarousel({ onDone }: { onDone: () => void }) {
  const [index, setIndex] = useState(0);
  const trackRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    const track = trackRef.current;
    if (!track) return;
    const observer = new IntersectionObserver(
      (entries) => {
        const visible = entries.find((entry) => entry.isIntersecting);
        if (visible) setIndex(Number((visible.target as HTMLElement).dataset.index));
      },
      { root: track, threshold: 0.6 }
    );
    track.querySelectorAll('[data-index]').forEach((slide) => observer.observe(slide));
    return () => observer.disconnect();
  }, []);

  const finish = () => {
    localStorage.setItem(STORAGE_KEY, 'done');
    onDone();
  };

  const go = (next: number) => {
    const track = trackRef.current;
    const slide = track?.querySelector<HTMLElement>(`[data-index="${next}"]`);
    slide?.scrollIntoView({ behavior: 'smooth', inline: 'center', block: 'nearest' });
  };

  const last = index === slides.length - 1;

  return (
    <section className="onboarding" aria-label="معرفی فروشگاه">
      <div className="onboarding-track" ref={trackRef}>
        {slides.map((slide, position) => (
          <article key={slide.title} data-index={position} className="onboarding-slide" aria-hidden={position !== index}>
            <span className="onboarding-icon" aria-hidden="true">{slide.icon}</span>
            <h2>{slide.title}</h2>
            <p>{slide.body}</p>
          </article>
        ))}
      </div>

      <div className="onboarding-dots" role="tablist" aria-label="اسلایدها">
        {slides.map((slide, position) => (
          <button
            key={slide.title}
            type="button"
            role="tab"
            aria-selected={position === index}
            aria-label={`اسلاید ${position + 1}`}
            className={position === index ? 'is-active' : undefined}
            onClick={() => go(position)}
          />
        ))}
      </div>

      <div className="onboarding-actions">
        <button type="button" className="btn btn-primary btn-block" onClick={() => (last ? finish() : go(index + 1))}>
          {last ? 'شروع خرید' : 'بعدی'}
        </button>
        <button type="button" className="btn btn-ghost" onClick={finish}>رد کردن</button>
      </div>
    </section>
  );
}
```

```css
.onboarding-track {
  display: flex;
  gap: 16px;
  overflow-x: auto;
  scroll-snap-type: x mandatory;
  scrollbar-width: none;
  padding-inline: 4px;
}

.onboarding-slide {
  flex: 0 0 100%;
  scroll-snap-align: center;
  display: grid;
  justify-items: center;
  gap: 8px;
  padding: 24px;
  text-align: center;
  border: 1px solid var(--border);
  border-radius: 20px;
  background: var(--surface);
}

.onboarding-icon {
  font-size: 48px;
}

.onboarding-dots {
  display: flex;
  justify-content: center;
  gap: 8px;
  margin-block: 16px;
}

.onboarding-dots button {
  width: 48px;
  height: 48px;
  padding: 0;
  border: 0;
  background: transparent;
  cursor: pointer;
}

.onboarding-dots button::before {
  content: '';
  display: block;
  width: 8px;
  height: 8px;
  margin: auto;
  border-radius: 999px;
  background: var(--border);
  transition: width 200ms ease, background-color 200ms ease;
}

.onboarding-dots button.is-active::before {
  width: 24px;
  background: var(--primary);
}

.onboarding-actions {
  display: grid;
  gap: 8px;
}

@media (prefers-reduced-motion: reduce) {
  .onboarding-track {
    scroll-snap-type: none;
  }
  .onboarding-dots button::before {
    transition: none;
  }
}
```

## Checklist

- [ ] Every surface can be skipped and the choice is persisted.
- [ ] One idea and one action per step.
- [ ] The product is reachable in one tap from any step.
- [ ] Coach marks anchor to a real element and hide if it is missing.
- [ ] Permission priming precedes the system prompt and offers "بعداً".
- [ ] Progress is visible for multi-step flows.
- [ ] Empty states have exactly one button.
- [ ] No invented numbers or claims.
- [ ] Reduced motion turns the carousel into a static list.
