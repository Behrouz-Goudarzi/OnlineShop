/** One returned line, as the API reports it. Amounts are whole Rial. */
export interface ReturnLineItem {
  productId: string;
  productName: string;
  quantity: number;
  boughtQuantity: number;
  paidLineTotal: number;
  refundableAmount: number;
}

export interface CustomerReturn {
  id: string;
  orderId: string;
  status: 'Requested' | 'Approved' | 'Rejected' | 'Inspected' | 'Refunded' | 'Canceled';
  statusTitle: string;
  reason: string;
  reasonTitle: string;
  reasonNote?: string | null;
  destination: string;
  currency: string;
  requestedAt: string;
  refundAmount: number;
  shippingRefund: number;
  totalRefund: number;
  photoUrls: string[];
  lines: ReturnLineItem[];
  ageDays: number;
}

export interface CustomerReturnPage {
  items: CustomerReturn[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export type ReturnReasonName =
  | 'CustomerChangedMind'
  | 'Defective'
  | 'WrongItem'
  | 'Damaged'
  | 'LateDelivery'
  | 'Other';

export interface CreateReturnInput {
  orderId: string;
  reason: ReturnReasonName;
  reasonNote?: string | null;
  destination: 'Wallet' | 'OriginalGateway';
  lines: Array<{ productId: string; quantity: number }>;
  photoUrls?: string[];
}
