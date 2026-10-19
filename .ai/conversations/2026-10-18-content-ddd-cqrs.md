# همسان‌سازی Content با Catalog و توسعهٔ تنظیمات صفحات

## کاربر

ساختار پروژهٔ `Services/Content` باید با `Services/Catalog/Catalog` یکسان و DDD و Clean Code به‌صورت جدی رعایت شود؛ تنظیمات صفحهٔ اصلی، صفحات محصول و سایر صفحات اعمال شود، قابلیت‌های Command و Query ایجاد شود و دیتابیس ایجاد شود.

## دستیار

وضعیت موجود Content بررسی شد. مدل قبلی aggregate داشت اما endpointها در یک فایل متمرکز بودند و با vertical sliceهای Catalog هم‌راستا نبودند. Content به ساختار `Features/Pages/Commands` و `Features/Pages/Queries` منتقل شد، `IContentDbContext` و ثبت feature/validator اضافه شد و قراردادهای عمومی قبلی حفظ شدند.

## نتیجه

`ContentPage` اکنون placementهای `Home` و `Product` و صفحات عمومی (`About`، `Contact`، `Faq`، `Policies` و `Shipping`) را پشتیبانی می‌کند و برای صفحهٔ محصول `ProductId`، اولویت نمایش و featured flag دارد. query عمومی placement برای مصرف صفحهٔ اصلی و محصول اضافه شد. Migration `AddPagePlacements` ساخته و روی دیتابیس `OnlineShopContent` اعمال شد. build پروژهٔ Content و API موفق است؛ هشدارهای dependency آسیب‌پذیری قدیمی پروژهٔ موجود باقی مانده‌اند.
