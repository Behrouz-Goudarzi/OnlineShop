export type OrderStatusTone = 'neutral' | 'info' | 'success' | 'warning' | 'danger';

const labels: Record<string, string> = {
  Draft: 'پیش‌نویس',
  PendingPayment: 'در انتظار پرداخت',
  Processing: 'در حال پردازش',
  PartiallyShipped: 'ارسال جزئی',
  Shipped: 'ارسال‌شده',
  Delivered: 'تحویل‌شده',
  DeliveryFailed: 'تحویل ناموفق',
  Cancelled: 'لغو‌شده',
  Paid: 'پرداخت‌شده',
  Expired: 'منقضی',
  Canceled: 'لغو‌شده',
  Refunded: 'بازگشت وجه'
};

/**
 * Mirrors OrderStatusMachine in Services/Orders/Orders/Domain/Orders/OrderStatusMachine.cs.
 * The API rejects anything else with `order.invalid_transition`, so the UI only offers these.
 * `Cancelled` is kept as a legacy spelling; the server stores it as `Canceled`.
 */
const transitions: Record<string, readonly string[]> = {
  Draft: ['Canceled'],
  PendingPayment: ['Paid', 'Expired', 'Canceled'],
  Paid: ['Processing', 'Canceled', 'Refunded'],
  Processing: ['Shipped', 'PartiallyShipped', 'Canceled', 'Refunded'],
  PartiallyShipped: ['Shipped', 'Delivered', 'Canceled', 'Refunded'],
  Shipped: ['Delivered', 'DeliveryFailed', 'Refunded'],
  DeliveryFailed: ['Shipped', 'Canceled', 'Refunded'],
  Delivered: ['Refunded']
};

const tones: Record<string, OrderStatusTone> = {
  Draft: 'neutral',
  PendingPayment: 'warning',
  Paid: 'info',
  Processing: 'info',
  PartiallyShipped: 'info',
  Shipped: 'info',
  Delivered: 'success',
  DeliveryFailed: 'warning',
  Cancelled: 'danger',
  Canceled: 'danger',
  Expired: 'danger',
  Refunded: 'danger'
};

export function orderStatusLabel(status: string): string {
  return labels[status] ?? status;
}

export function orderStatusTone(status: string): OrderStatusTone {
  return tones[status] ?? 'neutral';
}

export function nextOrderStatuses(status: string): string[] {
  return [...(transitions[status] ?? [])];
}

/** Explains why no status command is offered, using the domain rules above. */
export function orderStatusHint(status: string): string {
  switch (status) {
    case 'Draft':
      return 'سفارش پیش‌نویس با «ثبت به‌عنوان در انتظار پرداخت» هنگام ساخت، وارد چرخهٔ وضعیت می‌شود.';
    case 'PendingPayment':
      return 'تا وقتی پرداخت تأیید نشود، تنها لغو سفارش مجاز است.';
    case 'Processing':
      return 'اقلام را از بخش «اقلام و ارسال» بفرستید؛ تا ارسال کامل، وضعیت «ارسال جزئی» می‌ماند.';
    case 'PartiallyShipped':
      return 'باقی اقلام را بفرستید یا لغو کنید؛ با ارسال کامل، وضعیت «ارسال‌شده» می‌شود.';
    case 'DeliveryFailed':
      return 'پس از هماهنگی با مشتری، ارسال دوباره یا لغو سفارش را انتخاب کنید.';
    case 'Delivered':
      return 'سفارش تحویل‌شده تنها برای بازپرداخت قابل تغییر است.';
    case 'Cancelled':
    case 'Canceled':
      return 'سفارش لغو‌شده قابل تغییر وضعیت نیست.';
    case 'Expired':
      return 'مهلت پرداخت سفارش گذشته و وضعیت آن بسته شده است.';
    case 'Refunded':
      return 'وجه سفارش بازگشت داده شده و وضعیت نهایی است.';
    default:
      return 'برای این وضعیت، گذار مجاز دیگری در دامنه تعریف نشده است.';
  }
}
