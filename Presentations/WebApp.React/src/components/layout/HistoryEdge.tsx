// skill: back-forward-drag
// Back sits on the physical left edge and Forward on the physical right edge, whatever the
// writing direction. The handle is a thin rail glued to the viewport edge. Pulling it inward
// slides a preview card out from behind the rail, never further than the card's own width, and
// releasing past the threshold navigates. The card only appears while dragging; a quick tap
// navigates and Escape cancels.
import {
  useCallback,
  useEffect,
  useRef,
  useState,
  type CSSProperties,
  type PointerEvent as ReactPointerEvent
} from 'react';
import { cn } from '../../lib/cn';
import { Icon } from '../../icons/Icon';
import { useHistoryTrail, type TrailEntry } from '../../state/HistoryTrailProvider';

const MOVE_TOLERANCE = 5;
/** The card is exactly this wide; the drag can never pull more of it into the page. */
const CARD_WIDTH = 256;
/** How far the card must be pulled out before a release navigates. */
const ARM_DISTANCE = 120;
/** Must match the settle transition in navigation.css. */
const SETTLE_MS = 460;

interface EdgeButtonProps {
  direction: 'back' | 'forward';
  target: TrailEntry;
  onGo: () => void;
}

function EdgeButton({ direction, target, onGo }: EdgeButtonProps) {
  const settleTimer = useRef<number | undefined>(undefined);
  const origin = useRef({ x: 0, y: 0 });
  /** True once the pointer has been pulled inward; a plain tap never sets it. */
  const dragging = useRef(false);

  const [preview, setPreview] = useState(false);
  const [armed, setArmed] = useState(false);
  const [travel, setTravel] = useState(0);
  const [isDragging, setIsDragging] = useState(false);
  const [settling, setSettling] = useState(false);

  const stopTimers = useCallback(() => {
    window.clearTimeout(settleTimer.current);
  }, []);

  /** Abandon the gesture without animating, e.g. when the pointer is cancelled. */
  const reset = useCallback(() => {
    window.clearTimeout(settleTimer.current);
    dragging.current = false;
    setIsDragging(false);
    setArmed(false);
    setPreview(false);
    setSettling(false);
    setTravel(0);
  }, []);

  /** Release the card so the transition slides it back behind the edge. */
  const settle = useCallback(() => {
    dragging.current = false;
    setIsDragging(false);
    setArmed(false);
    setSettling(true);
    setTravel(0);
    window.clearTimeout(settleTimer.current);
    // The card stays mounted for the ride back so it slides behind the edge instead of
    // vanishing the moment the pointer lifts.
    settleTimer.current = window.setTimeout(() => {
      setSettling(false);
      setPreview(false);
    }, SETTLE_MS);
  }, []);

  useEffect(() => stopTimers, [stopTimers]);

  useEffect(() => {
    if (!preview) return;
    function onKey(event: KeyboardEvent) {
      if (event.key === 'Escape') settle();
    }
    document.addEventListener('keydown', onKey);
    return () => document.removeEventListener('keydown', onKey);
  }, [preview, settle]);

  /** Back sits on the left, so inward is positive x; forward mirrors it. */
  function inwardOf(clientX: number) {
    return direction === 'back' ? clientX - origin.current.x : origin.current.x - clientX;
  }

  function onPointerDown(event: ReactPointerEvent<HTMLButtonElement>) {
    origin.current = { x: event.clientX, y: event.clientY };
    dragging.current = false;
    // A new gesture must not be cut short by the tail of the previous snap back.
    window.clearTimeout(settleTimer.current);
    setSettling(false);
    event.currentTarget.setPointerCapture(event.pointerId);
  }

  function onPointerMove(event: ReactPointerEvent<HTMLButtonElement>) {
    const inward = inwardOf(event.clientX);

    if (!dragging.current) {
      const moved = Math.hypot(event.clientX - origin.current.x, event.clientY - origin.current.y);
      if (moved <= MOVE_TOLERANCE) return;
      // A pull inward starts the slide immediately; anything else is not a drag.
      if (inward <= MOVE_TOLERANCE) {
        reset();
        return;
      }
      dragging.current = true;
      setIsDragging(true);
      setPreview(true);
    }

    // The card can never be pulled further into the page than its own width.
    const travel = Math.min(Math.max(inward, 0), CARD_WIDTH);
    setTravel(travel);
    setArmed(travel >= ARM_DISTANCE);
  }

  function onPointerUp(event: ReactPointerEvent<HTMLButtonElement>) {
    if (!dragging.current) {
      // A plain tap still navigates; the card only appears while dragging.
      onGo();
      return;
    }

    const inward = Math.min(Math.max(inwardOf(event.clientX), 0), CARD_WIDTH);
    const shouldGo = inward >= ARM_DISTANCE;
    settle();
    if (shouldGo) onGo();
  }

  const label = direction === 'back' ? 'بازگشت' : 'جلو';

  return (
    <div
      className={cn(
        'history-edge',
        direction === 'back' ? 'is-back' : 'is-forward',
        isDragging && 'is-dragging',
        settling && 'is-settling',
        armed && 'is-armed'
      )}
      style={{ '--edge-travel': `${travel}px` } as CSSProperties}
    >
      <button
        type="button"
        aria-label={`${label} به ${target.title}`}
        title={`${label} به ${target.title}`}
        onPointerDown={onPointerDown}
        onPointerMove={onPointerMove}
        onPointerUp={onPointerUp}
        onPointerCancel={reset}
        // Pointer activation is handled above; this covers Enter and Space.
        onClick={(event) => {
          if (event.detail === 0) onGo();
        }}
        className="history-edge-button"
      >
        <span className="history-edge-mark" aria-hidden="true" />
      </button>

      {preview ? (
        <div
          role="status"
          className={cn('history-edge-preview glass-dense', armed && 'is-armed')}
        >
          <div className="history-edge-preview-head">
            <span className="history-edge-preview-icon" aria-hidden="true">
              <Icon name={direction === 'back' ? 'Back' : 'Forward'} size={16} />
            </span>
            <p className="history-edge-preview-title">{target.title}</p>
          </div>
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
      {back ? (
        <div className="history-edge-dock is-back">
          <EdgeButton direction="back" target={back} onGo={goBack} />
        </div>
      ) : null}
      {forward ? (
        <div className="history-edge-dock is-forward">
          <EdgeButton direction="forward" target={forward} onGo={goForward} />
        </div>
      ) : null}
    </>
  );
}
