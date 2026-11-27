export interface ContentPageItem {
  id: string;
  title: string;
  slug: string;
  kind: number;
  body: string;
  summary?: string | null;
  coverImageUrl?: string | null;
  seoTitle?: string | null;
  seoDescription?: string | null;
  placement: number;
  productId?: string | null;
  isFeatured: boolean;
  sortOrder: number;
  status: number;
  publishedAt?: string | null;
  updatedAt: string;
}

export interface ContentPageInput {
  title: string;
  slug: string;
  kind: number;
  body: string;
  summary?: string | null;
  coverImageUrl?: string | null;
  seoTitle?: string | null;
  seoDescription?: string | null;
  placement: number;
  productId?: string | null;
  isFeatured: boolean;
  sortOrder: number;
}

export interface StorySlideItem {
  id: string;
  kind: string;
  mediaUrl: string;
  caption?: string | null;
  durationSeconds: number;
  sortOrder: number;
}

export interface StoryItem {
  id: string;
  slug: string;
  title: string;
  summary?: string | null;
  coverImageUrl?: string | null;
  musicUrl?: string | null;
  status: string;
  statusTitle: string;
  sortOrder: number;
  slides: StorySlideItem[];
  productIds: string[];
}

export interface StorySlideInput {
  kind: string;
  mediaUrl: string;
  caption?: string | null;
  durationSeconds: number;
}

export interface StoryInput {
  title: string;
  slug: string;
  summary?: string | null;
  coverImageUrl?: string | null;
  musicUrl?: string | null;
  sortOrder: number;
  slides: StorySlideInput[];
  productIds: string[];
}

export interface UploadedMedia {
  url: string;
  fileName: string;
  size: number;
}
