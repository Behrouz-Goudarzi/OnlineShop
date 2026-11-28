export interface PaymentChannelItem {
  id: string;
  name: string;
  kind: string;
  provider?: string | null;
  terminalName?: string | null;
  accountingAccountId: string;
}

/** One money movement back to the customer (D-07/D-15). */
export interface RefundItem {
  id: string;
  orderId: string;
  amount: number;
  currency: string;
  destination: 'Wallet' | 'Gateway' | string;
  status: 'Requested' | 'Succeeded' | 'Failed' | string;
  reference?: string | null;
  failureReason?: string | null;
  reason: string;
  createdAt: string;
  completedAt?: string | null;
}

/** One raw gateway callback and what the API decided about it. */
export interface GatewayCallbackItem {
  id: string;
  token: string;
  status?: string | null;
  outcome: string;
  receivedAt: string;
  rawBody: string;
}
