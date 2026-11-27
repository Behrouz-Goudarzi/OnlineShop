/**
 * Sales-booster configuration.
 *
 * Every value here is a local, documented constant: the storefront reads it, the API does
 * not. All three default to "off" so a fresh deployment shows no urgency device until
 * someone deliberately fills one in.
 */

/** One line of social proof. `minutesAgo` keeps the copy honest without timestamps. */
export interface RecentPurchase {
  productName: string;
  minutesAgo: number;
}

/**
 * ISO 8601 end of the current deal, e.g. '2026-12-01T20:00:00+03:30'.
 * `null` hides the countdown entirely.
 */
export const dealEndsAt: string | null = null;

/**
 * Recent purchases shown as a rotating toast.
 * Empty array hides the toast entirely.
 */
export const recentPurchases: RecentPurchase[] = [];

/**
 * Order subtotal (in the store currency) that unlocks free shipping.
 * `null` hides the progress bar entirely.
 */
export const freeShippingThreshold: number | null = null;

export const storefrontConfig = {
  dealEndsAt,
  recentPurchases,
  freeShippingThreshold,
} as const;
