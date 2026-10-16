# اجرای اصلاحات DDD و Rich Domain

## پیام کاربر

اصلاح ValueObject.Equals، ایجاد و فعال‌کردن Domain Event Dispatcher، اصلاح Order برای حذف قیمت قابل‌اعتماد از Client، بازطراحی کامل Engagement بر اساس Catalog، تعریف strongly-typed ID برای Orders، Cart، Payments و Accounting، تفکیک endpointهای Inventory و Cart به vertical sliceهای کامل، تقویت PaymentChannel/Order/Cart، حذف string discriminatorهای Catalog و افزودن unit test برای invariantهای Aggregateها؛ همه انجام شود.

## پیام دستیار

این اصلاحات به‌صورت مرحله‌ای روی seedwork، bounded contextها، featureها، persistence، قراردادهای Storefront/BackOffice و تست‌ها اعمال شد.

## نتیجه

- `ValueObject.Equals` type-aware شد.
- `IDomainEventDispatcher` و handler contract اضافه شد؛ `EfDbContext` بعد از SaveChanges رویدادها را dispatch می‌کند و API آن را در DI ثبت می‌کند.
- Orders اکنون قیمت/نام را از `IProductSnapshotReader` کاتالوگ می‌گیرد و price client را trust نمی‌کند؛ duplicate line و status transition نیز کنترل می‌شود.
- Engagement به Aggregate، strongly-typed ID، context contract، EF seedwork و feature sliceهای Favorites/Comments منتقل شد؛ migration `RichEngagementDomain` اضافه شد.
- Cart به endpointهای query/command مستقل تفکیک شد و Cart/CartLine/Product IDهای strongly-typed گرفت.
- Orders، Accounting و Payments strongly-typed ID و mappingهای EF متناظر گرفتند.
- Receive Purchase Receipt در Inventory به Handler و Endpoint مستقل تفکیک شد.
- Catalog برای SalesUnit و DiscountType/Kind از Enumeration instance استفاده می‌کند، نه string switch داخلی.
- `Tests/Domain.Tests` با ۸ تست invariant و dispatcher اضافه شد.

## اعتبارسنجی

- Build پروژه‌های service و `Presentations/Api/Api.csproj`: موفق.
- `dotnet test Tests/Domain.Tests/Domain.Tests.csproj --no-restore`: ۸ تست موفق.
- `has-pending-model-changes` برای Engagement، Orders، Cart، Accounting و Payments: بدون تغییر.
- Build کامل solution هنوز به خطاهای قبلی در `Presentations/WebApp/Pages/ContentPage.razor` مربوط به کار موازی Content برخورد می‌کند؛ این فایل در این کار اصلاح نشد.
