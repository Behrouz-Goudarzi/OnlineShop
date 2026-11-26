# Bottom navigation

Group: Navigation · Platforms: mobile web, PWA · Depends on: none

## Purpose

Give a phone user four or five always-reachable destinations without a hamburger
drawer. The bar answers "where am I" and "where can I go" in one glance, and it
stays out of the way while the user reads.

## Rules

1. **Five taps maximum.** Four destinations plus one "More" control. A sixth
   destination never becomes a sixth tab — it moves into the More sheet.
2. **Search is a destination, not a field.** The search tab opens the search
   screen; the bar then *morphs* into the search field (bar slides down, field
   slides up, focus lands in the input). Escape, back, or a swipe down restores
   the bar.
3. **Overflow lives in a sheet.** Extra destinations (offers, compare, orders,
   help, settings) go into a bottom sheet that opens over the page, traps focus,
   closes on Escape and on backdrop tap, and returns focus to the More button.
4. **Hide on scroll down, reveal on scroll up.** Translate the bar out by its own
   height when the user scrolls down more than ~8px; bring it back on any upward
   scroll, at the top of the page, and when the keyboard closes.
5. **Every target is at least 48×48px** with a visible label. Icon-only bars fail
   recognition and fail the touch rule.
6. **Active state is not colour alone.** Use colour plus weight plus a filled
   icon. Announce it with `aria-current="page"`.
7. **Respect the safe area.** `padding-bottom: env(safe-area-inset-bottom)`.
8. **Never animate the bar on every scroll frame.** Throttle with
   `requestAnimationFrame` and keep the transition at 200ms.

## Do / Don't

| Do | Don't |
| --- | --- |
| `خانه · دسته‌ها · جست‌وجو · ذخیره · بیشتر` | Six or seven equal tabs squeezed to 40px each |
| Search opens a dedicated screen, then morphs into an input | A 60px search field permanently stealing bar space |
| More opens a labelled sheet with 48px rows | More opens a desktop-style dropdown menu |
| Bar hides while reading a long product list | Bar covers the last row of content permanently |
| `aria-current="page"` on the active tab | Colour-only active state |

## Copy-ready snippet

```tsx
// skill: bottom-navigation
import { useEffect, useRef, useState } from 'react';
import { NavLink } from 'react-router-dom';

const primary = [
  { to: '/', label: 'خانه', icon: '🏠', end: true },
  { to: '/categories', label: 'دسته‌ها', icon: '🧺' },
  { to: '/search', label: 'جست‌وجو', icon: '🔍' },
  { to: '/wishlist', label: 'ذخیره', icon: '❤️' }
];

function useHideOnScroll() {
  const [hidden, setHidden] = useState(false);
  const last = useRef(0);
  useEffect(() => {
    let frame = 0;
    const onScroll = () => {
      if (frame) return;
      frame = requestAnimationFrame(() => {
        frame = 0;
        const y = window.scrollY;
        if (y < 64) setHidden(false);
        else if (y - last.current > 8) setHidden(true);
        else if (last.current - y > 8) setHidden(false);
        last.current = y;
      });
    };
    window.addEventListener('scroll', onScroll, { passive: true });
    return () => {
      window.removeEventListener('scroll', onScroll);
      if (frame) cancelAnimationFrame(frame);
    };
  }, []);
  return hidden;
}

export function BottomNav({ onMore }: { onMore: () => void }) {
  const hidden = useHideOnScroll();
  return (
    <nav className={`bottom-nav${hidden ? ' is-hidden' : ''}`} aria-label="ناوبری اصلی">
      {primary.map((item) => (
        <NavLink key={item.to} to={item.to} end={item.end} viewTransition>
          <span aria-hidden="true">{item.icon}</span>
          <small>{item.label}</small>
        </NavLink>
      ))}
      <button type="button" onClick={onMore} aria-haspopup="dialog">
        <span aria-hidden="true">⋯</span>
        <small>بیشتر</small>
      </button>
    </nav>
  );
}
```

```css
.bottom-nav {
  position: fixed;
  inset-inline: 0;
  bottom: 0;
  z-index: 40;
  display: grid;
  grid-template-columns: repeat(5, 1fr);
  padding-bottom: env(safe-area-inset-bottom);
  background: var(--surface);
  border-top: 1px solid var(--border);
  transition: transform 200ms ease;
}

.bottom-nav.is-hidden {
  transform: translateY(110%);
}

.bottom-nav a,
.bottom-nav button {
  display: grid;
  place-items: center;
  gap: 2px;
  min-width: 48px;
  min-height: 48px;
  padding: 8px 4px;
  border: 0;
  background: none;
  color: var(--muted);
  font: inherit;
  cursor: pointer;
}

.bottom-nav a[aria-current='page'],
.bottom-nav a.active {
  color: var(--primary);
  font-weight: 700;
}

@media (prefers-reduced-motion: reduce) {
  .bottom-nav {
    transition: none;
  }
}
```

## Checklist

- [ ] Five controls at most, including More.
- [ ] Search is its own destination and morphs into a field.
- [ ] Overflow destinations are in a sheet with 48px rows, focus trap and Escape.
- [ ] Bar hides on scroll down and returns on scroll up or at the top.
- [ ] Every control is at least 48×48px and has a text label.
- [ ] Active state uses colour plus weight plus `aria-current="page"`.
- [ ] `env(safe-area-inset-bottom)` is applied.
- [ ] Reduced motion removes the slide transition.
