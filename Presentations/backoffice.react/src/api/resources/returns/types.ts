/** One returned line, as the API reports it. Amounts are whole Rial. */
export interface ReturnLineItem {
  productId: string;
  productName: string;
  quantity: number;
  boughtQuantity: number;
  paidLineTotal: number;
  refundableAmount: number;
}

export type ReturnStatusName = 'Requested' | 'Approved' | 'Rejected' | 'Inspected' | 'Refunded' | 'Canceled' | string;

export interface ReturnItem {
  id: string;
  orderId: string;
  status: ReturnStatusName;
  statusTitle: string;
  reason: string;
  reasonTitle: string;
  reasonNote?: string | null;
  destination: 'Wallet' | 'OriginalGateway' | string;
  currency: string;
  requestedAt: string;
  decidedAt?: string | null;
  inspectedAt?: string | null;
  refundedAt?: string | null;
  decisionNote?: string | null;
  inspectionNote?: string | null;
  refundAmount: number;
  shippingRefund: number;
  totalRefund: number;
  refundReference?: string | null;
  photoUrls: string[];
  lines: ReturnLineItem[];
  /** Days since the request was opened; the queue sorts on it (SLA age). */
  ageDays: number;
}

export interface ReturnPage {
  items: ReturnItem[];
  page: number;
  pageSize: number;
  totalCount: number;
}
