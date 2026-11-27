### ۴.۶ وضعیت رابط کاربری (UI)

#### WebApp (فروشگاه مشتری)
فروشگاه اکنون یک اپلیکیشن React در `Presentations/WebApp.React` است و داده را مستقیم از API می‌گیرد؛
نسخهٔ Blazor WebApp حذف شده است.
- هر فراخوانی از `src/api/resources/<resource>/actions/` عبور می‌کند و آدرس‌ها فقط در `src/api/config.ts` تعریف شده‌اند.
- سبد خرید ناشناس با هدر `X-Cart-Id` نگه داشته می‌شود و سفارش با هدر `Idempotency-Key` ثبت می‌شود.
- Auth با JWT و refresh token؛ `src/api/client.ts` پس از 401 یک بار توکن را تازه می‌کند و درخواست را تکرار می‌کند.
- زبان رابط فقط fa-IR و جهت RTL است.

## فصل ۱۰: قراردادهای رابط کاربری (UI Contracts)

### ۱۰.۱ صفحات WebApp (Storefront)
| مسیر | صفحه | نقش مجاز | توضیح |
|---|---|---|---|
| `/` | Home | Anonymous | هیرو، داستان‌ها، دسته‌ها، پیشنهادهای دارای تخفیف، محتوای جای‌گذاری‌شده |
| `/search` | Browse | Anonymous | لیست محصولات، جست‌وجو، فیلتر دسته و ترتیب |
| `/categories` | Categories | Anonymous | فهرست دسته‌بندی‌ها |
| `/categories/:categoryId` | CategoryProducts | Anonymous | محصولات یک دسته با صفحه‌بندی |
| `/products/:productId` | ProductDetails | Anonymous | جزئیات محصول، قیمت، افزودن به سبد، دیدگاه |
| `/offers` | Offers | Anonymous | کالاهایی که قیمت فعلی‌شان از قیمت پیشین کمتر است |
| `/cart` | Cart | Anonymous/Auth | سبد خرید، تغییر مقدار، حذف |
| `/compare` | Compare | Anonymous/Auth | مقایسهٔ دو محصول |
| `/stories` و `/stories/:slug` | Stories | Anonymous | فهرست و نمایشگر تمام‌صفحهٔ دستور پخت |
| `/articles` | Articles | Anonymous | فهرست مقاله‌ها و مجلهٔ فروشگاه (از `GET /api/content/articles`) |
| `/pages/:slug` | ContentPage | Anonymous | صفحهٔ محتوای منتشرشده |
| `/about`، `/contact`، `/rules`، `/faq` | Static pages | Anonymous | دربارهٔ ما، ارتباط، قوانین و پرسش‌های متداول |
| `/checkout` | Checkout | Auth | آدرس محلی، محدوده، روش ارسال، بازه، استعلام هزینه، ثبت سفارش، پرداخت |
| `/payment/callback` | PaymentCallback | Anonymous | بازگشت از درگاه |
| `/orders` | Orders | Auth | تاریخچهٔ سفارش‌ها |
| `/wishlist` | Wishlist | Auth | علاقه‌مندی‌ها (`/api/wishlist`) |
| `/account` | Account | Auth | پروفایل و تغییر رمز |
| `/login` | Login | Anonymous | ورود، ثبت‌نام و کد یکبارمصرف |
| `/editor` | ContentEditor | Auth | ویرایشگر Markdown محتوا |
| `*` | NotFound | Anonymous | صفحهٔ ۴۰۴ |

### ۱۰.۲ تناظر فراخوانی‌های کلاینت با API
هر endpoint عمومی یا مخصوص مشتری دقیقاً یک action در `src/api/resources/` دارد. مسیرهای BackOffice و
Warehouse در همین کلاینت فراخوانی نمی‌شوند و در پنل Blazor می‌مانند.

| Action | مسیر API | دسترسی |
|---|---|---|
| `catalog/listProducts`, `catalog/getProduct`, `catalog/listCategories` | `/api/catalog/*` | عمومی |
| `cart/*` | `/api/cart` | ناشناس با `X-Cart-Id` |
| `shipping/listZones`, `shipping/listZoneMethods`, `shipping/listSlots`, `shipping/getQuote` | `/api/shipping/*` | عمومی |
| `shipping/listMethods` | `/api/shipping/methods` | عمومی |
| `content/getPage`, `content/getPlacement` | `/api/content/*` | عمومی |
| `articles/listArticles` | `/api/content/articles` | عمومی |
| `stories/*` | `/api/stories/*` | عمومی |
| `comments/listComments` | `/api/products/{id}/comments` | عمومی |
| `comments/addComment` | `POST /api/products/{id}/comments` | Customer |
| `advertising/listAdvertisements`, `trackImpression`, `trackClick` | `/api/advertising/*` | عمومی |
| `site/getSiteSettings` | `/api/site-settings` | عمومی |
| `contact/sendContactMessage` | `POST /api/contact/messages` | عمومی |
| `auth/*` | `/api/auth/*` | عمومی و Customer |
| `orders/placeOrder`, `orders/listOrders` | `/api/orders` | Customer |
| `payments/listPaymentChannels`, `startPayment`, `confirmPayment` | `/api/payments/*` | عمومی |
| `wishlist/*` | `/api/wishlist` | Customer |

نکته‌ها:
- `api/promotions` و `api/addresses` در بک‌اند وجود ندارند و از کلاینت حذف شده‌اند. بخش «پیشنهادهای ویژه» در
  صفحهٔ اصلی از محصولات دارای `originalPrice` ساخته می‌شود.
- `CreateOrderRequest` فیلد آدرس ندارد؛ آدرس تحویل فقط در فرم تسویه حساب نگه داشته می‌شود و به API ارسال نمی‌شود.
- `/api/favorites` نام مستعار `/api/wishlist` است و کلاینت فقط از `/api/wishlist` استفاده می‌کند.

### ۱۰.۳ Componentهای UI (Storefront Library)
- **Components/Store**: Cart (CartContents, CartDrawer, CartItem, ShoppingCartSummary), Categories, Checkout (DeliveryLocationSelector, DeliverySlotSelector), Common (PriceDisplay, AdBanner, AdvertisingSlider, ErrorState, LoadingSkeleton, etc.), Navigation, Products.
- **Components/Admin**: 14 کامپوننت مشترک (Shell, Sidebar, TopBar, DataTable, etc.).
- **Components/UI**: ۹۰ primitive (SfButton, SfTextField, SfSelect, SfDialog, etc.).

### ۱۰.۵ رفتارهای خطا در UI
- `ApiException` برای 400/404/409.
- لایه Loading، Empty، Error در Components مشترک (SfAlert, EmptyState, ErrorState, LoadingSkeleton).
- **نکته**: در کلاینت React، خطای 401 با یک بار refresh توکن و تکرار همان درخواست مدیریت می‌شود؛ توکن‌ها در
  `tokenStorage` نگه داشته می‌شوند و با رفرش صفحه از بین نمی‌روند.

---

---
