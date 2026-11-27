import type { StockLocationItem, SupplierItem } from '../../api/resources/inventory/types';

export interface InventoryLookups {
  locations: StockLocationItem[];
  suppliers: SupplierItem[];
}

export const movementKindLabels: Record<string, string> = {
  PurchaseReceipt: 'رسید خرید',
  RetailSale: 'فروش حضوری',
  TransferOut: 'انتقال خروجی',
  TransferIn: 'انتقال ورودی',
  Adjustment: 'اصلاح موجودی'
};

export const receiptStatusLabels: Record<string, string> = {
  Draft: 'پیش‌نویس',
  Received: 'دریافت‌شده',
  Cancelled: 'لغو‌شده'
};

export const locationKindOptions = [
  { value: 'Warehouse', label: 'انبار' },
  { value: 'RetailStore', label: 'فروشگاه حضوری' },
  { value: 'HomeWarehouse', label: 'انبار منزل' }
] as const;

export const supplierKindOptions = [
  { value: 'Wholesaler', label: 'بنکدار' },
  { value: 'Manufacturer', label: 'تولیدکننده' },
  { value: 'Distributor', label: 'توزیع‌کننده' }
] as const;
