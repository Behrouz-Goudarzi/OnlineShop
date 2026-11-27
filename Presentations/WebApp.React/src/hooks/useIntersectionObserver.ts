// skill: scroll-animations
// Observe one element and report visibility. Used for reveal-on-scroll, lazy sections and
// the count-up stats. The observer disconnects on unmount; `once` stops after the first
// intersection so long pages do not keep paying for observers.
import { useEffect, useRef, useState } from 'react';

export interface IntersectionObserverOptions {
  /** Scroll container; defaults to the viewport. */
  root?: Element | null;
  /** Grows or shrinks the trigger box, e.g. '-10% 0px'. */
  rootMargin?: string;
  threshold?: number | number[];
  /** Stop observing after the element first becomes visible. */
  once?: boolean;
  /** Skip observation entirely (e.g. reduced motion or a disabled feature). */
  disabled?: boolean;
}

export interface IntersectionObserverResult<T extends Element> {
  ref: React.RefObject<T | null>;
  isIntersecting: boolean;
  entry: IntersectionObserverEntry | null;
}

export function useIntersectionObserver<T extends Element = HTMLDivElement>(
  options: IntersectionObserverOptions = {},
): IntersectionObserverResult<T> {
  const { root = null, rootMargin = '0px', threshold = 0.15, once = false, disabled = false } = options;
  const thresholdKey = Array.isArray(threshold) ? threshold.join(',') : String(threshold);

  const ref = useRef<T | null>(null);
  const [isIntersecting, setIsIntersecting] = useState(false);
  const [entry, setEntry] = useState<IntersectionObserverEntry | null>(null);

  useEffect(() => {
    const element = ref.current;
    // Without IntersectionObserver (prerender, very old engines) show the content:
    // a hidden section is worse than an unanimated one.
    if (disabled || !element || typeof IntersectionObserver === 'undefined') {
      if (disabled) return;
      setIsIntersecting(true);
      return;
    }

    const observer = new IntersectionObserver(
      (entries) => {
        const next = entries[0];
        if (!next) return;
        setEntry(next);
        setIsIntersecting(next.isIntersecting);
        if (once && next.isIntersecting) observer.disconnect();
      },
      { root, rootMargin, threshold },
    );

    observer.observe(element);
    return () => observer.disconnect();
    // thresholdKey stands in for the array so a new literal does not re-subscribe.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [root, rootMargin, thresholdKey, once, disabled]);

  return { ref, isIntersecting, entry };
}
