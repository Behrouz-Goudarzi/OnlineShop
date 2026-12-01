import { describe, expect, it } from 'vitest';
import { nextHiddenState } from './useHideOnScroll';
import { isSwipeDown, isSwipeUp } from './touchGesture';

describe('bottom navigation visibility', () => {
  it('keeps the bar visible at the top and during focused or overlay interactions', () => {
    expect(nextHiddenState(true, 20, 100, 8, false)).toBe(false);
    expect(nextHiddenState(true, 220, 180, 8, true)).toBe(false);
  });

  it('hides on a meaningful downward scroll and reveals on upward scroll', () => {
    expect(nextHiddenState(false, 220, 180, 8, false)).toBe(true);
    expect(nextHiddenState(true, 180, 220, 8, false)).toBe(false);
  });

  it('ignores small scroll jitter', () => {
    expect(nextHiddenState(true, 202, 200, 8, false)).toBe(true);
    expect(nextHiddenState(false, 202, 200, 8, false)).toBe(false);
  });
});

describe('bottom navigation swipe gestures', () => {
  it('opens the More sheet after an upward swipe and closes it after a downward swipe', () => {
    expect(isSwipeUp(160, 120)).toBe(true);
    expect(isSwipeDown(120, 160)).toBe(true);
    expect(isSwipeUp(160, 125)).toBe(false);
    expect(isSwipeDown(120, 155)).toBe(false);
  });
});
