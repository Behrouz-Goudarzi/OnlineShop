/** Response and request shapes shared with the OnlineShop API (camelCase JSON). */

export interface ProductDiscountTier {
  minimumQuantity: number;
  percent: number;
}

export interface ProductQuantityPolicy {
  byWeight: boolean;
  minimumQuantity: number;
  step: number;
  maximumQuantity: number;
  discountTiers?: ProductDiscountTier[] | null;
}

export interface BundleItem {
  productId: string;
  quantity: number;
  name?: string | null;
  unit?: string | null;
}

/** One gallery image of a product, as returned by GetProductResponse. */
export interface ProductImage {
  id: string;
  url: string;
  alternativeText?: string | null;
  displayOrder: number;
  isDefault: boolean;
}

export interface Product {
  id: string;
  /** The public, readable product address returned by the catalog API. */
  slug?: string;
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
  quantityPolicy?: ProductQuantityPolicy | null;
  salesUnit?: string | null;
  pricePerUnit?: number | null;
  pricePerKilogram?: number | null;
  bundleItems?: BundleItem[] | null;
  /** Sellable stock after open orders are subtracted. Zero means the card shows «ناموجود». */
  stockQuantity?: number | null;
  /** Gallery images; when empty the page falls back to `imageUrl`. */
  images?: ProductImage[] | null;
}

export interface Category {
  id: string;
  slug: string;
  name: string;
  icon: string;
  imageUrl?: string | null;
  imageAlternativeText?: string | null;
}

export interface ProductQuery {
  search?: string;
  categoryId?: string;
  collection?: string;
  sort?: string;
  salesUnit?: string;
  page?: number;
  pageSize?: number;
}

export interface ProductPage {
  items: Product[];
  totalCount: number;
}

/** A recipe story: ordered frames that end on a package of products. */
export interface StorySlide {
  id: string;
  kind: 'Image' | 'Video';
  mediaUrl: string;
  caption?: string | null;
  durationSeconds: number;
  sortOrder: number;
}

export interface StorySummary {
  id: string;
  slug: string;
  title: string;
  summary?: string | null;
  coverImageUrl?: string | null;
  musicUrl?: string | null;
  slideCount: number;
  productIds: string[];
  sortOrder: number;
}

export interface StoryDetail extends StorySummary {
  status: string;
  statusTitle: string;
  slides: StorySlide[];
}

export interface CartLine {
  id: string;
  product: Product;
  quantity: number;
  lineTotal: number;
  discount: number;
  discountPercent: number;
  effectiveUnitPrice?: number | null;
}

export interface CartSnapshot {
  items: CartLine[];
  subtotal: number;
  deliveryFee: number;
  discount: number;
  total: number;
  currency: string;
}

export interface Advertisement {
  id: string;
  name: string;
  title: string;
  description?: string | null;
  imageUrl?: string | null;
  targetUrl: string;
  placement: number;
  productId?: string | null;
  contentPageId?: string | null;
  requireDisclosure: boolean;
}

export interface DeliverySlot {
  id: string;
  label: string;
}

export interface ShippingMethod {
  id: string;
  name: string;
  code: string;
  description?: string | null;
  deliveryType: number;
  baseFee: number;
  freeOverAmount?: number | null;
  estimatedDays: number;
  active: boolean;
}

export interface ShippingZone {
  id: string;
  name: string;
  code: string;
  province?: string | null;
  city?: string | null;
  active: boolean;
}

export interface ShippingSlot {
  id: string;
  name: string;
  dayOfWeek?: number | null;
  startTime: string;
  endTime: string;
  capacity: number;
  zoneId?: string | null;
  methodId?: string | null;
  active: boolean;
}

export interface ShippingQuoteRequest {
  subtotal: number;
  zoneId: string;
  methodId: string;
  deliverySlotId?: string | null;
}

export interface ShippingQuote {
  zoneId: string;
  methodId: string;
  deliverySlotId?: string | null;
  subtotal: number;
  fee: number;
}

/** One line of the server-side cart quote. Amounts are whole Rial (D-01). */
export interface CartQuoteLine {
  productId: string;
  name: string;
  unitPrice: number;
  quantity: number;
  byWeight: boolean;
  gross: number;
  discount: number;
  net: number;
  tax: number;
  taxRate: number;
  priceChanged: boolean;
}

/** The full pricing breakdown returned by POST /api/cart/quote. */
export interface CartQuote {
  lines: CartQuoteLine[];
  subtotal: number;
  discount: number;
  shipping: number;
  tax: number;
  total: number;
  currency: string;
  pricesIncludeTax: boolean;
  warnings: string[];
}

export interface CartQuoteItemRequest {
  productId: string;
  quantity: number;
  expectedUnitPrice?: number | null;
}

export interface CartQuoteRequest {
  items: CartQuoteItemRequest[];
  shippingZoneId?: string | null;
  shippingMethodId?: string | null;
  deliverySlotId?: string | null;
}

/** The coupon the API accepted for this cart, with the amount it removed. */
export interface AppliedCoupon {
  code: string;
  discount: number;
  couponId: string;
}

/** POST /api/cart/coupon returns the re-priced cart together with the accepted coupon. */
export interface ApplyCouponResponse {
  quote: CartQuote;
  coupon: AppliedCoupon;
}

export interface OrderLineRequest {
  productId: string;
  quantity: number;
}

export interface OrderRequest {
  deliverySlotId: string;
  customerName?: string;
  paymentChannelId?: string | null;
  lines?: OrderLineRequest[] | null;
  confirm?: boolean;
  shippingMethodId?: string | null;
  shippingZoneId?: string | null;
  shippingFee?: number;
  couponCode?: string | null;
}

export interface OrderReceipt {
  id: string;
  orderNumber: string;
  status: string;
  total: number;
  currency: string;
}

export interface PaymentChannel {
  id: string;
  name: string;
  kind: string;
  kindTitle: string;
  provider?: string | null;
}

export interface StartedPayment {
  paymentId: string;
  redirectUrl: string | null;
  status: 'started' | 'paid' | 'failed';
}

export interface PaymentCallbackResult {
  orderId: string;
  paymentId: string;
  status: string;
  alreadySettled: boolean;
}

export interface OrderListItem {
  id: string;
  orderNumber: string;
  customerName: string;
  createdAt: string;
  status: string;
  total: number;
  lineCount: number;
  currency: string;
}

export interface OrderPage {
  items: OrderListItem[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface ProductComment {
  id: string;
  productId: string;
  displayName: string;
  text: string;
  createdAt: string;
  isApproved: boolean;
}

export interface AccountSummary {
  displayName: string;
  email: string;
}

export interface CurrentUser {
  id: string;
  email: string;
  name: string;
  displayName: string;
  roles: string[];
}

export interface TokenResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
}

export interface RegisterResponse {
  id: string;
  email: string;
  displayName: string;
}

export interface ContentPageModel {
  id: string;
  title: string;
  slug: string;
  kind: number;
  body: string;
  summary?: string | null;
  coverImageUrl?: string | null;
  seoTitle?: string | null;
  seoDescription?: string | null;
  status: number;
  publishedAt?: string | null;
  updatedAt: string;
  placement: number;
  productId?: string | null;
  isFeatured: boolean;
  sortOrder: number;
}

export interface ContentPlacement {
  items: ContentPageModel[];
  totalCount: number;
  page: number;
  pageSize: number;
}

/** The articles endpoint returns the same paged envelope as a placement. */
export interface ArticlePage {
  items: ContentPageModel[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface PublicSiteSettings {
  siteName: string;
  siteDescription: string;
  logoUrl?: string | null;
  faviconUrl?: string | null;
  defaultTitle?: string | null;
  defaultMetaDescription?: string | null;
  defaultKeywords?: string | null;
  canonicalBaseUrl?: string | null;
  openGraphImageUrl?: string | null;
  twitterHandle?: string | null;
  instagramUrl?: string | null;
  telegramUrl?: string | null;
  supportPhone?: string | null;
  supportEmail?: string | null;
  address?: string | null;
  maintenanceMode: boolean;
  maintenanceMessage?: string | null;
  contactPageTitle?: string | null;
  contactPageContent?: string | null;
  rulesPageTitle?: string | null;
  rulesPageContent?: string | null;
  aboutTitle?: string | null;
  aboutSubtitle?: string | null;
  aboutHeroImageUrl?: string | null;
  aboutBody?: string | null;
  aboutHighlights?: string | null;
  heroEyebrow?: string | null;
  heroTitle?: string | null;
  heroSubtitle?: string | null;
  heroImageUrl?: string | null;
  trustBadgeEnabled: boolean;
  trustBadgeScriptUrl?: string | null;
}

/** One entry of the customer's address book (GET /api/addresses). Owner-scoped on the server. */
export interface CustomerAddress {
  id: string;
  receiverName: string;
  phone: string;
  province: string;
  city: string;
  postalCode: string;
  line1: string;
  note?: string | null;
  isDefault: boolean;
}

export interface CustomerAddressRequest {
  receiverName: string;
  phone: string;
  province: string;
  city: string;
  postalCode: string;
  line1: string;
  note?: string | null;
  isDefault?: boolean;
}

/** A shipping method the zone allows, with the fee already calculated for this cart. */
export interface CheckoutMethodOption {
  id: string;
  name: string;
  fee: number;
}

/** One delivery slot on one date and the places still free. */
export interface CheckoutSlotOption {
  id: string;
  name: string;
  date: string;
  remaining: number;
}

export interface ShippingOptionsSnapshot {
  zoneId?: string | null;
  zoneName?: string | null;
  zoneCode?: string | null;
  methods: CheckoutMethodOption[];
  slots: CheckoutSlotOption[];
}

/** GET /api/checkout/options — the address book plus delivery for the chosen address. */
export interface CheckoutOptions {
  addresses: CustomerAddress[];
  delivery: ShippingOptionsSnapshot | null;
}

export interface CheckoutQuoteLine {
  productId: string;
  name: string;
  unitPrice: number;
  quantity: number;
  gross: number;
  discount: number;
  net: number;
  tax: number;
  taxRate: number;
}

/** POST /api/checkout/quote — priced by the same engine the order uses. */
export interface CheckoutQuote {
  addressId?: string | null;
  city?: string | null;
  zoneId?: string | null;
  zoneName?: string | null;
  shippingMethods: CheckoutMethodOption[];
  deliverySlots: CheckoutSlotOption[];
  lines: CheckoutQuoteLine[];
  subtotal: number;
  discount: number;
  shipping: number;
  tax: number;
  total: number;
  currency: string;
  warnings: string[];
}

export interface CheckoutQuoteRequest {
  addressId?: string | null;
  city?: string | null;
  items: CartQuoteItemRequest[];
  shippingMethodId?: string | null;
  shippingZoneId?: string | null;
  deliverySlotId?: string | null;
  couponCode?: string | null;
}

export interface CheckoutOrderRequest {
  addressId: string;
  paymentChannelId: string;
  items: { productId: string; quantity: number }[];
  shippingMethodId: string;
  shippingZoneId: string;
  deliverySlotId?: string | null;
  deliveryDate?: string | null;
  couponCode?: string | null;
}
