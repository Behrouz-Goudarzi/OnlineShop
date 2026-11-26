// skill: bottom-navigation
// Hide the bar on scroll down, reveal on scroll up or at the top. One rAF-throttled
// listener, no per-frame layout work.
import { useEffect, useRef, useState } from 'react';

export function useHideOnScroll(threshold = 8) {
  const [hidden, setHidden] = useState(false);
  const last = useRef(0);

  useEffect(() => {
    let frame = 0;

    const onScroll = () => {
      if (frame) return;
      frame = requestAnimationFrame(() => {
        frame = 0;
        const y = window.scrollY;
        if (y < 64) {
          setHidden(false);
        } else if (y - last.current > threshold) {
          setHidden(true);
        } else if (last.current - y > threshold) {
          setHidden(false);
        }
        last.current = y;
      });
    };

    window.addEventListener('scroll', onScroll, { passive: true });
    return () => {
      window.removeEventListener('scroll', onScroll);
      if (frame) cancelAnimationFrame(frame);
    };
  }, [threshold]);

  return hidden;
}
