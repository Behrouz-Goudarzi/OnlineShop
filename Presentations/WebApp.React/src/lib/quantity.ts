/** Weight and count helpers shared by the product page, the cart and the order summary. */

export type WeightUnit = 'gram' | 'kilogram';

export interface QuantityPolicy {
  byWeight?: boolean;
  minimumQuantity: number;
  step: number;
  maximumQuantity: number;
  discountTiers?: { minimumQuantity: number; percent: number }[] | null;
}

export const gramsPerKilogram = 1000;

export function isLowStock(stock: number | null | undefined, minimum = 1): stock is number {
  return typeof stock === 'number' && stock >= minimum && stock < minimum * 6;
}

const numberFormatter = new Intl.NumberFormat('fa-IR', { maximumFractionDigits: 3 });

export function formatNumber(value: number): string {
  return numberFormatter.format(value);
}

/**
 * 750 → «۷۵۰ گرم» و 1500 → «۱٫۵ کیلوگرم».
 * Mirrors WeightFormatter on the Blazor storefront so both front ends read the same.
 */
export function formatQuantity(
  quantity: number,
  policy: QuantityPolicy | null | undefined,
  unitTitle?: string | null
): string {
  if (policy?.byWeight) {
    return quantity >= gramsPerKilogram
      ? `${formatNumber(quantity / gramsPerKilogram)} کیلوگرم`
      : `${formatNumber(quantity)} گرم`;
  }

  return `${formatNumber(quantity)} ${unitTitle?.trim() || 'عدد'}`;
}

/**
 * The amount actually charged for the smallest order the admin allows.
 * Weighted products are priced per kilogram, so the minimum is converted from grams;
 * piece products are charged per unit. A missing or non-positive minimum counts as one.
 */
export function minimumOrderAmount(price: number, policy: QuantityPolicy | null | undefined): number {
  const minimum = policy?.minimumQuantity && policy.minimumQuantity > 0 ? policy.minimumQuantity : 1;
  return policy?.byWeight ? Math.round((price * minimum) / gramsPerKilogram) : price * minimum;
}

export function toGrams(amount: number, unit: WeightUnit): number {
  return Math.round(unit === 'kilogram' ? amount * gramsPerKilogram : amount);
}

export function fromGrams(grams: number, unit: WeightUnit): number {
  return unit === 'kilogram' ? grams / gramsPerKilogram : grams;
}

/** Clamps to the policy and snaps onto the increment configured in the admin. */
export function snapQuantity(quantity: number, policy: QuantityPolicy): number {
  const min = Math.max(1, Math.round(policy.minimumQuantity));
  const step = Math.max(1, Math.round(policy.step));
  const max = Math.max(min, Math.round(policy.maximumQuantity));
  const clamped = Math.min(max, Math.max(min, Math.round(quantity)));
  const steps = Math.round((clamped - min) / step);
  return Math.min(max, min + steps * step);
}

/** Plain digits for a number input: 1.5 stays 1.5, 1.500 becomes 1.5. */
export function toInputValue(amount: number): string {
  return String(Number(amount.toFixed(3)));
}

const persianDigits = '۰۱۲۳۴۵۶۷۸۹';
const arabicDigits = '٠١٢٣٤٥٦٧٨٩';

/** Accepts Persian and Arabic digits and the Persian decimal separator, so «۱٫۵» reads as 1.5. */
export function parseQuantityInput(raw: string): number | null {
  const normalized = raw
    .replace(/[۰-۹]/g, (digit) => String(persianDigits.indexOf(digit)))
    .replace(/[٠-٩]/g, (digit) => String(arabicDigits.indexOf(digit)))
    .replace(/[٫،,]/g, '.')
    .trim();
  const parsed = Number(normalized);
  return Number.isFinite(parsed) && parsed > 0 ? parsed : null;
}
