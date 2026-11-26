# Scroll animations

Group: Motion · Platforms: all (progressive enhancement) · Depends on: none

## Purpose

Eight scroll-linked effects that add depth and guide attention without stealing
control. Every effect must survive a browser without `animation-timeline`, and
every effect must collapse to "no motion" under `prefers-reduced-motion`.

## Rules

1. **Prefer CSS scroll-driven animation.** `animation-timeline: view()` /
   `scroll()` costs no JavaScript and runs off the main thread. Guard it with
   `@supports (animation-timeline: view())`.
2. **Fallback is IntersectionObserver, not a scroll listener.** Toggle a class
   once when the element enters the viewport; never compute transforms per
   scroll event.
3. **Never hijack the scroll.** No scroll locking for decoration, no
   `scroll-behavior: smooth` on the document, no parallax that fights momentum.
4. **Animate `transform` and `opacity` only.** No `top`, `height` or `filter`
   animation on long lists.
5. **One effect per section.** Two stacked effects read as a broken page.
6. **Duration and distance stay small**: 300–600ms, 24–48px, scale 0.96–1.04.
7. **`prefers-reduced-motion: reduce` shows the final state immediately** — never
   a blank element waiting for an animation.
8. **Content is visible without JavaScript.** Start from the finished state and
   add motion, or use `@starting-style`; never ship `opacity: 0` in the base rule
   without a no-JS fallback.

## The eight effects

| Effect | Use for | Technique | Notes |
| --- | --- | --- | --- |
| Zoom-out hero | Landing page | `scale(1.12) → 1` on `scroll()` | Cap at 1.12; text stays legible |
| Blur-in | Guiding attention to one block | `filter: blur(8px) → 0` + fade | Only on small blocks; blur is expensive |
| Scroll snap | Onboarding, story sections | `scroll-snap-type: y mandatory` | Always `proximity` on desktop |
| Stacking cards | Feature lists | `position: sticky; top: 24px` + index offset | 3–5 cards maximum |
| Shrinking header | Long titles on phones | Sticky header, height 96px → 56px | Keep the title, shrink the padding |
| Tilt-in | Galleries | `rotateX(6deg) → 0` with `perspective` | Under 8°, or it looks like a bug |
| Count-up numbers | Stats | `requestAnimationFrame` easing | Respect reduced motion: jump to the value |
| Mask reveal | Portfolio images | `clip-path: inset(0 100% 0 0) → inset(0)` | Direction follows text direction |

## Do / Don't

| Do | Don't |
| --- | --- |
| `@supports (animation-timeline: view())` guard | Scroll-driven animation as the only path |
| One `IntersectionObserver` per section | `window.addEventListener('scroll')` doing layout maths |
| `transform` + `opacity` | Animating `height`, `top`, `margin` |
| Final state visible with reduced motion | Element stuck at `opacity: 0` |
| Sticky stacking cards with 24px offset | 12 cards stacked on top of each other |
| Snap `proximity` on desktop | `mandatory` snap that traps a mouse wheel |

## Copy-ready snippet

```css
/* skill: scroll-animations */

/* 1. Zoom-out hero - CSS only where supported. */
.hero-zoom img {
  animation: hero-zoom linear both;
  animation-timeline: scroll(root);
  animation-range: 0 60vh;
}

@keyframes hero-zoom {
  from { transform: scale(1.12); }
  to { transform: scale(1); }
}

/* 2. Blur-in for a single attention block. */
.blur-in {
  animation: blur-in linear both;
  animation-timeline: view();
  animation-range: entry 10% cover 30%;
}

@keyframes blur-in {
  from { opacity: 0; filter: blur(8px); transform: translateY(24px); }
  to { opacity: 1; filter: blur(0); transform: none; }
}

/* 3. Stacking cards. */
.stack { display: grid; gap: 24px; }
.stack > article {
  position: sticky;
  top: calc(24px + var(--i) * 16px);
  border-radius: 20px;
  background: var(--surface);
}

/* 4. Tilt-in gallery item. */
.tilt-in {
  transform: perspective(800px) rotateX(6deg);
  transition: transform 400ms ease;
}
.tilt-in.is-visible { transform: none; }

/* 5. Mask reveal. */
.mask-reveal {
  clip-path: inset(0 100% 0 0);
  transition: clip-path 600ms ease;
}
.mask-reveal.is-visible { clip-path: inset(0); }

/* 6. Reduced motion: everything lands on its final state. */
@media (prefers-reduced-motion: reduce) {
  .hero-zoom img,
  .blur-in {
    animation: none;
  }
  .tilt-in,
  .mask-reveal {
    transform: none;
    clip-path: none;
    transition: none;
  }
}
```

```tsx
// Fallback for browsers without animation-timeline.
import { useEffect, useRef, useState } from 'react';

export function useInView<T extends HTMLElement>(threshold = 0.2) {
  const ref = useRef<T | null>(null);
  const [visible, setVisible] = useState(false);

  useEffect(() => {
    const node = ref.current;
    if (!node) return;
    if (typeof IntersectionObserver === 'undefined') {
      setVisible(true);
      return;
    }
    const observer = new IntersectionObserver(
      ([entry]) => {
        if (entry?.isIntersecting) {
          setVisible(true);
          observer.disconnect();
        }
      },
      { threshold }
    );
    observer.observe(node);
    return () => observer.disconnect();
  }, [threshold]);

  return { ref, visible };
}

// Count-up that respects reduced motion.
export function useCountUp(target: number, duration = 900) {
  const [value, setValue] = useState(target);
  useEffect(() => {
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
      setValue(target);
      return;
    }
    let frame = 0;
    const start = performance.now();
    const tick = (now: number) => {
      const progress = Math.min(1, (now - start) / duration);
      setValue(Math.round(target * (1 - Math.pow(1 - progress, 3))));
      if (progress < 1) frame = requestAnimationFrame(tick);
    };
    frame = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(frame);
  }, [target, duration]);
  return value;
}
```

## Checklist

- [ ] CSS scroll-driven animation is guarded by `@supports`.
- [ ] Fallback uses IntersectionObserver, not a scroll listener.
- [ ] Only `transform`, `opacity`, `filter` and `clip-path` are animated.
- [ ] One effect per section.
- [ ] Distances stay within 24–48px and scale within 0.96–1.04.
- [ ] Reduced motion shows the final state with no transition.
- [ ] Content is readable with JavaScript disabled.
- [ ] No document scroll hijacking or scroll locking.
