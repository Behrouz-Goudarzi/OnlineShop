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
| `/checkout` | Checkout | Anonymous/Auth | آدرس محلی یا دفترچهٔ نشانی، محدوده، روش ارسال، بازه، استعلام هزینه، ثبت سفارش، پرداخت |
| `/payment/callback` | PaymentCallback | Anonymous | بازگشت از درگاه |
| `/orders` | Orders | Auth | تاریخچهٔ سفارش‌ها |
| `/wishlist` | Wishlist | Auth | علاقه‌مندی‌ها (`/api/wishlist`) |
| `/account` | Account | Auth | پروفایل و تغییر رمز |
| `/login` | Login | Anonymous | ورود، ثبت‌نام و کد یکبارمصرف |
| `/editor` | ContentEditor | Auth | ویرایشگر Markdown محتوا |
| `*` | NotFound | Anonymous | صفحهٔ ۴۰۴ |

### ۱۰.۲ تناظر فراخوانی‌های کلاینت با API
هر endpoint عمومی یا مخصوص مشتری دقیقاً یک action در `src/api/resources/` دارد. مسیرهای BackOffice و
Warehouse در همین کلاینت فراخوانی نمی‌شوند و در پنل React BackOffice مدیریت می‌شوند.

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

### ۱۰.۶ ناوبری، کارت و سبد مشترک
- در هدر، علاقه‌مندی‌ها در منوی کناری/نوار پایین قرار دارند؛ جست‌وجو، پوسته، سبد و حساب در نوار بالا می‌مانند. دستگیرهٔ باریک لبهٔ راست با کشیدن به داخل، منوی کناری را باز می‌کند.
- کارت‌های «صفحات اخیر» با حرکت عمودی برگردانده می‌شوند؛ انتخاب کارت زیرین آن را به جلوی دسته می‌آورد. شیت «بیشتر» فقط با کنترل بستن یا پس‌کشیدن بسته می‌شود و دستگیره حرکت انگشت را دنبال می‌کند.
- کنترل تاریخچهٔ لبه‌ای حذف شده است. CTAهای قدیمی صفحهٔ خانه، درباره و پابرگ حذف شده‌اند تا اکشن‌های تکراری با مسیرهای اصلی رقابت نکنند.
- `CartLineRow` در سبد کامل و پیش‌نمایش سبد استفاده می‌شود. مقدار فقط‌خواندنی است و با گام‌ها یا افزایش سریع عوض می‌شود؛ کنترل از سقف موجودی/سفارش عبور نمی‌کند. بازخورد تغییر مقدار در همان ردیف اعلام می‌شود.
- کارت محصول مقدار پیش‌فرض سیاست فروش را درج می‌کند، سقف باقی‌ماندهٔ واقعی را با مقدار همان کالا در سبد می‌سنجد، و پله‌های تخفیف و داستان‌های مرتبط را فقط از پاسخ API نمایش می‌دهد.

### ۱۰.۷ محتوای پویای صفحهٔ خانه و نشان اعتماد
- هیرو از `HeroEyebrow`, `HeroTitle`, `HeroSubtitle`, `HeroImageUrl` در تنظیمات عمومی می‌خواند؛ در نبود مقدار، متن ثابت فارسی و تصویر نمادین پیش‌فرض نمایش داده می‌شود.
- `TrustBadgeSlot` فقط با فعال بودن تنظیم و URL معتبر HTTPS روی میزبان allow-list شده در `TrustBadgeSlot.tsx` رندر می‌شود. مبدأ باید هم‌زمان در `public/web.config` در `script-src` مجاز باشد. در صفحهٔ تسویه‌حساب جایگاه پابرگ پنهان می‌شود تا یک `#trust-badge` وجود داشته باشد؛ اسکریپت با خروج آخرین جایگاه از صفحه پاک می‌شود.
- مبدأ نمونهٔ فعلی `https://trust-badge-provider.example.invalid` عمداً رزروشده است. پیش از اتصال فروشندهٔ واقعی، مبدأ تأییدشده باید در allow-list کامپوننت و CSP جایگزین شود؛ هیچ مبدأ دلخواهی از تنظیمات سایت به CSP وارد نمی‌شود.

---

---
