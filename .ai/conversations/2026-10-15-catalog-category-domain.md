# مدل Domain دسته‌بندی Catalog

## کاربر
مدل دسته‌بندی در `Services/Catalog/Catalog/Domain` به‌صورت Rich Domain و با رعایت DDD ایجاد شود.

## دستیار
Aggregate مستقل `Category` با strongly-typed ID، value object برای slug، event ایجاد، قواعد نام/slug/توضیحات/ترتیب نمایش، فعال‌سازی، غیرفعال‌سازی و انتقال parent اضافه شد. درخواست فقط Domain بود؛ persistence، relationship محصول-دسته و endpoint عمداً اضافه نشدند.

## کاربر
دسته‌بندی آیکون و تصویر هم بگیرد.

## دستیار
`CategoryIcon` و `CategoryImage` به Domain اضافه و به Aggregate متصل شدند. دسته اکنون icon key معنایی و تصویر با alt text دارد و رفتارهای `ChangeIcon`، `SetImage` و `RemoveImage` قواعد آن‌ها را حفظ می‌کنند.

## کاربر
پیکربندی دیتابیس نیز انجام شود و شناسهٔ دسته در محصول قرار بگیرد، بدون اجبار به رابطه؛ best practice و جایگاه Kernel هم بررسی شود.

## دستیار
EF mapping و migration برای Category اضافه شد. Product دارای `CategoryId?` strongly typed و index است، اما navigation و foreign key ندارد تا aggregateها coupled نشوند؛ ایجاد محصول CategoryId لازم دارد. CategoryId در Catalog Domain باقی ماند، چون شناسهٔ تجاری context-specific است؛ Kernel فقط abstraction عمومی `IStronglyTypedId` را نگه می‌دارد.

## دستیار
Migration `AddCatalogCategories` ساخته و با `dotnet ef database update` روی LocalDB اعمال شد؛ model نیز بعد از migration بدون تغییر pending است.

## کاربر
برای محصولات مشابه best practice و نقش Tag را پرسید و خواست best practice در Domain پیاده شود.

## دستیار
Tag برای discovery و similarity الگوریتمی مناسب است اما به‌تنهایی جای relationهای curated را نمی‌گیرد. در Product، `ProductTag` و `RelatedProduct` با نوع رابطه Similar/Complementary/CrossSell/UpSell و ترتیب نمایش اضافه شد؛ هر دو از ProductId استفاده می‌کنند و navigation/FK ندارند.

## کاربر
Commandها و Queryهای لازم پیاده و رابط کاربری BackOffice ایجاد شود.

## دستیار
Category list/create/update، replace tag و add/remove related product در API اضافه شدند. BackOffice مسیر `/categories` برای مدیریت دسته‌ها و کنترل‌های Tag/Related Product در ویرایش محصول دارد. Migration مربوط به Tag و RelatedProduct اعمال و تست‌ها موفق شدند.

## کاربر
ساختار folderهای Features از نظر best practice برای نظم، دسته‌بندی و دسترسی سریع بررسی شود.

## دستیار
Featureها به `Products` و `Categories` منتقل شدند و سپس بر اساس `Commands`/`Queries` جدا شدند؛ namespaceها و Registration نیز هماهنگ شد. راهنمای توسعه در `Features/README.md` ثبت شد.
