/** Mirrors Services/Advertising/Domain/Campaign.cs — enums travel as numbers. */
export const Placement = { home: 1, product: 2, contentPage: 3 } as const;
export const CampaignStatus = { draft: 1, active: 2, paused: 3, archived: 4 } as const;

export interface CampaignItem {
  id: string;
  name: string;
  title: string;
  description?: string | null;
  imageUrl?: string | null;
  targetUrl: string;
  placement: number;
  productId?: string | null;
  contentPageId?: string | null;
  startAt: string;
  endAt: string;
  priority: number;
  maxImpressions: number;
  maxClicks: number;
  impressions: number;
  clicks: number;
  status: number;
  requireDisclosure: boolean;
}

export interface CampaignInput {
  name: string;
  title: string;
  description?: string | null;
  imageUrl?: string | null;
  targetUrl: string;
  placement: number;
  productId?: string | null;
  contentPageId?: string | null;
  startAt: string;
  endAt: string;
  priority: number;
  maxImpressions: number;
  maxClicks: number;
}

export interface AdvertisingPolicyItem {
  enabled: boolean;
  requireDisclosure: boolean;
  maxAdsPerPlacement: number;
  defaultDurationDays: number;
  frequencyCapHours: number;
}
