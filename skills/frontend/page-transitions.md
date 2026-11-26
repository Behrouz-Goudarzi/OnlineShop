# Page transitions

Group: Motion · Platforms: all (progressive enhancement) · Depends on: none

## Purpose

Eight transitions that explain where the user just went. A transition is
navigation feedback, not decoration: it must finish under 400ms and it must
never delay the content.

## Rules

1. **Use the View Transitions API** (`document.startViewTransition`) and keep a
   plain-navigation fallback. Feature-detect; never assume support.
2. **Match the transition to the relationship.** Deeper = slide from the inline
   end. Same level = fade. Returning = reverse slide.
3. **Name the shared element** with `view-transition-name` when the same object
   appears on both screens (product image, avatar, card).
4. **Duration 200–350ms**, easing `cubic-bezier(0.2, 0, 0, 1)`. Anything longer
   feels like a loading state.
5. **Do not animate the whole document on data changes.** Only on navigation and
   on explicit user actions.
6. **Scroll position resets to the top on a forward navigation**, and is
   restored on back.
7. **`prefers-reduced-motion: reduce` removes the transition entirely** — the
   new page simply appears.
8. **The old page must not be interactive during the transition.** Use the
   `::view-transition` pseudo-elements, not a manual overlay.

## The eight patterns

| Pattern | Use for | Direction / detail |
| --- | --- | --- |
| Slide | Drilling into content | New page from the inline end, 24px, 250ms |
| Fade | Calm, same-level navigation | Opacity 0 → 1, 200ms |
| Zoom | Opening a media viewer | Scale 0.96 → 1 with fade |
| Shared element | Card → product detail | Same `view-transition-name` on both |
| Modal sheet | Quick tasks | Slide up from the bottom, 300ms |
| Flip | Toggle between two related views | `rotateY(90deg)` at the midpoint |
| Circle reveal | Theme change or a dramatic entry | `clip-path: circle()` from the tap point |
| Card stack | Moving through a list of cards | Outgoing card lifts and fades, next rises |

## Do / Don't

| Do | Don't |
| --- | --- |
| `document.startViewTransition(() => navigate())` | Custom overlay that blocks input for 800ms |
| `view-transition-name` on the product image | Two elements with the same name on one screen |
| 250ms slide for a drill-down | 700ms slide with a bounce |
| Reduced motion → instant swap | Reduced motion → slower fade |
| Scroll reset on forward navigation | Scroll position kept when opening a product |
| Fade for sibling tabs | Slide for a tab that is not deeper |

## Copy-ready snippet

```tsx
// skill: page-transitions
import { useCallback } from 'react';
import { useNavigate } from 'react-router-dom';

export function useViewTransitionNavigate() {
  const navigate = useNavigate();
  return useCallback(
    (to: string, options?: { replace?: boolean }) => {
      const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
      const start = (document as Document & { startViewTransition?: (cb: () => void) => unknown }).startViewTransition;
      if (reduce || typeof start !== 'function') {
        navigate(to, options);
        return;
      }
      start.call(document, () => navigate(to, options));
    },
    [navigate]
  );
}
```

```css
/* Slide: drilling into content. */
::view-transition-old(root) {
  animation: slide-out 250ms cubic-bezier(0.2, 0, 0, 1) both;
}

::view-transition-new(root) {
  animation: slide-in 250ms cubic-bezier(0.2, 0, 0, 1) both;
}

@keyframes slide-in {
  from { transform: translateX(-24px); opacity: 0; }
  to { transform: none; opacity: 1; }
}

@keyframes slide-out {
  from { transform: none; opacity: 1; }
  to { transform: translateX(24px); opacity: 0; }
}

/* Shared element: name it on both screens. */
.product-media img {
  view-transition-name: product-hero;
}

/* Modal sheet. */
::view-transition-new(sheet) {
  animation: sheet-up 300ms cubic-bezier(0.2, 0, 0, 1) both;
}

@keyframes sheet-up {
  from { transform: translateY(100%); }
  to { transform: none; }
}

@media (prefers-reduced-motion: reduce) {
  ::view-transition-old(root),
  ::view-transition-new(root),
  ::view-transition-new(sheet) {
    animation: none;
  }
}
```

## Checklist

- [ ] View Transitions API is feature-detected with a plain fallback.
- [ ] Transition matches the navigation relationship (deeper / same level / back).
- [ ] Shared elements use a unique `view-transition-name` on both screens.
- [ ] Duration stays between 200ms and 350ms.
- [ ] Only navigation and explicit actions animate.
- [ ] Scroll resets on forward navigation and restores on back.
- [ ] Reduced motion removes the animation entirely.
- [ ] Input is not blocked by a manual overlay.
