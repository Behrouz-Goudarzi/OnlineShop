# WebApp authentication و authorization

## پیام کاربر

> authentication , authorization در @Presentations/WebApp/WebApp.csproj رو دقیق و کامل کن بدون نقص تمام موارد ایجاد و تکمیل بشه

(فایل پیوست: `Presentations/WebApp/WebApp.csproj` با TargetFramework `net10.0`، Blazor WebAssembly و ProjectReference به `Shared/Storefront`.)

## نتیجه

- `WebApp.csproj`: پکیج `Microsoft.AspNetCore.Components.Authorization` 10.0.0 اضافه شد.
- `AuthSession` (Storefront): زمان انقضای access token (`ExpiresAt`) و `NeedsRenewal` را نگه می‌دارد؛ overload قبلی `Set(access, refresh)` برای BackOffice حفظ شد.
- `SessionRenewalService` (Storefront): تمدید توکن با `api/auth/refresh` و قفل همزمان؛ از client بدون bearer handler استفاده می‌کند تا حلقه ایجاد نشود. 401/400 در تمدید، session را پاک می‌کند و خطای شبکه آن را نگه می‌دارد.
- `BearerTokenHandler` (Storefront): پیش از درخواست، در صورت نزدیک بودن انقضا توکن را تمدید می‌کند و اگر سرور 401 بدهد و توکن همان باشد، session را پاک می‌کند.
- `SessionAuthenticationStateProvider` (WebApp): claimهای JWT را برای UI می‌خواند، توکن منقضی را anonymous می‌داند و با تغییر session وضعیت را notify می‌کند.
- `App.razor`: Routerِ مبتنی بر `CascadingAuthenticationState` و `AuthorizeRouteView`؛ کنترل دستی `IsProtected` حذف شد.
- `RedirectToLogin`: کاربر بدون دسترسی به `/login?returnUrl=...` هدایت می‌شود.
- صفحات `Account`، `Orders`، `Checkout` و `Wishlist` با `[Authorize]` محافظت می‌شوند.
- `Login`: `returnUrl` امن (فقط مسیر نسبی، بدون scheme/`/`) را پس از ورود اعمال می‌کند و کاربر وارد شده را از `/login` دور می‌کند.

## اعتبارسنجی

- `dotnet build Presentations/WebApp/WebApp.csproj -c Release`: موفق، ۰ warning، ۰ error.
- `dotnet test Tests/Storefront.Tests` (Release): ۵۸ موفق، ۱ ناموفق. تست ناموفق `Product_grid_renders_loading_before_data_completes` است و انتظار متن انگلیسی `Loading, please wait` دارد، در حالی که `LoadingSkeleton` متن محلی‌شده `Loading, please wait.` را از `StorefrontText` می‌گیرد. این تغییر به auth مربوط نیست.

## محدودیت‌ها

- توکن‌ها در browser storage ذخیره نمی‌شوند (طبق قرارداد پروژه)؛ با reload، کاربر دوباره وارد می‌شود.
- Logout فقط session محلی را پاک می‌کند؛ endpoint بک‌اند برای revoke کردن refresh token وجود ندارد.
- Retry خودکار درخواست پس از تمدید در 401 انجام نمی‌شود؛ تمدید پیش از انقضا (۶۰ ثانیه) انجام می‌شود.

## بررسی ظاهری و اجرای محلی

- API با پروفایل HTTPS روی `https://localhost:7126` و WebApp با پروفایل Release روی `http://localhost:50001` اجرا و در مرورگر بررسی شدند.
- صفحهٔ اصلی، صفحهٔ ورود و مسیرهای عمومی رندر شدند؛ RTL، هدر، hero، کارت دسته‌بندی، کارت محصول، footer و bottom navigation از نظر چیدمان بررسی شدند.
- API برای محصولات `imageUrl` خالی برمی‌گرداند و باعث broken image در کارت‌ها می‌شد. در `ProductCard.razor` fallback تصویری با آیکون package و در `ui.css` استایل هماهنگ با تم اضافه شد.
- پس از اصلاح: ۹ کارت محصول، ۹ placeholder، صفر تصویر شکسته و صفر خطای کنسول در صفحهٔ اصلی مشاهده شد.
- Build نهایی WebApp در Release موفق است: ۰ warning و ۰ error.

## رفع خطای فیلتر دسته‌بندی در اجرای واقعی

- لاگ API یک `409` واقعی را برای `GET /api/catalog/products?categoryId=...` نشان داد. در ابتدا runtime قدیمی با `InventoryDbContext` دیده شد؛ پس از restart و build صحیح، قرارداد `ICatalogDbContext` استفاده می‌شود.
- خطای دوم از ترجمه‌نشدن `product.CategoryId.Value.Value == guid` در EF Core بود. در `GetProductsHandler` هر دو query عمومی و مدیریتی به مقایسهٔ strongly-typed `CategoryId` تغییر کردند.
- API پس از build Release و restart، برای فیلتر دستهٔ اصلی و دستهٔ فرزند پاسخ `200` می‌دهد؛ دستهٔ فرزند یک محصول را برگرداند.
- Build API موفق شد، اما به‌دلیل هشدارهای آسیب‌پذیری موجود در `System.Security.Cryptography.Pkcs` تعداد ۴۰ warning دارد و خطایی ندارد. این هشدارها از تغییر فعلی نیستند.
