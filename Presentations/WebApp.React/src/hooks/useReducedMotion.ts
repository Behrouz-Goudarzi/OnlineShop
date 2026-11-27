// skill: reduced-motion
// Single source of truth for "may we animate?". Components use it to skip JS-driven
// motion (ripples, count-ups, auto-advancing carousels); CSS keeps its own media query.
import { useMediaQuery } from './useMediaQuery';

export const REDUCED_MOTION_QUERY = '(prefers-reduced-motion: reduce)';

export function useReducedMotion(): boolean {
  return useMediaQuery(REDUCED_MOTION_QUERY);
}
