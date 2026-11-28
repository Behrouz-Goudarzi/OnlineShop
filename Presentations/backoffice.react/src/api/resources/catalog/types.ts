export interface ProductQuantityData {
  byWeight: boolean;
  minimumQuantity: number;
  step: number;
  maximumQuantity: number;
  discountTiers: Array<{ minimumQuantity: number; percent: number }>;
}

export interface ProductDiscountTier {
  minimumQuantity: number;
  percentage: number;
}

export interface ProductImage {
  id: string;
  url: string;
  alternativeText: string;
  displayOrder: number;
  isDefault: boolean;
}

export interface BundleItem {
  productId: string;
  quantity: number;
  name?: string | null;
  unit?: string | null;
}

export interface RelatedProduct {
  id: string;
  productId: string;
  kind: string;
  displayOrder: number;
}

export interface PriceHistoryItem {
  salesUnit: string;
  pricePerUnit: number;
  effectiveFrom: string;
  effectiveTo?: string | null;
  reason: string;
}

export interface DiscountPolicy {
  id: string;
  name: string;
  kind: string;
  type: string;
  value: number;
  minimumQuantity?: number | null;
  startsAt: string;
  endsAt?: string | null;
  priority: number;
  isStackable: boolean;
}

export interface CatalogProductListItem {
  id: string;
  name: string;
  categoryId: string;
  unit: string;
  price: number;
  currency: string;
  imageUrl: string;
  description: string;
  available: boolean;
  originalPrice?: number | null;
  badge?: string | null;
  quantityPolicy?: ProductQuantityData | null;
  salesUnit: string;
  salesUnitTitle: string;
  pricePerUnit: number;
  pricePerKilogram?: number | null;
  minimumOrderQuantity: number;
  orderIncrement: number;
  status: string;
  statusTitle: string;
  defaultImageUrl?: string | null;
  stockQuantity: number;
  /** D-06: when true the item is only returnable if defective, wrong or damaged. */
  nonReturnable?: boolean;
}

export interface CatalogProduct extends CatalogProductListItem {
  quantityDiscounts: ProductDiscountTier[];
  images: ProductImage[];
  bundleItems: BundleItem[];
  tags: string[];
  relatedProducts: RelatedProduct[];
  priceHistory: PriceHistoryItem[];
  discountPolicies: DiscountPolicy[];
}

export interface CatalogProductPage {
  items: CatalogProductListItem[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface CatalogCategory {
  id: string;
  name: string;
  slug: string;
  icon: string;
  imageUrl?: string | null;
  imageAlternativeText?: string | null;
  description?: string | null;
  parentId?: string | null;
  displayOrder: number;
  isActive: boolean;
}

export interface CreateProductInput {
  name: string;
  description: string;
  categoryId: string;
  salesUnit: string;
  price: number;
  minimumQuantity?: number;
  quantityIncrement?: number;
  quantityDiscounts?: ProductDiscountTier[] | null;
  bundleItems?: Array<{ productId: string; quantity: number }> | null;
  imageUrl?: string | null;
  imageAlternativeText?: string | null;
}

export interface UpdateProductAdminInput {
  name: string;
  description: string;
  categoryId: string | null;
  price: number;
  minimumQuantity: number;
  quantityIncrement: number;
  quantityDiscounts?: ProductDiscountTier[] | null;
  /** D-06: when true the item is only returnable if defective, wrong or damaged. */
  nonReturnable?: boolean;
}

export interface CategoryInput {
  name: string;
  slug: string;
  icon: string;
  imageUrl?: string | null;
  imageAlternativeText?: string | null;
  description?: string | null;
  parentId?: string | null;
  displayOrder: number;
  isActive?: boolean;
}

export interface AddDiscountPolicyInput {
  name: string;
  kind: string;
  type: string;
  value: number;
  startsAt: string;
  endsAt?: string | null;
  minimumQuantity?: number | null;
  priority: number;
  isStackable: boolean;
}

export interface UploadedImage {
  url: string;
  fileName: string;
  size: number;
}
