export interface KpiSnapshot {
  revenue: number;
  orders: number;
  paidOrders: number;
  averageOrderValue: number;
  conversionRate: number;
  pendingPayment: number;
  awaitingShipment: number;
  refunded: number;
  canceled: number;
}

export interface DashboardReport {
  from: string;
  to: string;
  currency: string;
  current: KpiSnapshot;
  previous: KpiSnapshot | null;
  generatedAt: string;
  notes: string[];
}

export interface TopProductRow {
  productId: string;
  name: string;
  quantity: number;
  revenue: number;
}
