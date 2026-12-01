// skill: bottom-navigation
// Hide the bar on scroll down, reveal on scroll up or at the top. One rAF-throttled
// listener, no per-frame layout work.
import { useEffect, useRef, useState } from 'react';

export function nextHiddenState(current: boolean, y: number, lastY: number, threshold: number, keepVisible: boolean) {
  if (keepVisible || y < 64) return false;
  if (y - lastY > threshold) return true;
  if (lastY - y > threshold) return false;
  return current;
}

export function useHideOnScroll(threshold = 8) {
  const [hidden, setHidden] = useState(false);
  const last = useRef(0);

  useEffect(() => {
    let frame = 0;

    const shouldStayVisible = () => {
      const active = document.activeElement;
      const editing = active instanceof HTMLElement && active.matches('input, textarea, select, [contenteditable="true"]');
      const overlay = Boolean(document.querySelector('[role="dialog"][aria-modal="true"], .story-viewer'));
      const viewport = window.visualViewport;
      const keyboard = Boolean(viewport && viewport.height < window.innerHeight * 0.75);
      return editing || overlay || keyboard;
    };

    const revealForInteraction = () => {
      if (shouldStayVisible()) setHidden(false);
    };

    const onScroll = () => {
      if (frame) return;
      frame = requestAnimationFrame(() => {
        frame = 0;
        const y = window.scrollY;
        setHidden((current) => nextHiddenState(current, y, last.current, threshold, shouldStayVisible()));
        last.current = y;
      });
    };

    window.addEventListener('scroll', onScroll, { passive: true });
    document.addEventListener('focusin', revealForInteraction);
    window.visualViewport?.addEventListener('resize', revealForInteraction);
    return () => {
      window.removeEventListener('scroll', onScroll);
      document.removeEventListener('focusin', revealForInteraction);
      window.visualViewport?.removeEventListener('resize', revealForInteraction);
      if (frame) cancelAnimationFrame(frame);
    };
  }, [threshold]);

  return hidden;
}
