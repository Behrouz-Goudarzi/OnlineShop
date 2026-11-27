// skill: input-fields
// Press-and-hold with optional auto-repeat, used by the weight stepper's +/- buttons.
// Fires once after `delay`, then every `interval` until release. A short drag cancels the
// press so scrolling a page never increments a value, and the click that follows a
// completed long press is swallowed so the value does not jump twice.
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';

export interface LongPressOptions {
  /** Called once when the hold threshold is reached. */
  onLongPress: () => void;
  /** Called on every repeat tick while the pointer stays down. */
  onRepeat?: () => void;
  /** Hold time before the first call, in ms. */
  delay?: number;
  /** Gap between repeat calls once repeating, in ms. */
  interval?: number;
  /** Pointer travel in px that cancels the press (touch scrolling). */
  moveTolerance?: number;
  disabled?: boolean;
}

export interface LongPressHandlers {
  onPointerDown: (event: React.PointerEvent<HTMLElement>) => void;
  onPointerMove: (event: React.PointerEvent<HTMLElement>) => void;
  onPointerUp: (event: React.PointerEvent<HTMLElement>) => void;
  onPointerLeave: (event: React.PointerEvent<HTMLElement>) => void;
  onPointerCancel: (event: React.PointerEvent<HTMLElement>) => void;
  onContextMenu: (event: React.MouseEvent<HTMLElement>) => void;
  onClickCapture: (event: React.MouseEvent<HTMLElement>) => void;
}

export interface LongPressResult {
  handlers: LongPressHandlers;
  /** True while the pointer is down, for pressed styling. */
  isPressing: boolean;
  /** True for the tick after a long press completed. */
  didLongPress: boolean;
}

export function useLongPress(options: LongPressOptions): LongPressResult {
  const { onLongPress, onRepeat, delay = 400, interval = 80, moveTolerance = 10, disabled = false } = options;

  const [isPressing, setIsPressing] = useState(false);
  const [didLongPress, setDidLongPress] = useState(false);

  const timeout = useRef<number | null>(null);
  const repeater = useRef<number | null>(null);
  const origin = useRef<{ x: number; y: number } | null>(null);
  const fired = useRef(false);
  const swallowClick = useRef(false);

  // Keep the latest callbacks without re-creating the timers on every render.
  const callbacks = useRef({ onLongPress, onRepeat });
  callbacks.current = { onLongPress, onRepeat };

  const clearTimers = useCallback(() => {
    if (timeout.current !== null) {
      window.clearTimeout(timeout.current);
      timeout.current = null;
    }
    if (repeater.current !== null) {
      window.clearInterval(repeater.current);
      repeater.current = null;
    }
  }, []);

  const stop = useCallback(() => {
    clearTimers();
    origin.current = null;
    setIsPressing(false);
  }, [clearTimers]);

  useEffect(() => stop, [stop]);

  const onPointerDown = useCallback(
    (event: React.PointerEvent<HTMLElement>) => {
      if (disabled || event.button !== 0) return;
      clearTimers();
      fired.current = false;
      origin.current = { x: event.clientX, y: event.clientY };
      setIsPressing(true);
      setDidLongPress(false);

      // Capture so pointerup lands on this element even if the finger slides off.
      try {
        event.currentTarget.setPointerCapture(event.pointerId);
      } catch {
        /* pointer capture is best effort */
      }

      timeout.current = window.setTimeout(() => {
        fired.current = true;
        swallowClick.current = true;
        setDidLongPress(true);
        callbacks.current.onLongPress();
        if (callbacks.current.onRepeat) {
          repeater.current = window.setInterval(() => callbacks.current.onRepeat?.(), interval);
        }
      }, delay);
    },
    [clearTimers, delay, disabled, interval],
  );

  const onPointerMove = useCallback(
    (event: React.PointerEvent<HTMLElement>) => {
      const start = origin.current;
      if (!start) return;
      const dx = event.clientX - start.x;
      const dy = event.clientY - start.y;
      if (Math.hypot(dx, dy) > moveTolerance) stop();
    },
    [moveTolerance, stop],
  );

  const onPointerUp = useCallback(
    (event: React.PointerEvent<HTMLElement>) => {
      try {
        if (event.currentTarget.hasPointerCapture(event.pointerId)) {
          event.currentTarget.releasePointerCapture(event.pointerId);
        }
      } catch {
        /* pointer capture is best effort */
      }
      stop();
    },
    [stop],
  );

  const onPointerLeave = useCallback(() => stop(), [stop]);
  const onPointerCancel = useCallback(() => stop(), [stop]);

  // A long press on touch should not open the OS context menu.
  const onContextMenu = useCallback((event: React.MouseEvent<HTMLElement>) => {
    if (fired.current) event.preventDefault();
  }, []);

  // Drop the click that the browser fires after a completed long press.
  const onClickCapture = useCallback((event: React.MouseEvent<HTMLElement>) => {
    if (!swallowClick.current) return;
    swallowClick.current = false;
    event.preventDefault();
    event.stopPropagation();
  }, []);

  const handlers = useMemo<LongPressHandlers>(
    () => ({
      onPointerDown,
      onPointerMove,
      onPointerUp,
      onPointerLeave,
      onPointerCancel,
      onContextMenu,
      onClickCapture,
    }),
    [onPointerDown, onPointerMove, onPointerUp, onPointerLeave, onPointerCancel, onContextMenu, onClickCapture],
  );

  return { handlers, isPressing, didLongPress };
}
