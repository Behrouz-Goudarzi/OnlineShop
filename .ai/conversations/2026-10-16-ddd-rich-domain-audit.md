# بررسی DDD و Rich Domain کل پروژه

## پیام کاربر

بررسی کن کل پروژه رو که ساختار و قواعد شبیه به کاتالوگ باشه و ddd و rich domain باشند

## پیام دستیار

ساختار solution، bounded contextها، seedwork مشترک، مدل‌های دامنه، featureها، persistence و endpointهای command/query بررسی شد. تمرکز مقایسه‌ای روی Catalog به‌عنوان الگوی فعلی پروژه بود.

## نتیجهٔ بررسی

- Catalog بهترین الگوی فعلی است: aggregateهای Product و Category، value objectها، strongly-typed IDها، رفتارهای دامنه و vertical sliceهای command/query دارد.
- Engagement از الگوی Catalog فاصلهٔ جدی دارد: DbContext مستقیم، endpointهای monolithic، entityهای anemic، primitive IDها و نبود reference به Shared.
- Orders در endpoint ایجاد، نام/قیمت محصول را از client قبول می‌کند؛ این با server-authoritative و مدل دامنهٔ امن سازگار نیست.
- domain eventها جمع می‌شوند اما dispatch/handler قابل مشاهده‌ای در solution وجود ندارد؛ بنابراین فعلاً eventها فقط state داخلی aggregate هستند.
- Cart، Orders، Accounting و Payments بخشی از Rich Domain را دارند، ولی strongly-typed ID، validation دامنه، transitionهای کامل و command/handler مستقل در آن‌ها یکدست نیست.
- ValueObject مشترک باید type را نیز در equality لحاظ کند؛ مقایسهٔ فعلی فقط componentها را مقایسه می‌کند.

جزئیات نهایی و اولویت‌بندی در پاسخ همین کار آمده است.

## پیام نهایی دستیار

نتیجه: پروژه از نظر bounded context و Catalog foundation خوبی دارد، اما هنوز کل solution به‌صورت یکدست DDD/Rich Domain نیست. مهم‌ترین اصلاح‌ها: اصلاح equality در ValueObject، فعال‌کردن dispatch رویدادهای دامنه، جلوگیری از اعتماد Orders به قیمت client، بازطراحی Engagement با الگوی Catalog، و یکدست‌سازی strongly-typed ID و vertical sliceها در Cart/Orders/Accounting/Payments/Inventory است. تغییر کدی در این ممیزی اعمال نشد.

## پیام کاربر برای اجرای اصلاحات

اصلاح ValueObject.Equals، ایجاد و فعال‌کردن Domain Event Dispatcher، اصلاح Order، بازطراحی Engagement، strongly-typed IDها، vertical sliceهای Inventory و Cart، تقویت Aggregateها، حذف string discriminatorهای Catalog و افزودن unit test انجام شود.

## نتیجهٔ اجرا

- ValueObject equality، dispatcher و registration آن پیاده‌سازی شد.
- Orders اکنون قیمت و نام را از Catalog snapshot می‌گیرد و client دیگر منبع قیمت نیست.
- Engagement به Aggregateها، strongly-typed ID، context contract و feature sliceهای Favorites/Comments منتقل شد و migration جدید اضافه شد.
- Cart به query/command sliceهای جداگانه منتقل شد.
- عملیات receive در Inventory به handler و endpoint مستقل تفکیک شد؛ سایر عملیات فعلی Inventory همچنان هرکدام یک feature-per-operation مستقل دارند.
- strongly-typed IDهای Orders، Cart، Payments و Accounting اضافه و در EF mappingها اعمال شد.
- PaymentChannel، Order و Cart invariantهای بیشتری اعمال می‌کنند.
- Catalog discriminatorهای string را از منطق داخلی حذف و به Enumerationهای دامنه متصل کرد.
- `Tests/Domain.Tests` با ۸ تست invariant و dispatcher اضافه شد.
- build سرویس‌ها و API موفق و تست‌های Domain موفق هستند؛ build کامل solution به خطاهای قبلی `ContentPage.razor` محدود است.
