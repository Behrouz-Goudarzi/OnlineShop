import { get } from '../../../client';
import { endpoints } from '../../../config';

export interface OrderLineDetail {
  productId: string;
  productName: string;
  unitPrice: number;
  quantity: number;
  discountPercent: number;
  total: number;
  nonReturnable: boolean;
}

export interface OrderDetail {
  id: string;
  orderNumber: string;
  status: string;
  statusTitle: string;
  createdAt: string;
  deliveredAt?: string | null;
  total: number;
  shippingFee: number;
  currency: string;
  lineCount: number;
  lines: OrderLineDetail[];
}

/** GET /api/orders/{id} — the caller's own order with its lines; 404 for someone else's order. */
export function getOrder(orderId: string, signal?: AbortSignal): Promise<OrderDetail> {
  return get<OrderDetail>(`${endpoints.orders}/${orderId}`, { auth: true, signal });
}
