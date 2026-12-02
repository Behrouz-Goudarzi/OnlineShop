import { useRef, type PointerEvent } from 'react';

/** Opens the right drawer only after an inward drag; keyboard activation remains available. */
export function DrawerEdgeHandle({ onOpen }: { onOpen: () => void }) {
  const startX = useRef<number | null>(null);
  const dragged = useRef(false);

  const onPointerDown = (event: PointerEvent<HTMLButtonElement>) => {
    if (event.pointerType === 'mouse' && event.button !== 0) return;
    startX.current = event.clientX;
    dragged.current = false;
    if (typeof event.currentTarget.setPointerCapture === 'function') {
      event.currentTarget.setPointerCapture(event.pointerId);
    }
  };

  const onPointerUp = (event: PointerEvent<HTMLButtonElement>) => {
    const start = startX.current;
    startX.current = null;
    if (start !== null && start - event.clientX >= 48) {
      dragged.current = true;
      onOpen();
    }
  };

  return (
    <button
      type="button"
      className="drawer-edge-handle"
      aria-label="کشیدن به چپ برای باز کردن منو"
      aria-haspopup="dialog"
      onPointerDown={onPointerDown}
      onPointerUp={onPointerUp}
      onPointerCancel={() => { startX.current = null; }}
      onClick={(event) => { if (event.detail === 0 && !dragged.current) onOpen(); }}
    >
      <span className="drawer-edge-mark" aria-hidden="true" />
    </button>
  );
}
