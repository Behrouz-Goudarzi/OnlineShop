export interface WalletTransaction {
  id: string;
  amount: number;
  kind: string;
  reason: string;
  reference: string;
  createdAt: string;
}

export interface WalletView {
  balance: number;
  currency: string;
  transactions: WalletTransaction[];
}

export interface GiftCardItem {
  id: string;
  code: string;
  initialAmount: number;
  balance: number;
  currency: string;
  status: string;
  expiresAt: string | null;
  createdAt: string;
}

export interface LoyaltyPointTransaction {
  id: string;
  points: number;
  kind: string;
  reference: string;
  createdAt: string;
}

export interface LoyaltyView {
  points: number;
  tier: string;
  windowSpend: number;
  nextTierThreshold: number;
  nextTier: string | null;
  recent: LoyaltyPointTransaction[];
}

export interface ReferralItem {
  id: string;
  code: string;
  inviterUserId: string;
  inviteeUserId: string;
  status: string;
  inviterPoints: number;
  inviteePoints: number;
  createdAt: string;
  rewardedAt: string | null;
}

export interface AbandonedCartItem {
  id: string;
  cartId: string;
  userId: string | null;
  value: number;
  lineCount: number;
  status: string;
  reminderCount: number;
  lastActivityAt: string;
  convertedOrderId: string | null;
}

export interface AbandonedCartReport {
  open: number;
  reminded: number;
  converted: number;
  closed: number;
  openValue: number;
  convertedValue: number;
  conversionRate: number;
}
