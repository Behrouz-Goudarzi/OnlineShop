// skill: icon-system
// 24px grid, 1.5–2px stroke, currentColor. Decorative by default; a name belongs to the
// control around it, or to the `label` prop when the glyph is the only content.
import type { LucideProps } from 'lucide-react';
import * as icons from './index';

export type IconName = keyof typeof icons;

/**
 * Older admin content stored an emoji in the icon field (for example `🌾|title|text`).
 * This maps those values onto the icon set so the page never renders a stray emoji.
 */
const legacyIcons: Record<string, IconName> = {
  '🌾': 'Wheat',
  '🌿': 'Leaf',
  '🥜': 'Nut',
  '🌰': 'Nut',
  '🌶️': 'Flame',
  '🍲': 'Recipes',
  '🧺': 'Basket',
  '🛍️': 'Shop',
  '🏷️': 'Tag',
  '❤️': 'Heart',
  '⚖️': 'Compare',
  '✉️': 'Mail',
  '📞': 'Phone',
  '📦': 'Box',
  '🛒': 'Cart',
  '🚚': 'Truck',
  '🔎': 'Search',
  '🔍': 'Search',
  '🔒': 'Lock',
  '✅': 'Success',
  '💬': 'MessageCircle',
  '📷': 'Camera',
  '📍': 'MapPin',
  '👤': 'Account',
  '🏠': 'Home',
  '•': 'Dot'
};

/** Accepts an icon name or a legacy emoji and always returns a renderable icon name. */
export function resolveIcon(value?: string | null): IconName {
  if (!value) return 'Sparkles';
  if (value in icons) return value as IconName;
  return legacyIcons[value] ?? 'Sparkles';
}

interface IconProps extends Omit<LucideProps, 'ref' | 'name'> {
  name: IconName;
  size?: 16 | 20 | 24;
  strokeWidth?: number;
  label?: string;
}

export function Icon({ name, size = 24, strokeWidth, label, ...rest }: IconProps) {
  const Glyph = icons[name];
  return (
    <Glyph
      width={size}
      height={size}
      strokeWidth={strokeWidth ?? (size === 16 ? 2 : 1.75)}
      aria-hidden={label ? undefined : true}
      aria-label={label}
      role={label ? 'img' : undefined}
      focusable="false"
      {...rest}
    />
  );
}
