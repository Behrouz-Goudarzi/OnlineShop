import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';

const galleryCss = readFileSync('src/components/shop/ImageGallery.module.css', 'utf8');
const storiesCss = readFileSync('src/styles/stories.css', 'utf8');
const weightCss = readFileSync('src/components/shop/WeightSelector.module.css', 'utf8');

describe('touch gallery and story rails', () => {
  it('keeps gallery sizing stable and supports vertical page scroll with pinch zoom', () => {
    expect(galleryCss).toContain('aspect-ratio: 4 / 3');
    expect(galleryCss).toContain('aspect-ratio: 1 / 1');
    expect(galleryCss).toContain('touch-action: pan-y pinch-zoom');
    expect(galleryCss).toContain('object-fit: cover');
  });

  it('uses centered snapping and touch-sized indicators, with arrows limited to precise pointers', () => {
    expect(galleryCss).toMatch(/\.dot\s*\{[^}]*width:\s*44px/s);
    expect(galleryCss).toContain('@media (hover: none), (pointer: coarse)');
    expect(storiesCss).toContain('scroll-snap-type: x mandatory');
    expect(storiesCss).toContain('scroll-snap-align: center');
  });
});

describe('mobile weight controls', () => {
  it('keeps the gram/kilogram choice and stepper usable by touch', () => {
    expect(weightCss).toMatch(/\.unitChoice\s*\{[^}]*min-height:\s*48px/s);
    expect(weightCss).toMatch(/\.stepButton\s*\{[^}]*width:\s*48px[^}]*height:\s*48px/s);
  });
});
