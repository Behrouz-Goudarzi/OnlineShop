export interface OrderDraftLine {
  productId: string;
  name: string;
  unitTitle: string;
  quantity: number;
  minimum: number;
  increment: number;
  price: number;
}

/**
 * Mirrors the quantity rules enforced by CreateOrderHandler: whole numbers, at least
 * the product minimum, and aligned to the product increment from that minimum.
 */
export function quantityError(quantity: number, minimum: number, increment: number): string | null {
  if (!Number.isFinite(quantity) || quantity <= 0) return 'مقدار باید بزرگ‌تر از صفر باشد.';
  if (!Number.isInteger(quantity)) return 'مقدار باید عدد صحیح باشد؛ گرم یا تعداد کامل.';
  if (minimum > 0 && quantity < minimum) return `حداقل مقدار سفارش ${minimum} است.`;
  if (increment > 0 && minimum > 0 && (quantity - minimum) % increment !== 0) {
    return `مقدار باید از حداقل ${minimum} با گام ${increment} افزایش یابد.`;
  }
  return null;
}

export function orderDraftTotal(lines: readonly OrderDraftLine[]): number {
  return lines.reduce((total, line) => total + line.price * line.quantity, 0);
}

/** A key that stays stable for one attempt, so a retry cannot create a second order. */
export function newIdempotencyKey(): string {
  const cryptoApi = globalThis.crypto;
  if (cryptoApi && typeof cryptoApi.randomUUID === 'function') return cryptoApi.randomUUID();
  return `bo-${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 10)}`;
}
