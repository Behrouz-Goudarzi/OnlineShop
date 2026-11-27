import { describe, expect, it } from 'vitest';
import type { OrderListItem } from '../../api/resources/orders/types';
import { summarizeOrders, summarizeShippingMethods } from './orderAnalytics';

function order(partial: Partial<OrderListItem>): OrderListItem {
  return {
    id: 'o1',
    customerName: 'مشتری',
    createdAt: '2026-11-20T10:00:00+03:30',
    status: 'Paid',
    total: 1000,
    lineCount: 1,
    paymentChannelId: null,
    shippingMethodId: null,
    shippingZoneId: null,
    deliverySlotId: null,
    shippingFee: 0,
    currency: 'TOM',
    ...partial
  };
}

describe('summarizeOrders', () => {
  it('counts statuses, revenue and average from the given orders only', () => {
    const result = summarizeOrders(
      [
        order({ id: 'a', status: 'Paid', total: 1000 }),
        order({ id: 'b', status: 'Paid', total: 3000 }),
        order({ id: 'c', status: 'PendingPayment', total: 2000 })
      ],
      3,
      new Date(2026, 10, 20, 12, 0, 0)
    );

    expect(result.orderCount).toBe(3);
    expect(result.revenue).toBe(6000);
    expect(result.averageOrderValue).toBe(2000);
    expect(result.statuses[0]).toEqual({ status: 'Paid', count: 2, amount: 4000 });
    expect(result.daily).toHaveLength(3);
    expect(result.daily[2].count).toBe(3);
  });

  it('returns zeroed metrics for an empty window', () => {
    const result = summarizeOrders([], 2, new Date(2026, 10, 20));
    expect(result.orderCount).toBe(0);
    expect(result.averageOrderValue).toBe(0);
    expect(result.daily).toHaveLength(2);
    expect(result.daily.every((bucket) => bucket.count === 0)).toBe(true);
  });
});

describe('summarizeShippingMethods', () => {
  it('groups orders by shipping method and sums the fee', () => {
    const result = summarizeShippingMethods([
      order({ id: 'a', shippingMethodId: 'm1', shippingFee: 500 }),
      order({ id: 'b', shippingMethodId: 'm1', shippingFee: 500 }),
      order({ id: 'c', shippingMethodId: null, shippingFee: 0 })
    ]);

    expect(result[0]).toEqual({ methodId: 'm1', count: 2, amount: 1000 });
    expect(result[1]).toEqual({ methodId: null, count: 1, amount: 0 });
  });
});
