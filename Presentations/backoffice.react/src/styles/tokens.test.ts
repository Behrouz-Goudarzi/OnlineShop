import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { describe, expect, it } from 'vitest';

/**
 * Step 01 guard: the shared design system is the single source of truth for visual values.
 * These checks fail the build when a component reaches for a raw colour, when a token is
 * referenced but never defined, or when the light and dark themes drift apart.
 */
const read = (relative: string) =>
  readFileSync(fileURLToPath(new URL(relative, import.meta.url)), 'utf8');

const tokens = read('../../../design-system/tokens.css');
const components = read('../../../design-system/components.css');

const declarations = (css: string) =>
  [...css.replace(/\/\*[\s\S]*?\*\//g, '').matchAll(/(--ds-[a-z0-9-]+)\s*:\s*([^;]+);/g)].map(
    (match) => ({ name: match[1], value: match[2].trim() })
  );

const defined = new Set(declarations(tokens).map((declaration) => declaration.name));

/** Component-local tokens: each variant sets these for the shared button rule to consume. */
const componentLocal = new Set([
  '--ds-btn-bg',
  '--ds-btn-fg',
  '--ds-btn-border',
  '--ds-btn-shadow',
  '--ds-btn-shadow-hover'
]);

describe('design tokens', () => {
  it('defines every token the components reference', () => {
    const referenced = new Set(
      [...components.matchAll(/var\((--ds-[a-z0-9-]+)/g)].map((match) => match[1])
    );

    const missing = [...referenced].filter(
      (name) => !defined.has(name) && !componentLocal.has(name)
    );

    expect(missing).toEqual([]);
  });

  it('keeps raw colours out of the design system', () => {
    // A hex or rgb() value in a component means a colour escaped the token layer: it will not
    // follow the theme, and the next palette change silently misses it.
    const raw = [...components.matchAll(/#[0-9a-fA-F]{3,8}\b|rgba?\(/g)].map((match) => match[0]);
    expect(raw).toEqual([]);
  });

  it('orders both ramps from light to dark', () => {
    const lightness = (value: string) => Number(/^oklch\(\s*([\d.]+)/.exec(value)?.[1]);
    const ramp = (prefix: string) =>
      declarations(tokens)
        .filter((declaration) => declaration.name.startsWith(prefix))
        .map((declaration) => lightness(declaration.value));

    for (const prefix of ['--ds-neutral-', '--ds-accent-']) {
      const steps = ramp(prefix);
      expect(steps.length).toBeGreaterThanOrEqual(10);
      expect(steps.every(Number.isFinite)).toBe(true);
      // Steps are numbered light to dark, so lightness must never increase.
      expect(steps).toEqual([...steps].sort((a, b) => b - a));
    }
  });

  it('gives the dark theme the same roles as the light theme', () => {
    // These two are deliberately theme independent (an inner shadow and a modal scrim look the
    // same on either surface), so they are declared once in :root and inherited.
    const shared = new Set(['--ds-color-scrim', '--ds-color-shade']);

    const rolesIn = (block: string) =>
      declarations(block)
        .map((declaration) => declaration.name)
        .filter((name) => name.startsWith('--ds-color-') && !shared.has(name))
        .sort();

    const light = tokens.slice(tokens.indexOf(':root'), tokens.indexOf(":root[data-theme='dark']"));
    const dark = tokens.slice(
      tokens.indexOf(":root[data-theme='dark']"),
      tokens.indexOf('@media (prefers-color-scheme: dark)')
    );

    expect(rolesIn(dark)).toEqual(rolesIn(light));
  });
});
