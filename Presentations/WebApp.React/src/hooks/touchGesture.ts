const SWIPE_THRESHOLD = 40;

export function isSwipeUp(startY: number, endY: number): boolean {
  return startY - endY >= SWIPE_THRESHOLD;
}

export function isSwipeDown(startY: number, endY: number): boolean {
  return endY - startY >= SWIPE_THRESHOLD;
}
