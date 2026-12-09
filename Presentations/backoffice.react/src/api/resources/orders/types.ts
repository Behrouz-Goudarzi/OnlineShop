export interface OrderListItem {
  id: string;
  orderNumber: string;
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
  orderNumber: string;
  status: string;
  total: number;
  shippingFee: number;
  currency: string;
}

export interface ChangeOrderStatusResult {
  id: string;
  status: string;
}

/** One line of the order detail, with how much has shipped and how much was cancelled (§6). */
export interface OrderLineDetail {
  id: string;
  productId: string;
  productName: string;
  unitPrice: number;
  quantity: number;
  discountPercent: number;
  total: number;
  nonReturnable: boolean;
  shippedQuantity: number;
  canceledQuantity: number;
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

export interface OrderTimelineEntryItem {
  id: string;
  kind: string;
  fromStatus?: string | null;
  toStatus?: string | null;
  actor: string;
  note?: string | null;
  occurredAt: string;
}

export interface OrderTimelineResult {
  orderId: string;
  entries: OrderTimelineEntryItem[];
}

export interface ShipOrderResult {
  id: string;
  status: string;
  statusTitle: string;
  partiallyShipped: boolean;
  shippedLines: number;
  outstandingLines: number;
}

export interface CancelOrderLinesResult {
  id: string;
  status: string;
  statusTitle: string;
  canceledAmount: number;
  totalCanceledAmount: number;
  restockedLines: number;
}

export interface OrderNoteResult {
  id: string;
  text: string;
  author: string;
  createdAt: string;
}

export interface SlaQueueRow {
  id: string;
  customerName: string;
  status: string;
  statusTitle: string;
  statusChangedAt: string;
  ageHours: number;
  total: number;
}

export interface SlaQueueResult {
  slaHours: number;
  count: number;
  items: SlaQueueRow[];
}
