import { useRef, useState, type CSSProperties, type PointerEvent } from 'react';

/** Opens the right drawer only after an inward drag; keyboard activation remains available. */
export function DrawerEdgeHandle({ onOpen }: { onOpen: () => void }) {
  const startX = useRef<number | null>(null);
  const dragged = useRef(false);
  const [dragX, setDragX] = useState(0);

  const onPointerDown = (event: PointerEvent<HTMLButtonElement>) => {
    if (event.pointerType === 'mouse' && event.button !== 0) return;
    startX.current = event.clientX;
    dragged.current = false;
    setDragX(0);
    if (typeof event.currentTarget.setPointerCapture === 'function') {
      event.currentTarget.setPointerCapture(event.pointerId);
    }
  };

  const onPointerMove = (event: PointerEvent<HTMLButtonElement>) => {
    if (startX.current === null) return;
    setDragX(Math.max(0, Math.min(76, startX.current - event.clientX)));
  };

  const onPointerUp = (event: PointerEvent<HTMLButtonElement>) => {
    const start = startX.current;
    startX.current = null;
    setDragX(0);
    if (start !== null && start - event.clientX >= 48) {
      dragged.current = true;
      onOpen();
    }
  };

  return (
    <button
      type="button"
      className="drawer-edge-handle"
      style={{ '--edge-drag-x': `${dragX}px` } as CSSProperties}
      aria-label="کشیدن به چپ برای باز کردن منو"
      aria-haspopup="dialog"
      onPointerDown={onPointerDown}
      onPointerMove={onPointerMove}
      onPointerUp={onPointerUp}
      onPointerCancel={() => { startX.current = null; setDragX(0); }}
      onClick={(event) => { if (event.detail === 0 && !dragged.current) onOpen(); }}
    >
      <span className="drawer-edge-mark" aria-hidden="true" />
    </button>
  );
}
