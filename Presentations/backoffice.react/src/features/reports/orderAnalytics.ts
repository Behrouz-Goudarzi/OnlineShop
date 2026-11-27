import type { OrderListItem } from '../../api/resources/orders/types';

export interface StatusSummary {
  status: string;
  count: number;
  amount: number;
}

export interface DailyBucket {
  /** Local calendar day in YYYY-MM-DD form. */
  day: string;
  count: number;
  amount: number;
}

export interface OrderAnalytics {
  orderCount: number;
  revenue: number;
  averageOrderValue: number;
  statuses: StatusSummary[];
  daily: DailyBucket[];
}

function localDayKey(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

/**
 * Read-only aggregation over the orders the API returned. Nothing is estimated:
 * callers must label the numbers as a sample of the loaded page window.
 */
export function summarizeOrders(orders: OrderListItem[], days = 14, now: Date = new Date()): OrderAnalytics {
  const statusMap = new Map<string, StatusSummary>();
  const dayMap = new Map<string, DailyBucket>();
  let revenue = 0;

  for (const order of orders) {
    revenue += order.total;
    const status = order.status || 'Unknown';
    const entry = statusMap.get(status) ?? { status, count: 0, amount: 0 };
    entry.count += 1;
    entry.amount += order.total;
    statusMap.set(status, entry);

    const key = localDayKey(order.createdAt);
    if (!key) continue;
    const bucket = dayMap.get(key) ?? { day: key, count: 0, amount: 0 };
    bucket.count += 1;
    bucket.amount += order.total;
    dayMap.set(key, bucket);
  }

  const daily: DailyBucket[] = [];
  for (let index = days - 1; index >= 0; index -= 1) {
    const date = new Date(now.getFullYear(), now.getMonth(), now.getDate() - index);
    const key = localDayKey(date.toISOString());
    daily.push(dayMap.get(key) ?? { day: key, count: 0, amount: 0 });
  }

  return {
    orderCount: orders.length,
    revenue,
    averageOrderValue: orders.length === 0 ? 0 : Math.round(revenue / orders.length),
    statuses: [...statusMap.values()].sort((left, right) => right.count - left.count),
    daily
  };
}

export interface MethodUsage {
  methodId: string | null;
  count: number;
  amount: number;
}

export function summarizeShippingMethods(orders: OrderListItem[]): MethodUsage[] {
  const map = new Map<string, MethodUsage>();
  for (const order of orders) {
    const key = order.shippingMethodId ?? '';
    const entry = map.get(key) ?? { methodId: order.shippingMethodId ?? null, count: 0, amount: 0 };
    entry.count += 1;
    entry.amount += order.shippingFee;
    map.set(key, entry);
  }
  return [...map.values()].sort((left, right) => right.count - left.count);
}
