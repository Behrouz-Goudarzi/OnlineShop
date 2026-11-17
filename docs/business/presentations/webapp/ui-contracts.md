### ۴.۶ وضعیت رابط کاربری (UI)

#### WebApp (فروشگاه مشتری)
صفحات: Home, Browse, Categories, CategoryProducts, ProductDetails, Cart, Checkout, Orders, Wishlist, Compare, ContentPage, Account, Login, NotFound.
- cart از `DemoStoreApiClient` در Development استفاده می‌شود (in-memory، سفارش در demo رد می‌شود).
- checkout به `DemoStoreApiClient` متصل است که `PlaceOrderAsync` excepción می‌زند ("Orders cannot be placed in demonstration mode").
- Auth با `SessionAuthenticationStateProvider` و JWT.
- Localization fa-IR/en، RTL.

## فصل ۱۰: قراردادهای رابط کاربری (UI Contracts)

### ۱۰.۱ صفحات WebApp (Storefront)
| صفحه | نقش مجاز | توضیح | وضعیت |
|---|---|---|---|
| Home | Anonymous | بنر، محصولات پیشنهاده، اسلایدر تبلیغاتی | Implemented |
| Browse | Anonymous | لیست محصولات، جستجو، فیلتر | Implemented |
| Categories | Anonymous | فهرست دسته‌بندی‌ها | Implemented |
| CategoryProducts | Anonymous | محصولات دسته | Implemented |
| ProductDetails | Anonymous | جزئیات محصول، تصویر، قیمت، افزودن به سبد | Implemented |
| Cart | Anonymous/Auth | سبد خرید، تغییر مقدار، حذف | Implemented (DemoStore در Development) |
| Checkout | Auth | نشانی، روش ارسال، بازه، ثبت سفارش | Partial (DemoStore PlaceOrder می‌زند exception) |
| Orders | Auth | تاریخچه سفارش‌ها | Implemented |
| Wishlist | Auth | علاقه‌مندی‌ها | Partial (بدون endpoint耐久 backend) |
| Compare | Anonymous/Auth | مقایسه دو محصول | Implemented |
| ContentPage | Anonymous | صفحات CMS (slug) | Implemented |
| Account | Auth | پروفایل، رمز | Implemented |
| Login | Anonymous | ورود/OTP | Implemented |

### ۱۰.۳ Componentهای UI (Storefront Library)
- **Components/Store**: Cart (CartContents, CartDrawer, CartItem, ShoppingCartSummary), Categories, Checkout (DeliveryLocationSelector, DeliverySlotSelector), Common (PriceDisplay, AdBanner, AdvertisingSlider, ErrorState, LoadingSkeleton, etc.), Navigation, Products.
- **Components/Admin**: 14 کامپوننت مشترک (Shell, Sidebar, TopBar, DataTable, etc.).
- **Components/UI**: ۹۰ primitive (SfButton, SfTextField, SfSelect, SfDialog, etc.).

### ۱۰.۵ رفتارهای خطا در UI
- `ApiException` برای 400/404/409.
- لایه Loading، Empty، Error در Components مشترک (SfAlert, EmptyState, ErrorState, LoadingSkeleton).
- **نکته**: Retry خودکار پس از 401 وجود ندارد. 토کن در storage persist نمی‌شود.

---

---
