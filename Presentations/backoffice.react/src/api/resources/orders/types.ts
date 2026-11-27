export interface OrderListItem {
  id: string;
  customerName: string;
  createdAt: string;
  status: string;
  total: number;
  lineCount: number;
  paymentChannelId?: string | null;
  shippingMethodId?: string | null;
  shippingZoneId?: string | null;
  deliverySlotId?: string | null;
  shippingFee: number;
  currency: string;
}

export interface OrderPage {
  items: OrderListItem[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface CreateOrderLineInput {
  productId: string;
  quantity: number;
}

/** Mirrors CreateOrderRequest in Services/Orders. ISO values only; no display formatting. */
export interface CreateOrderInput {
  customerName: string;
  paymentChannelId?: string | null;
  lines: CreateOrderLineInput[];
  confirm?: boolean;
  shippingMethodId?: string | null;
  shippingZoneId?: string | null;
  deliverySlotId?: string | null;
  shippingFee?: number;
}

export interface CreateOrderResult {
  id: string;
  status: string;
  total: number;
  shippingFee: number;
  currency: string;
}

export interface ChangeOrderStatusResult {
  id: string;
  status: string;
}
