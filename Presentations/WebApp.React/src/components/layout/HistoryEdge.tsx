// skill: back-forward-drag
// Back sits on the physical left edge and Forward on the physical right edge, whatever the
// writing direction. The idle mark is a vertical line. A quick tap navigates; a long press
// reveals a preview attached to the button, and releasing the drag inside the page goes there.
import { useCallback, useEffect, useRef, useState, type PointerEvent as ReactPointerEvent } from 'react';
import { cn } from '../../lib/cn';
import { useHistoryTrail, type TrailEntry } from '../../state/HistoryTrailProvider';

const LONG_PRESS_MS = 250;
const MOVE_TOLERANCE = 6;
/** How far the pointer must travel inward before a release counts as a drop. */
const ARM_DISTANCE = 70;

interface EdgeButtonProps {
  direction: 'back' | 'forward';
  target: TrailEntry | null;
  onGo: () => void;
}

function EdgeButton({ direction, target, onGo }: EdgeButtonProps) {
  const timer = useRef<number | undefined>(undefined);
  const origin = useRef({ x: 0, y: 0 });
  /** True once the long press fired; a plain tap never sets it. */
  const dragging = useRef(false);
  const [preview, setPreview] = useState(false);
  const [armed, setArmed] = useState(false);

  const cancel = useCallback(() => {
    window.clearTimeout(timer.current);
    dragging.current = false;
    setArmed(false);
    setPreview(false);
  }, []);

  useEffect(() => cancel, [cancel]);

  useEffect(() => {
    if (!preview) return;
    function onKey(event: KeyboardEvent) {
      if (event.key === 'Escape') cancel();
    }
    document.addEventListener('keydown', onKey);
    return () => document.removeEventListener('keydown', onKey);
  }, [preview, cancel]);

  function onPointerDown(event: ReactPointerEvent<HTMLButtonElement>) {
    if (!target) return;
    origin.current = { x: event.clientX, y: event.clientY };
    dragging.current = false;
    event.currentTarget.setPointerCapture(event.pointerId);
    timer.current = window.setTimeout(() => {
      dragging.current = true;
      setPreview(true);
    }, LONG_PRESS_MS);
  }

  function onPointerMove(event: ReactPointerEvent<HTMLButtonElement>) {
    if (!dragging.current) {
      const moved = Math.hypot(event.clientX - origin.current.x, event.clientY - origin.current.y);
      if (moved > MOVE_TOLERANCE) cancel();
      return;
    }
    // Back sits on the left, so inward is positive x; forward mirrors it.
    const inward = direction === 'back' ? event.clientX - origin.current.x : origin.current.x - event.clientX;
    if (inward < MOVE_TOLERANCE) {
      // Returning to the origin before release clears the preview and cancels the drop.
      setArmed(false);
      setPreview(false);
      return;
    }
    setArmed(inward >= ARM_DISTANCE);
    setPreview(true);
  }

  function onPointerUp(event: ReactPointerEvent<HTMLButtonElement>) {
    if (!dragging.current) {
      window.clearTimeout(timer.current);
      onGo();
      return;
    }
    const inward = direction === 'back' ? event.clientX - origin.current.x : origin.current.x - event.clientX;
    const inside = document.elementFromPoint(event.clientX, event.clientY)?.closest('[data-history-drop]');
    const shouldGo = inward >= ARM_DISTANCE && inside !== null && inside !== undefined;
    cancel();
    if (shouldGo) onGo();
  }

  const label = direction === 'back' ? 'بازگشت' : 'جلو';
  const disabledHint = direction === 'back' ? 'مسیری برای بازگشت نیست' : 'مسیری برای جلو رفتن نیست';

  return (
    <div className={cn('history-edge', direction === 'back' ? 'is-back' : 'is-forward')}>
      <button
        type="button"
        aria-label={label}
        title={target ? `${label} به ${target.title}` : disabledHint}
        disabled={!target}
        onPointerDown={onPointerDown}
        onPointerMove={onPointerMove}
        onPointerUp={onPointerUp}
        onPointerCancel={cancel}
        className={cn(
          'glass history-edge-button grid h-12 w-12 touch-none place-items-center rounded-control text-ink',
          'transition-transform duration-150 motion-reduce:transition-none active:scale-95',
          'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary focus-visible:ring-offset-2 focus-visible:ring-offset-bg',
          'disabled:cursor-not-allowed disabled:opacity-45'
        )}
      >
        <span className="history-edge-mark" aria-hidden="true" />
      </button>

      {preview && target ? (
        <div
          role="status"
          className={cn('history-edge-preview glass-dense pointer-events-none', armed && 'is-armed')}
        >
          <p className="history-edge-preview-title">{target.title}</p>
          <p className="history-edge-preview-text">{target.description}</p>
          <p className="history-edge-preview-hint">{armed ? 'رها کنید تا باز شود' : 'بیشتر بکشید'}</p>
        </div>
      ) : null}
    </div>
  );
}

export function HistoryEdge() {
  const { back, forward, goBack, goForward } = useHistoryTrail();

  if (!back && !forward) return null;

  return (
    <>
      <div className="pointer-events-none fixed left-3 top-1/2 z-40 hidden -translate-y-1/2 md:block">
        <div className="pointer-events-auto">
          <EdgeButton direction="back" target={back} onGo={goBack} />
        </div>
      </div>
      <div className="pointer-events-none fixed right-3 top-1/2 z-40 hidden -translate-y-1/2 md:block">
        <div className="pointer-events-auto">
          <EdgeButton direction="forward" target={forward} onGo={goForward} />
        </div>
      </div>
    </>
  );
}
