# گفت‌وگوی پیاده‌سازی Advertising

## کاربر
در repo `C:\Projects\OnlineShop` یک bounded context مستقل `Services/Advertising/Advertising` برای تبلیغات پیاده‌سازی کن؛ شامل Campaign، policy singleton، persistence/EF، validation، endpointهای عمومی و BackOffice، registration در API و solution، connection string Advertising، بدون تغییر WebApp یا BackOffice UI. در صورت امکان migration بساز و buildهای سرویس و API را اجرا کن.

## دستیار
الگوی Content و registrationهای موجود بررسی شد. پروژه Advertising با domain غنی Campaign و `AdvertisingPolicy` singleton، `IAdvertisingDbContext`، `AdvertisingDbContext`، design factory، DTOهای public، FluentValidation و endpointهای minimal عمودی اضافه شد. endpoint عمومی policy، بازه زمانی، placement target، priority و سقف impression/click را اعمال می‌کند؛ عملیات admin شامل CRUD، activate، pause، archive و policy است.

`Advertising` به `OnlineShop.slnx` و `Presentations/Api` اضافه شد و connection string مستقل در `appsettings.json` ثبت شد. WebApp و BackOffice UI تغییر نکردند.

`dotnet build Presentations/Api/Api.csproj --no-restore` موفق شد. `dotnet ef migrations add` اجرا نشد چون ابزار `dotnet-ef` در محیط نصب نیست؛ مدل EF، seed policy و design-time factory آماده هستند.

## کار تکمیلی

قرارداد `IAdvertisingApiClient` و `AdBanner` به Storefront اضافه شد. تبلیغ در Home، ProductDetails و ContentPage با برچسب Sponsored/Featured نمایش داده می‌شود و impression/click ثبت می‌گردد. صفحهٔ BackOffice در `/advertising` کمپین‌ها را به محصول یا صفحهٔ محتوا با انتخاب واقعی target متصل می‌کند و policy singleton را ویرایش می‌کند.

ابزار محلی `dotnet-ef` restore شد؛ migration `20261019142144_InitialAdvertising` تولید و روی `OnlineShopAdvertising` اعمال شد. Buildهای API، WebApp و BackOffice موفق شدند؛ هشدارهای موجود آسیب‌پذیری `System.Security.Cryptography.Pkcs` مربوط به dependencyهای قبلی همچنان وجود دارند.

## درخواست کاربر

امکان ایجاد تبلیغات در صفحات و محصولات تبلیغ شده وسیاست گذاری تبلیغاتی و ...

## پاسخ پیاده‌سازی

دامنهٔ مستقل تبلیغات، مدیریت کمپین و policy، هدف‌گذاری محصول/صفحه، نمایش storefront و صفحهٔ مدیریت BackOffice اضافه شد و با build و migration بررسی شد.

## درخواست تکمیلی کاربر

در برنچ جایگذاری و ui مربوط به adversting رو طراحی و پیاده کن بدون ایجاد تست

## پاسخ تکمیلی

روی branch فعلی `master` UI مدیریت Advertising بازطراحی شد: داشبورد KPI، فیلتر وضعیت، کارت‌های کمپین با progress و action سریع، فرم خواناتر و پنل policy اضافه شدند. `AdBanner` در Storefront نیز با ribbon تبلیغ، تصویر، CTA و responsive styling ارتقا یافت. هیچ تستی ایجاد یا اجرا نشد؛ buildهای BackOffice و WebApp موفق شدند.

## درخواست تکمیلی

اسلایدر و بنر در صفحات اصلی جایگذاری کن در `Presentations/WebApp/WebApp.csproj`

## پاسخ

`AdvertisingSlider` برای کمپین‌های placement خانه ساخته شد و در Home قبل از hero قرار گرفت. `AdBanner` نیز بعد از FeaturedProducts قرار گرفت؛ کنترل‌های اسلایدر، CTA، disclosure، ثبت کلیک و responsive styling اضافه شد. Build `Presentations/WebApp/WebApp.csproj` با صفر خطا و warning موفق شد و تست اجرا نشد.
