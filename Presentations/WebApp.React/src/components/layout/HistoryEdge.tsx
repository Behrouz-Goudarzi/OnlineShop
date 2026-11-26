import { useRef, useState, type PointerEvent as ReactPointerEvent } from 'react';
import { useHistoryTrail } from '../../state/HistoryTrailProvider';

const THRESHOLD = 70;
const LIMIT = 150;

/**
 * A thin line on the left edge of the page. Pull it left to peek at the screen the
 * shopper came from, or right to peek at the screen they returned from; release past
 * the threshold to go there. With no history in either direction the line is absent.
 */
export function HistoryEdge() {
  const { back, forward, goBack, goForward } = useHistoryTrail();
  const [dx, setDx] = useState(0);
  const startRef = useRef<number | null>(null);

  if (!back && !forward) return null;

  // Pulling left peeks at the screen you came from; pulling right peeks at the one you returned from.
  const target = dx < 0 ? back : dx > 0 ? forward : null;
  const armed = Math.abs(dx) >= THRESHOLD && Boolean(target);

  function onPointerDown(event: ReactPointerEvent<HTMLButtonElement>) {
    startRef.current = event.clientX;
    event.currentTarget.setPointerCapture(event.pointerId);
  }

  function onPointerMove(event: ReactPointerEvent<HTMLButtonElement>) {
    if (startRef.current === null) return;
    const next = Math.max(-LIMIT, Math.min(LIMIT, event.clientX - startRef.current));
    setDx(next);
  }

  function onPointerUp(event: ReactPointerEvent<HTMLButtonElement>) {
    if (startRef.current === null) return;
    const travelled = Math.max(-LIMIT, Math.min(LIMIT, event.clientX - startRef.current));
    startRef.current = null;
    setDx(0);
    if (event.currentTarget.hasPointerCapture(event.pointerId)) {
      event.currentTarget.releasePointerCapture(event.pointerId);
    }
    if (travelled <= -THRESHOLD && back) goBack();
    else if (travelled >= THRESHOLD && forward) goForward();
  }

  function cancel() {
    startRef.current = null;
    setDx(0);
  }

  return (
    <div className={`history-edge${dx !== 0 ? ' is-dragging' : ''}`}>
      {target ? (
        <div className={`history-peek${armed ? ' is-armed' : ''}`}>
          <span className="history-peek-icon" aria-hidden="true">{target.icon}</span>
          <span className="history-peek-body">
            <small>{dx < 0 ? 'صفحهٔ قبل' : 'برگشت از'}</small>
            <strong>{target.title}</strong>
          </span>
        </div>
      ) : null}
      <button
        type="button"
        className={`history-edge-handle${armed ? ' is-armed' : ''}`}
        style={{ transform: `translate(${Math.max(0, dx)}px, -50%)` }}
        onPointerDown={onPointerDown}
        onPointerMove={onPointerMove}
        onPointerUp={onPointerUp}
        onPointerCancel={cancel}
        aria-label="کشیدن برای دیدن صفحهٔ قبلی یا بعدی"
        title={back ? `برگشت به ${back.title}` : forward ? `رفتن به ${forward.title}` : undefined}
      >
        <span aria-hidden="true" />
      </button>
    </div>
  );
}
