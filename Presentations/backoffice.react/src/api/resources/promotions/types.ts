/** One coupon as the admin list returns it. Amounts are whole Rial. */
export interface CouponItem {
  id: string;
  code: string;
  kind: 'Percentage' | 'FixedAmount' | string;
  value: number;
  minimumSubtotal: number;
  startsAt: string;
  endsAt?: string | null;
  globalLimit: number;
  perUserLimit: number;
  usedCount: number;
  isExclusive: boolean;
  status: 'Draft' | 'Active' | 'Disabled' | 'Archived' | string;
  /** Base64 rowversion; send it back in `If-Match` when saving. */
  etag: string;
}

export interface CouponPage {
  items: CouponItem[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface CouponInput {
  code: string;
  kind: 'Percentage' | 'FixedAmount';
  value: number;
  minimumSubtotal: number;
  startsAt: string;
  endsAt?: string | null;
  globalLimit: number;
  perUserLimit: number;
  isExclusive: boolean;
}

export interface CouponPerformance {
  id: string;
  code: string;
  reserved: number;
  consumed: number;
  released: number;
  discountGiven: number;
  globalLimit: number;
  perUserLimit: number;
  usedCount: number;
}
