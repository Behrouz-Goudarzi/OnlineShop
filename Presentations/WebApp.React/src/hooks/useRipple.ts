// skill: button-system
// Pointer-origin ripple for buttons and icon buttons. The visual comes from the global
// `.ripple` class in styles/utilities.css; this hook only creates, positions and removes
// the span. Skipped entirely under prefers-reduced-motion.
import { useCallback, useEffect, useRef } from 'react';
import { useReducedMotion } from './useReducedMotion';

export interface RippleOptions {
  /** Clip the ripple to the host box. Turn off for hosts that contain menus or tooltips. */
  clip?: boolean;
  /** Ripple diameter as a multiple of the host's longest side. */
  scale?: number;
}

export type RippleTrigger = (event?: { clientX: number; clientY: number }) => void;

export interface RippleResult<T extends HTMLElement> {
  /** Attach to the element that should ripple. */
  ref: React.RefObject<T | null>;
  /** Call from onClick / onPointerDown, passing the pointer event for an origin. */
  trigger: RippleTrigger;
}

export function useRipple<T extends HTMLElement = HTMLButtonElement>(
  options: RippleOptions = {},
): RippleResult<T> {
  const { clip = true, scale = 2.2 } = options;
  const ref = useRef<T | null>(null);
  const spans = useRef(new Set<HTMLSpanElement>());
  const reduced = useReducedMotion();

  useEffect(() => {
    const live = spans.current;
    return () => {
      live.forEach((span) => span.remove());
      live.clear();
    };
  }, []);

  const trigger = useCallback<RippleTrigger>(
    (event) => {
      const host = ref.current;
      if (!host || reduced) return;

      const rect = host.getBoundingClientRect();
      if (rect.width === 0 || rect.height === 0) return;

      // `.ripple` is absolutely positioned, so the host must anchor it.
      const computed = window.getComputedStyle(host);
      if (computed.position === 'static') host.style.position = 'relative';
      if (clip && computed.overflow === 'visible') host.style.overflow = 'hidden';

      const size = Math.max(rect.width, rect.height) * scale;
      const originX = event ? event.clientX - rect.left : rect.width / 2;
      const originY = event ? event.clientY - rect.top : rect.height / 2;

      const span = document.createElement('span');
      span.className = 'ripple';
      span.setAttribute('aria-hidden', 'true');
      span.style.width = `${size}px`;
      span.style.height = `${size}px`;
      span.style.left = `${originX - size / 2}px`;
      span.style.top = `${originY - size / 2}px`;

      const remove = () => {
        span.remove();
        spans.current.delete(span);
      };

      span.addEventListener('animationend', remove, { once: true });
      // Safety net: if animations are disabled at runtime the event never fires.
      window.setTimeout(remove, 800);

      spans.current.add(span);
      host.appendChild(span);
    },
    [clip, reduced, scale],
  );

  return { ref, trigger };
}
