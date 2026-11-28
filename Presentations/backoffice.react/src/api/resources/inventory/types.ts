export interface StockLocationItem {
  id: string;
  name: string;
  kind: string;
  kindTitle: string;
  address?: string | null;
  isActive: boolean;
}

export interface SupplierItem {
  id: string;
  name: string;
  kind: string;
  kindTitle: string;
  phone?: string | null;
  notes?: string | null;
  isActive: boolean;
}

export interface StockBalanceItem {
  productId: string;
  locationId: string;
  quantity: number;
}

export interface StockLedgerItem {
  id: string;
  productId: string;
  locationId: string;
  quantity: number;
  kind: string;
  occurredAt: string;
  reference?: string | null;
}

export interface StockAvailabilityItem {
  productId: string;
  onHand: number;
  reserved: number;
  available: number;
}

export interface PurchaseReceiptItem {
  id: string;
  invoiceNumber: string;
  supplierId: string;
  supplierName: string;
  locationId: string;
  locationName: string;
  status: string;
  statusTitle: string;
  lineCount: number;
  total: number;
  currency: string;
  purchasedAt: string;
  receivedAt?: string | null;
}

export interface CreateStockLocationInput {
  name: string;
  kind: string;
  address?: string | null;
}

export interface CreateSupplierInput {
  name: string;
  kind: string;
  phone?: string | null;
  notes?: string | null;
}

export interface AdjustStockInput {
  productId: string;
  locationId: string;
  quantity: number;
  reason: string;
}

export interface CreatePurchaseReceiptInput {
  supplierId: string;
  destinationLocationId: string;
  invoiceNumber: string;
  purchasedAt: string;
}

export interface AddPurchaseReceiptLineInput {
  productId: string;
  quantity: number;
  unitCost: number;
  currency: string;
}

export interface TransferLineItem {
  productId: string;
  requestedQuantity: number;
  receivedQuantity: number;
  outstanding: number;
}

export interface TransferItem {
  id: string;
  fromLocationId: string;
  toLocationId: string;
  status: string;
  statusTitle: string;
  note: string;
  requestedAt: string;
  shippedAt?: string | null;
  completedAt?: string | null;
  lines: TransferLineItem[];
}

export interface CreateTransferInput {
  fromLocationId: string;
  toLocationId: string;
  note?: string | null;
  lines: Array<{ productId: string; quantity: number }>;
}

export interface BackInStockRow {
  productId: string;
  waiting: number;
  oldestRequestAt: string;
}

export interface OutboxItem {
  id: string;
  type: string;
  payload: string;
  occurredAt: string;
  attempts: number;
  lastError?: string | null;
}
